from lib import *


class S13E1(Sol):
    title = "13 · Solution 1 · WeatherClient"
    goal = 'Traced with city = "New York"'
    module, anchor = "13", "class WeatherClient("
    steps = [
        ("HttpClient http", "A typed client: a small class that owns one HttpClient. The client arrives configured (base address, handlers).", "BaseAddress = https://weather.test/"),
        ("Uri.EscapeDataString", "Escape the city so that spaces and symbols are safe in a URL.", 'GET forecast/New%20York'),
        ("using var response", "The response holds a network connection. 'using' releases it at the end.", "status = 200"),
        ("HttpStatusCode.NotFound", "404 is a normal answer here: 'no such city' becomes null, not an exception.", "404?  no"),
        ("EnsureSuccessStatusCode", "Any OTHER failure status (500, 401...) throws HttpRequestException.", "2xx: continue"),
        ("ReadFromJsonAsync", "Read the JSON body straight into the record.", 'Forecast("New York", 21.5)'),
    ]
    why = [
        "The rest of the application calls `GetForecastAsync(\"Oslo\")` and never sees URLs, status codes or JSON. All HTTP knowledge for this service lives in one class.",
        "Never `new HttpClient()` per call: that exhausts sockets under load. `IHttpClientFactory` (behind `AddHttpClient`) pools and recycles connections for you.",
        "The `CancellationToken` is passed to every call, so an abandoned request stops the outgoing call too.",
    ]


class S13E2(Sol):
    title = "13 · Solution 2 · ApiKeyHandler"
    goal = "Traced with one outgoing request"
    module, anchor = "13", "class ApiKeyHandler("
    steps = [
        ("DelegatingHandler", "A delegating handler is middleware for OUTGOING requests: every request of the client passes through it.", "request: GET forecast/Oslo"),
        ("Headers.Remove", "Remove any earlier copy first. A retry sends the same request object through here again.", "X-Api-Key: (none)"),
        ("Headers.Add", "Add the key from configuration.", "X-Api-Key: k-123"),
        ("base.SendAsync", "Pass the request on to the next handler, and finally to the network.", "request sent"),
    ]
    why = [
        "The client class stays about weather; the cross-cutting concern (authentication) is a separate, reusable piece.",
        "Without `Remove`, a retried request would carry the header twice, and some servers reject that.",
        "The same mechanism adds bearer tokens, correlation ids and request logging.",
    ]


class S13E3(Sol):
    title = "13 · Solution 3 · AddWeatherClient"
    goal = "Building the pipeline every request will travel through"
    module, anchor = "13", "AddWeatherClient("
    steps = [
        ("services.Configure(configure)", "Store the caller's settings as options.", "WeatherOptions configured"),
        ("AddTransient<ApiKeyHandler>", "Handlers must be registered so the factory can create them.", "ApiKeyHandler  transient"),
        ("AddHttpClient<WeatherClient>", "Register the typed client. The lambda runs each time a client is created...", "WeatherClient registered"),
        ("http.BaseAddress", "...and sets the base address from options.", "BaseAddress = options.BaseUrl"),
        ("AddHttpMessageHandler", "First link of the outgoing chain: the API key.", "client > ApiKey"),
        ("AddResilienceHandler", "Second link: a resilience pipeline. It is added AFTER, so it sits closer to the network.", "client > ApiKey > Retry"),
        ("MaxRetryAttempts", "Retry on transient failures (5xx, 408, 429, network errors), as often and as slowly as the options say.", "MaxRetries = 3, Delay = 200 ms"),
        ("return builder", "Return the builder so the tests can append a stub as the innermost handler.", "client > ApiKey > Retry > network"),
    ]
    why = [
        "Order matters: handlers run in the order they are added. Retry sits inside the API-key handler, so each attempt is a fresh trip to the network.",
        "Constant delay without jitter is chosen here so that tests are exact. In production prefer exponential backoff **with** jitter, so that many clients do not all retry at the same instant.",
        "Retries are only safe for operations that can be repeated without harm (GET, or writes with an idempotency key).",
    ]


class S13E4(Sol):
    title = "13 · Solution 4 · CircuitBreaker"
    goal = "Traced with failureThreshold = 2, breakDuration = 30 s"
    module, anchor = "13", "class CircuitBreaker("
    steps = [
        ("CircuitState State", "Three states. Closed = calls flow. Open = calls are refused. HalfOpen = one trial call is allowed.", "State = Closed\n_failures = 0"),
        ("await operation()", "Call 1 fails.", "operation throws"),
        ("_failures++", "Count it. One failure is below the threshold: stay closed, rethrow.", "_failures = 1\nState = Closed"),
        ("_failures >= failureThreshold", "Call 2 fails too: threshold reached.", "_failures = 2"),
        ("State = CircuitState.Open", "OPEN the circuit and remember when.", "State = Open\n_openedAt = 12:00:00"),
        ("throw new CircuitOpenException", "Call 3, ten seconds later: refused instantly. The failing service is not even contacted.", "12:00:10  10 s < 30 s\nCircuitOpenException"),
        ("State = CircuitState.HalfOpen", "Call 4, after 30 seconds: allow ONE trial.", "12:00:31\nState = HalfOpen"),
        ("State = CircuitState.Closed", "The trial succeeds: reset the count and close the circuit.", "_failures = 0\nState = Closed"),
        ("State == CircuitState.HalfOpen ||", "Had the trial failed, HalfOpen goes straight back to Open, whatever the count.", "(trial fails) State = Open"),
    ]
    why = [
        "Retrying a service that is down makes things worse: callers queue up, threads and sockets run out, and the struggling service gets more traffic. A breaker fails fast and gives it room to recover.",
        "The clock is injected (`TimeProvider`), so the 30-second break can be tested without waiting (module 11).",
        "This version is deliberately simple and not thread-safe. In real code use the circuit breaker of `Microsoft.Extensions.Http.Resilience`; you now know what its settings mean.",
    ]
