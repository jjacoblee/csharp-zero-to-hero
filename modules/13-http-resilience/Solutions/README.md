# Solutions explained · 13 · `HttpClient`, `IHttpClientFactory` and resilience

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### WeatherClient

*Traced with city = "New York"*

![Line-by-line walkthrough of WeatherClient](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | A typed client: a small class that owns one HttpClient. The client arrives configured (base address, handlers). | `BaseAddress = https://weather.test/` |
| 5 | Escape the city so that spaces and symbols are safe in a URL. | `GET forecast/New%20York` |
| 5 | The response holds a network connection. 'using' releases it at the end. | `status = 200` |
| 7 | 404 is a normal answer here: 'no such city' becomes null, not an exception. | `404?  no` |
| 9 | Any OTHER failure status (500, 401...) throws HttpRequestException. | `2xx: continue` |
| 10 | Read the JSON body straight into the record. | `Forecast("New York", 21.5)` |

**Why it is written this way**

- The rest of the application calls `GetForecastAsync("Oslo")` and never sees URLs, status codes or JSON. All HTTP knowledge for this service lives in one class.
- Never `new HttpClient()` per call: that exhausts sockets under load. `IHttpClientFactory` (behind `AddHttpClient`) pools and recycles connections for you.
- The `CancellationToken` is passed to every call, so an abandoned request stops the outgoing call too.

## Exercise 2

### ApiKeyHandler

*Traced with one outgoing request*

![Line-by-line walkthrough of ApiKeyHandler](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public sealed class ApiKeyHandler(IOptions<WeatherOptions> options) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        request.Headers.Remove("X-Api-Key");
        request.Headers.Add("X-Api-Key", options.Value.ApiKey);
        return base.SendAsync(request, cancellationToken);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | A delegating handler is middleware for OUTGOING requests: every request of the client passes through it. | `request: GET forecast/Oslo` |
| 6 | Remove any earlier copy first. A retry sends the same request object through here again. | `X-Api-Key: (none)` |
| 7 | Add the key from configuration. | `X-Api-Key: k-123` |
| 8 | Pass the request on to the next handler, and finally to the network. | `request sent` |

**Why it is written this way**

- The client class stays about weather; the cross-cutting concern (authentication) is a separate, reusable piece.
- Without `Remove`, a retried request would carry the header twice, and some servers reject that.
- The same mechanism adds bearer tokens, correlation ids and request logging.

## Exercise 3

### AddWeatherClient

*Building the pipeline every request will travel through*

![Line-by-line walkthrough of AddWeatherClient](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public static IHttpClientBuilder AddWeatherClient(this IServiceCollection services,
    Action<WeatherOptions> configure)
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Store the caller's settings as options. | `WeatherOptions configured` |
| 5 | Handlers must be registered so the factory can create them. | `ApiKeyHandler  transient` |
| 7 | Register the typed client. The lambda runs each time a client is created... | `WeatherClient registered` |
| 9 | ...and sets the base address from options. | `BaseAddress = options.BaseUrl` |
| 12 | First link of the outgoing chain: the API key. | `client > ApiKey` |
| 14 | Second link: a resilience pipeline. It is added AFTER, so it sits closer to the network. | `client > ApiKey > Retry` |
| 19 | Retry on transient failures (5xx, 408, 429, network errors), as often and as slowly as the options say. | `MaxRetries = 3, Delay = 200 ms` |
| 26 | Return the builder so the tests can append a stub as the innermost handler. | `client > ApiKey > Retry > network` |

**Why it is written this way**

- Order matters: handlers run in the order they are added. Retry sits inside the API-key handler, so each attempt is a fresh trip to the network.
- Constant delay without jitter is chosen here so that tests are exact. In production prefer exponential backoff **with** jitter, so that many clients do not all retry at the same instant.
- Retries are only safe for operations that can be repeated without harm (GET, or writes with an idempotency key).

## Exercise 4

### CircuitBreaker

*Traced with failureThreshold = 2, breakDuration = 30 s*

![Line-by-line walkthrough of CircuitBreaker](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 6 | Three states. Closed = calls flow. Open = calls are refused. HalfOpen = one trial call is allowed. | `State = Closed`<br>`_failures = 0` |
| 18 | Call 1 fails. | `operation throws` |
| 25 | Count it. One failure is below the threshold: stay closed, rethrow. | `_failures = 1`<br>`State = Closed` |
| 26 | Call 2 fails too: threshold reached. | `_failures = 2` |
| 28 | OPEN the circuit and remember when. | `State = Open`<br>`_openedAt = 12:00:00` |
| 12 | Call 3, ten seconds later: refused instantly. The failing service is not even contacted. | `12:00:10  10 s < 30 s`<br>`CircuitOpenException` |
| 13 | Call 4, after 30 seconds: allow ONE trial. | `12:00:31`<br>`State = HalfOpen` |
| 20 | The trial succeeds: reset the count and close the circuit. | `_failures = 0`<br>`State = Closed` |
| 26 | Had the trial failed, HalfOpen goes straight back to Open, whatever the count. | `(trial fails) State = Open` |

**Why it is written this way**

- Retrying a service that is down makes things worse: callers queue up, threads and sockets run out, and the struggling service gets more traffic. A breaker fails fast and gives it room to recover.
- The clock is injected (`TimeProvider`), so the 30-second break can be tested without waiting (module 11).
- This version is deliberately simple and not thread-safe. In real code use the circuit breaker of `Microsoft.Extensions.Http.Resilience`; you now know what its settings mean.
