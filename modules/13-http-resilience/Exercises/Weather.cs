using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;

namespace M13.HttpResilience.Exercises;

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
        await Task.CompletedTask;
        throw new NotImplementedException("TODO");
    }
}

// EXERCISE 2: A DelegatingHandler (outgoing middleware). Add the header "X-Api-Key" with the
//   configured ApiKey to every request, replacing any value already there, then continue.
public sealed class ApiKeyHandler(IOptions<WeatherOptions> options) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("TODO");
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
        throw new NotImplementedException("TODO");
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
    // TODO: fields

    public CircuitState State { get; private set; } = CircuitState.Closed;

    public async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
    {
        await Task.CompletedTask;
        throw new NotImplementedException("TODO");
    }
}
