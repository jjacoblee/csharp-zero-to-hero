using System.Net;
using System.Net.Http.Json;
using M13.HttpResilience.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace M13.HttpResilience.Examples;

public class HttpTour
{
    public record Repo(string Name, int Stars);

    // A typed client: a normal class that takes HttpClient. The factory builds the HttpClient
    // (base address, headers, handler pipeline) and DI injects it.
    public sealed class GitHubClient(HttpClient http)
    {
        public Task<Repo?> GetRepoAsync(string name) => http.GetFromJsonAsync<Repo>($"repos/{name}");
    }

    [Fact]
    public async Task Typed_clients_get_a_configured_HttpClient_from_the_factory()
    {
        var stub = new StubHandler().Always(HttpStatusCode.OK, """{"name":"runtime","stars":15000}""");
        var services = new ServiceCollection();
        services.AddHttpClient<GitHubClient>(http =>
            {
                http.BaseAddress = new Uri("https://api.github.test/");   // trailing slash matters for relative URLs
                http.DefaultRequestHeaders.UserAgent.ParseAdd("zero-to-hero");
            })
            .ConfigurePrimaryHttpMessageHandler(() => stub);              // tests only: no network
        using var provider = services.BuildServiceProvider();

        var repo = await provider.GetRequiredService<GitHubClient>().GetRepoAsync("runtime");

        Assert.Equal(new Repo("runtime", 15000), repo);
        Assert.Equal("https://api.github.test/repos/runtime", stub.Requests.Single().Uri.ToString());
        Assert.Equal("zero-to-hero", stub.Requests.Single().Headers["User-Agent"]);
    }

    [Fact]
    public async Task Named_clients_are_the_untyped_alternative()
    {
        var stub = new StubHandler().Always(HttpStatusCode.OK, "{}");
        var services = new ServiceCollection();
        services.AddHttpClient("billing", http => http.BaseAddress = new Uri("https://billing.test/"))
            .ConfigurePrimaryHttpMessageHandler(() => stub);
        using var provider = services.BuildServiceProvider();

        var http = provider.GetRequiredService<IHttpClientFactory>().CreateClient("billing"); // cheap: create per use
        await http.GetAsync("invoices");

        Assert.Equal("billing.test", stub.Requests.Single().Uri.Host);
    }

    private sealed class Tag(string name, List<string> log) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            log.Add($"{name} out");
            var response = await base.SendAsync(request, ct);   // `await next()` for outgoing calls
            log.Add($"{name} back");
            return response;
        }
    }

    [Fact]
    public async Task Delegating_handlers_are_middleware_for_outgoing_requests()
    {
        var log = new List<string>();
        var services = new ServiceCollection();
        services.AddHttpClient("x")
            .AddHttpMessageHandler(() => new Tag("auth", log))      // outermost first
            .AddHttpMessageHandler(() => new Tag("logging", log))
            .ConfigurePrimaryHttpMessageHandler(() => new StubHandler().Always(HttpStatusCode.OK));
        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IHttpClientFactory>().CreateClient("x").GetAsync("https://any.test/");

        Assert.Equal(["auth out", "logging out", "logging back", "auth back"], log);
    }

    [Fact]
    public async Task Non_success_status_codes_do_not_throw_unless_you_ask()
    {
        using var http = new HttpClient(new StubHandler().Always(HttpStatusCode.InternalServerError));

        var response = await http.GetAsync("https://any.test/");   // unlike axios: no exception for a 500
        Assert.False(response.IsSuccessStatusCode);

        var ex = Assert.Throws<HttpRequestException>(() => response.EnsureSuccessStatusCode());
        Assert.Equal(HttpStatusCode.InternalServerError, ex.StatusCode);
    }

    [Fact]
    public async Task A_resilience_handler_retries_transient_failures()
    {
        var stub = new StubHandler()
            .Then(HttpStatusCode.ServiceUnavailable)
            .Then(HttpStatusCode.RequestTimeout)
            .Then(HttpStatusCode.OK, "{}");
        var services = new ServiceCollection();
        var client = services.AddHttpClient("flaky").ConfigurePrimaryHttpMessageHandler(() => stub);
        client.AddResilienceHandler("retry", pipeline => pipeline.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = 3,
            Delay = TimeSpan.Zero,                       // real code: exponential backoff with jitter (the default)
            BackoffType = DelayBackoffType.Constant,
            UseJitter = false,
        }));
        using var provider = services.BuildServiceProvider();

        var response = await provider.GetRequiredService<IHttpClientFactory>().CreateClient("flaky").GetAsync("https://any.test/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(3, stub.Requests.Count);   // 503 and 408 are transient by default; 400/404 are not retried
    }

    [Fact]
    public void The_one_liner_most_services_should_start_with()
    {
        var services = new ServiceCollection();

        // Rate limiter -> total timeout (30s) -> retry (3x, exponential + jitter) -> circuit breaker
        // -> per-attempt timeout (10s). Sensible defaults, tunable from configuration.
        services.AddHttpClient<GitHubClient>().AddStandardResilienceHandler();

        using var provider = services.BuildServiceProvider();
        Assert.NotNull(provider.GetRequiredService<GitHubClient>());
    }
}
