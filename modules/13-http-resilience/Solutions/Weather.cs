using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;

namespace M13.HttpResilience.Solutions;

public record Forecast(string City, double TemperatureC);

public sealed class WeatherOptions
{
    public string BaseUrl { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public int MaxRetries { get; set; } = 3;
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromMilliseconds(200);
}

// EXERCISE 1: A typed client. GET "forecast/{city}" relative to the client's BaseAddress.
//   - the city must be URL-escaped ("New York" -> "New%20York")
//   - 200 -> the Forecast from the JSON body
//   - 404 -> null (an unknown city is an expected outcome, not an error)
//   - any other non-success status -> HttpRequestException (hint: EnsureSuccessStatusCode)
//   - pass the CancellationToken on, and dispose the response
public sealed class WeatherClient(HttpClient http)
{
    public async Task<Forecast?> GetForecastAsync(string city, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"forecast/{Uri.EscapeDataString(city)}", ct);

        if (response.StatusCode == HttpStatusCode.NotFound) return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Forecast>(ct);
    }
}

// EXERCISE 2: A DelegatingHandler (outgoing middleware). Add the header "X-Api-Key" with the
//   configured ApiKey to every request, replacing any value already there, then continue.
public sealed class ApiKeyHandler(IOptions<WeatherOptions> options) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Remove("X-Api-Key");
        request.Headers.Add("X-Api-Key", options.Value.ApiKey);
        return base.SendAsync(request, cancellationToken);
    }
}

public static class WeatherServiceExtensions
{
    // EXERCISE 3: Wire it all together and RETURN the IHttpClientBuilder (tests use it to plug in a stub).
    //   - apply `configure` to WeatherOptions
    //   - register WeatherClient as a typed client whose BaseAddress comes from WeatherOptions.BaseUrl
    //   - put ApiKeyHandler in its pipeline (handlers must be registered in DI as transient)
    //   - add a resilience handler with a retry strategy: MaxRetryAttempts = MaxRetries,
    //     Delay = RetryDelay, constant backoff, no jitter
    //   Hints: services.AddHttpClient<T>((sp, http) => ...), .AddHttpMessageHandler<T>(),
    //          .AddResilienceHandler(name, (pipeline, context) => pipeline.AddRetry(new HttpRetryStrategyOptions { ... }))
    public static IHttpClientBuilder AddWeatherClient(this IServiceCollection services, Action<WeatherOptions> configure)
    {
        services.Configure(configure);
        services.AddTransient<ApiKeyHandler>();

        var builder = services.AddHttpClient<WeatherClient>((provider, http) =>
        {
            http.BaseAddress = new Uri(provider.GetRequiredService<IOptions<WeatherOptions>>().Value.BaseUrl);
        });

        builder.AddHttpMessageHandler<ApiKeyHandler>();

        builder.AddResilienceHandler("weather-retry", (pipeline, context) =>
        {
            var options = context.ServiceProvider.GetRequiredService<IOptions<WeatherOptions>>().Value;
            pipeline.AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = options.MaxRetries,
                Delay = options.RetryDelay,
                BackoffType = DelayBackoffType.Constant,
                UseJitter = false,
            });
        });

        return builder;
    }
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 4: Build a circuit breaker by hand, to understand what the library one does.
//   States:
//     Closed   -> calls go through. Count CONSECUTIVE failures (a success resets the count).
//                 When the count reaches failureThreshold: become Open and remember when.
//     Open     -> calls fail immediately with CircuitOpenException, WITHOUT invoking the operation.
//                 Once breakDuration has passed, the next call is let through as a trial (HalfOpen).
//     HalfOpen -> trial succeeds: Closed, count reset. Trial fails: Open again, timer restarted.
//   The operation's own exception always propagates to the caller.
//   Use the injected TimeProvider for time. Single-threaded use is fine for this exercise.
// ---------------------------------------------------------------------------------------------
public enum CircuitState
{
    Closed,
    Open,
    HalfOpen,
}

public sealed class CircuitOpenException() : Exception("The circuit is open; the call was not attempted.");

public sealed class CircuitBreaker(int failureThreshold, TimeSpan breakDuration, TimeProvider clock)
{
    private int _failures;
    private DateTimeOffset _openedAt;

    public CircuitState State { get; private set; } = CircuitState.Closed;

    public async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
    {
        if (State == CircuitState.Open)
        {
            if (clock.GetUtcNow() - _openedAt < breakDuration) throw new CircuitOpenException();
            State = CircuitState.HalfOpen;
        }

        try
        {
            var result = await operation();
            _failures = 0;
            State = CircuitState.Closed;
            return result;
        }
        catch
        {
            _failures++;
            if (State == CircuitState.HalfOpen || _failures >= failureThreshold)
            {
                State = CircuitState.Open;
                _openedAt = clock.GetUtcNow();
            }
            throw;
        }
    }
}
