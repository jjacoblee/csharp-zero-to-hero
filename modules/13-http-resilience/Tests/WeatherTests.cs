using System.Net;
using M13.HttpResilience.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace M13.HttpResilience.Tests;

public class WeatherClientTests
{
    private const string Paris = """{"city":"Paris","temperatureC":21.5}""";

    private static WeatherClient ClientOver(StubHandler stub) =>
        new(new HttpClient(stub) { BaseAddress = new Uri("https://weather.test/v1/") });

    [Fact]
    public async Task Ex1_Parses_a_forecast()
    {
        var stub = new StubHandler().Always(HttpStatusCode.OK, Paris);

        var forecast = await ClientOver(stub).GetForecastAsync("Paris");

        Assert.Equal(new Forecast("Paris", 21.5), forecast);
        Assert.Equal("https://weather.test/v1/forecast/Paris", stub.Requests.Single().Uri.AbsoluteUri);
    }

    [Fact]
    public async Task Ex1_Escapes_the_city()
    {
        var stub = new StubHandler().Always(HttpStatusCode.OK, Paris);

        await ClientOver(stub).GetForecastAsync("New York/Bronx");

        Assert.Equal("/v1/forecast/New%20York%2FBronx", stub.Requests.Single().Uri.AbsolutePath);
    }

    [Fact]
    public async Task Ex1_Unknown_city_is_null() =>
        Assert.Null(await ClientOver(new StubHandler().Always(HttpStatusCode.NotFound)).GetForecastAsync("Atlantis"));

    [Fact]
    public async Task Ex1_Server_errors_throw()
    {
        var ex = await Assert.ThrowsAsync<HttpRequestException>(
            () => ClientOver(new StubHandler().Always(HttpStatusCode.BadGateway)).GetForecastAsync("Paris"));

        Assert.Equal(HttpStatusCode.BadGateway, ex.StatusCode);
    }

    [Fact]
    public async Task Ex2_ApiKeyHandler_stamps_every_request()
    {
        var stub = new StubHandler().Always(HttpStatusCode.OK);
        var handler = new ApiKeyHandler(Options.Create(new WeatherOptions { ApiKey = "k-123" })) { InnerHandler = stub };
        using var invoker = new HttpMessageInvoker(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "https://weather.test/") { Headers = { { "X-Api-Key", "stale" } } };

        await invoker.SendAsync(request, CancellationToken.None);

        Assert.Equal("k-123", stub.Requests.Single().Headers["X-Api-Key"]);
    }

    private static (WeatherClient Client, ServiceProvider Provider) Build(StubHandler stub, int maxRetries = 3)
    {
        var services = new ServiceCollection();
        services.AddWeatherClient(o =>
            {
                o.BaseUrl = "https://weather.test/v1/";
                o.ApiKey = "k-123";
                o.MaxRetries = maxRetries;
                o.RetryDelay = TimeSpan.Zero;
            })
            .ConfigurePrimaryHttpMessageHandler(() => stub);

        var provider = services.BuildServiceProvider();
        return (provider.GetRequiredService<WeatherClient>(), provider);
    }

    [Fact]
    public async Task Ex3_Registration_sets_base_address_and_api_key()
    {
        var stub = new StubHandler().Always(HttpStatusCode.OK, Paris);
        var (client, provider) = Build(stub);
        using var _ = provider;

        var forecast = await client.GetForecastAsync("Paris");

        Assert.Equal("Paris", forecast?.City);
        Assert.Equal("https://weather.test/v1/forecast/Paris", stub.Requests.Single().Uri.AbsoluteUri);
        Assert.Equal("k-123", stub.Requests.Single().Headers["X-Api-Key"]);
    }

    [Fact]
    public async Task Ex3_Transient_failures_are_retried_until_success()
    {
        var stub = new StubHandler()
            .Then(HttpStatusCode.ServiceUnavailable)
            .Then(HttpStatusCode.InternalServerError)
            .Then(HttpStatusCode.OK, Paris);
        var (client, provider) = Build(stub);
        using var _ = provider;

        var forecast = await client.GetForecastAsync("Paris");

        Assert.Equal(21.5, forecast?.TemperatureC);
        Assert.Equal(3, stub.Requests.Count);
        Assert.All(stub.Requests, r => Assert.Equal("k-123", r.Headers["X-Api-Key"]));
    }

    [Fact]
    public async Task Ex3_Gives_up_after_MaxRetries()
    {
        var stub = new StubHandler().Always(HttpStatusCode.ServiceUnavailable);
        var (client, provider) = Build(stub, maxRetries: 2);
        using var _ = provider;

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetForecastAsync("Paris"));

        Assert.Equal(1 + 2, stub.Requests.Count);
    }

    [Fact]
    public async Task Ex3_Does_not_retry_what_will_never_succeed()
    {
        var stub = new StubHandler().Always(HttpStatusCode.NotFound);
        var (client, provider) = Build(stub);
        using var _ = provider;

        Assert.Null(await client.GetForecastAsync("Atlantis"));
        Assert.Single(stub.Requests);
    }
}

public class CircuitBreakerTests
{
    private readonly FakeTimeProvider _clock = new();
    private int _calls;

    private Task<string> Ok() { _calls++; return Task.FromResult("ok"); }
    private Task<string> Fail() { _calls++; return Task.FromException<string>(new IOException("down")); }

    private CircuitBreaker Breaker() => new(failureThreshold: 3, breakDuration: TimeSpan.FromSeconds(30), _clock);

    private async Task Trip(CircuitBreaker breaker)
    {
        for (var i = 0; i < 3; i++) await Assert.ThrowsAsync<IOException>(() => breaker.ExecuteAsync(Fail));
    }

    [Fact]
    public async Task Ex4_Closed_passes_calls_and_errors_through()
    {
        var breaker = Breaker();

        Assert.Equal("ok", await breaker.ExecuteAsync(Ok));
        await Assert.ThrowsAsync<IOException>(() => breaker.ExecuteAsync(Fail));

        Assert.Equal(CircuitState.Closed, breaker.State);
    }

    [Fact]
    public async Task Ex4_Only_consecutive_failures_count()
    {
        var breaker = Breaker();

        await Assert.ThrowsAsync<IOException>(() => breaker.ExecuteAsync(Fail));
        await Assert.ThrowsAsync<IOException>(() => breaker.ExecuteAsync(Fail));
        await breaker.ExecuteAsync(Ok);   // resets
        await Assert.ThrowsAsync<IOException>(() => breaker.ExecuteAsync(Fail));
        await Assert.ThrowsAsync<IOException>(() => breaker.ExecuteAsync(Fail));

        Assert.Equal(CircuitState.Closed, breaker.State);
    }

    [Fact]
    public async Task Ex4_Opens_at_the_threshold_and_fails_fast()
    {
        var breaker = Breaker();
        await Trip(breaker);
        var callsBefore = _calls;

        await Assert.ThrowsAsync<CircuitOpenException>(() => breaker.ExecuteAsync(Ok));

        Assert.Equal(CircuitState.Open, breaker.State);
        Assert.Equal(callsBefore, _calls);   // the operation was NOT invoked: that is the whole point
    }

    [Fact]
    public async Task Ex4_Stays_open_until_the_break_is_over()
    {
        var breaker = Breaker();
        await Trip(breaker);

        _clock.Advance(TimeSpan.FromSeconds(29));

        await Assert.ThrowsAsync<CircuitOpenException>(() => breaker.ExecuteAsync(Ok));
    }

    [Fact]
    public async Task Ex4_A_successful_trial_closes_the_circuit()
    {
        var breaker = Breaker();
        await Trip(breaker);
        _clock.Advance(TimeSpan.FromSeconds(30));

        Assert.Equal("ok", await breaker.ExecuteAsync(Ok));

        Assert.Equal(CircuitState.Closed, breaker.State);
        await Assert.ThrowsAsync<IOException>(() => breaker.ExecuteAsync(Fail));   // count restarted from zero
        Assert.Equal(CircuitState.Closed, breaker.State);
    }

    [Fact]
    public async Task Ex4_A_failed_trial_reopens_and_restarts_the_timer()
    {
        var breaker = Breaker();
        await Trip(breaker);
        _clock.Advance(TimeSpan.FromSeconds(30));

        await Assert.ThrowsAsync<IOException>(() => breaker.ExecuteAsync(Fail));   // the trial
        Assert.Equal(CircuitState.Open, breaker.State);

        _clock.Advance(TimeSpan.FromSeconds(29));
        await Assert.ThrowsAsync<CircuitOpenException>(() => breaker.ExecuteAsync(Ok));

        _clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal("ok", await breaker.ExecuteAsync(Ok));
    }
}
