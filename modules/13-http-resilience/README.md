# 13 · `HttpClient`, `IHttpClientFactory` and resilience

**Level:** advanced · **Time:** 2–3 hours · **Prerequisites:** 04, 07, 08

<!-- real-world:start -->
## Real-world example

**The situation.** The ERP integration works for a week. Then every call fails with "Only one usage
of each socket address is normally permitted". A restart fixes it, for another week.

**What goes wrong.** A `new HttpClient()` per call uses up the server's sockets. There is no
timeout, so one hung ERP call holds a thread for 100 seconds. When the ERP is down, every caller
keeps hammering it, which makes the outage longer.

**The solved pattern.** **Reuse connections, limit every wait, and stop calling what is broken.**
`IHttpClientFactory` manages the connections. A typed client keeps the ERP's details in one place. A
handler adds the API key to every request. Every call has a timeout. A circuit breaker stops calling
a dead server for a while and fails fast instead, as electrical breakers do. The .NET resilience
libraries (Polly) package this. Exercise 1 is the typed client, 2 the handler, 3 the registration,
and 4 builds the circuit breaker.

**Interview version:** "Design a rate limiter."
**Job version:** an ERP client that is still healthy after a month and does not make the ERP's bad
day worse.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

Your service rarely works alone. It asks other services for things: a payment provider, a weather
API, another team's system. It does that over HTTP (module 09 explains requests and responses),
this time as the **client**.

In .NET the class that sends requests is `HttpClient`. Two things make this topic harder than it
looks:

1. **Creating `HttpClient` objects correctly.** Creating a new one for every call slowly exhausts
   the machine's network connections; keeping one forever misses DNS changes. The built-in
   `IHttpClientFactory` manages this for you. You just ask DI for a client.
2. **The network fails.** Not often, but at scale "not often" is every minute. The other service
   restarts, a packet is lost, an answer takes 30 seconds. **Resilience** means your code expects
   this and deals with it calmly.

```mermaid
flowchart LR
    A["Your code<br/>WeatherClient"] --> B["Handler: add API key"]
    B --> C["Handler: retry /<br/>timeout / circuit breaker"]
    C --> D["The network"]
    D --> E["Other service"]
```

Every outgoing request passes through a chain of **handlers**, the mirror image of the middleware
pipeline for incoming requests in module 09.

### The three resilience tools

| Tool | Everyday comparison | What it does |
| --- | --- | --- |
| **Timeout** | hanging up after 10 rings | stops waiting after a set time |
| **Retry** | redialling when the line was busy | tries again after a short pause, a limited number of times |
| **Circuit breaker** | the fuse in your house | after repeated failures, stops calling for a while so the other side can recover |

```mermaid
stateDiagram-v2
    [*] --> Closed
    Closed --> Open: too many failures in a row
    Open --> HalfOpen: break time has passed
    HalfOpen --> Closed: trial call succeeds
    HalfOpen --> Open: trial call fails
    note right of Closed: normal, calls go through
    note right of Open: calls fail immediately, nothing is sent
```

Only retry what is **safe to repeat**. Reading (`GET`) is safe. "Charge this card" is not, unless
the other service can recognise a repeated request.

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **`HttpClient`** | the object that sends HTTP requests |
| **`IHttpClientFactory`** | creates and recycles `HttpClient`s correctly; you get it through DI |
| **typed client** | your own class (e.g. `WeatherClient`) that wraps an `HttpClient` and offers meaningful methods |
| **`DelegatingHandler`** | a step in the outgoing pipeline that can change a request or response |
| **status code** | the three-digit result: 200 ok, 404 not found, 500 server error |
| **transient fault** | a failure that goes away by itself: a blip, a restart |
| **retry / backoff** | trying again / waiting longer between attempts |
| **jitter** | a little randomness in the wait, so a thousand clients do not all retry at the same instant |
| **circuit breaker** | stops calls to a failing service for a while |
| **Polly** | the library behind `Microsoft.Extensions.Http.Resilience` |
| **idempotent** | safe to do twice: the second time changes nothing more |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> `HttpClient` exists, with sharper edges. Create **one shared instance** per target service and
> keep it (a new one per call exhausts sockets). `IHttpClientFactory` and Polly-based resilience are
> available through the `Microsoft.Extensions.Http` packages if the application has a container;
> otherwise Polly is used directly. Check `ServicePointManager.DefaultConnectionLimit` (2 per host
> outside ASP.NET) and that TLS 1.2 or newer is enabled on older Framework versions.
>
> More: [module 22, .NET Framework for modern .NET developers](../22-dotnet-framework/README.md).

## The short version, for experienced developers

Every service calls other services, and the network fails in boring, predictable ways. This module
covers the right way to make HTTP calls in .NET and the standard patterns for surviving failure:
**timeout, retry, circuit breaker**.

## axios / fetch → .NET

| Node | .NET |
| --- | --- |
| `fetch(url)` / `axios.get(url)` | `await http.GetAsync(url, ct)` / `GetFromJsonAsync<T>` |
| `axios.create({ baseURL, headers })` | `services.AddHttpClient<MyClient>(http => { http.BaseAddress = ...; })` |
| axios interceptors | `DelegatingHandler` |
| axios throws on 4xx/5xx | **does not throw**: check `IsSuccessStatusCode` or call `EnsureSuccessStatusCode()` |
| `AbortController` | `CancellationToken` |
| `axios-retry`, `cockatiel`, `opossum` | `Microsoft.Extensions.Http.Resilience` (built on Polly) |
| `nock` / `msw` | a stub `HttpMessageHandler` (`Support/StubHandler.cs`) |

## Why `IHttpClientFactory` exists

`HttpClient` looks disposable and cheap. It is neither:

- `new HttpClient()` **per request** → each one owns a connection pool; under load you run out of
  sockets (`SocketException: address already in use`). The classic .NET outage.
- One **static** `HttpClient` forever → fixes sockets, but connections never notice DNS changes
  (blue/green deploys, failovers).

`IHttpClientFactory` pools and recycles the underlying handlers (2 minute lifetime by default) and
gives you a place to configure each downstream service once. Inject a **typed client** and you
never think about it again:

```csharp
builder.Services.AddHttpClient<WeatherClient>(http => http.BaseAddress = new Uri("https://api.weather.example/"))
    .AddHttpMessageHandler<ApiKeyHandler>()
    .AddStandardResilienceHandler();

public sealed class WeatherClient(HttpClient http) { ... }
```

Trap: a typed client is transient. Injecting it into a **singleton** captures one `HttpClient`
forever and brings the DNS problem back. Singletons should take `IHttpClientFactory` and create a
client per operation.

## The resilience patterns

| Pattern | Protects against | Notes |
| --- | --- | --- |
| **Timeout** | hanging calls that hold threads/connections | per attempt *and* overall |
| **Retry** | transient blips (503, 408, 429, connection reset) | exponential backoff **with jitter**, only for idempotent operations |
| **Circuit breaker** | hammering a service that is down | fail fast for a while, then probe |
| **Rate limiter / bulkhead** | one slow dependency eating all your capacity | cap concurrency per dependency |
| **Hedging** | tail latency | send a second request if the first is slow |
| **Fallback** | total failure | cached or default answer |

`AddStandardResilienceHandler()` gives you rate limiter → total timeout → retry → circuit breaker →
attempt timeout with sensible defaults, configurable from `appsettings.json`.

What retries can break: a `POST /payments` that timed out **may have succeeded**. Retrying it
charges twice unless the API is idempotent (an `Idempotency-Key` header). Either make it idempotent
or call `options.Retry.DisableForUnsafeHttpMethods()`.

Retry amplification: three services each retrying three times turn one failure into 27 calls.
Retry at one layer, use budgets, and let circuit breakers shed load.

## Run it

```bash
dotnet test --project modules/13-http-resilience --filter-namespace "*.Examples"
dotnet test --project modules/13-http-resilience --filter-namespace "*.Tests"
```

## Exercises, step by step

Open `Exercises/Weather.cs`. No real network is used: the tests plug in a fake handler that plays the part of the weather service and records what your code sent.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `WeatherClient`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Ask the weather service for the forecast of a city and return it. An unknown city gives `null`. Any other failure throws.

**New ideas you will use**

- The injected `HttpClient` already has a base address. You pass a **relative** path: `forecast/Oslo`.
- City names can contain spaces or special characters. `Uri.EscapeDataString("New York")` gives `New%20York`.
- A 404 here is an expected answer ("no such city"), so it becomes `null`. A 500 is not expected, so it becomes an exception.

**A plan in plain words**

1. `using var response = await http.GetAsync($"forecast/{Uri.EscapeDataString(city)}", ct);`
2. If `response.StatusCode == HttpStatusCode.NotFound`, return `null`.
3. `response.EnsureSuccessStatusCode();` throws `HttpRequestException` for every other non-2xx status.
4. `return await response.Content.ReadFromJsonAsync<Forecast>(ct);`

<details>
<summary>Hint 1</summary>

Order matters: check for 404 **before** `EnsureSuccessStatusCode`, otherwise the 404 throws.

</details>

**Common mistakes**

- A leading slash, `"/forecast/..."`. With a base address like `https://api.test/v1/` it drops the `/v1` part.
- Forgetting to pass `ct`. The caller can then not cancel a slow request.

**Check it:** `make test M=13 EX=1` &nbsp;·&nbsp; Windows: `.\course test 13 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `ApiKeyHandler`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Every request to the weather service needs an `X-Api-Key` header. Add it in one place, so that no call can forget it.

**New ideas you will use**

- Derive from `DelegatingHandler` and override `SendAsync`. Change the request, then pass it on with `base.SendAsync(request, cancellationToken)`.
- The key comes from `IOptions<WeatherOptions>` (the options pattern from module 08).

**A plan in plain words**

1. Remove any existing `X-Api-Key` header.
2. Add the header with `options.Value.ApiKey`.
3. `return base.SendAsync(request, cancellationToken);`

<details>
<summary>Hint 1</summary>

`request.Headers.Remove("X-Api-Key"); request.Headers.Add("X-Api-Key", options.Value.ApiKey);`

</details>

**Common mistakes**

- Only `Add`: if the header is already there (for example on a retry of the same request object) it now has two values and the service rejects it.
- Forgetting `base.SendAsync`. The request never leaves your process.

**Check it:** `make test M=13 EX=2` &nbsp;·&nbsp; Windows: `.\course test 13 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · `AddWeatherClient`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Write the one registration method an application calls at startup. It wires up the options, the typed client with its base address, the API-key handler, and a retry rule. It returns the `IHttpClientBuilder` so tests can attach their fake.

**New ideas you will use**

- `services.AddHttpClient<WeatherClient>((provider, http) => ...)` registers the typed client and lets you configure its `HttpClient`.
- Handlers are created by DI, so `ApiKeyHandler` must be registered itself, as transient.
- `AddResilienceHandler` adds a handler that applies resilience strategies, here a retry.

**A plan in plain words**

1. `services.Configure(configure);` and `services.AddTransient<ApiKeyHandler>();`
2. Add the typed client; inside, set `http.BaseAddress = new Uri(<BaseUrl from the options>)`.
3. `builder.AddHttpMessageHandler<ApiKeyHandler>();`
4. `builder.AddResilienceHandler("weather-retry", (pipeline, context) => pipeline.AddRetry(new HttpRetryStrategyOptions { ... }))` with `MaxRetryAttempts`, `Delay`, `BackoffType = DelayBackoffType.Constant` and `UseJitter = false`.
5. Return the builder.

<details>
<summary>Hint 1</summary>

Inside the resilience callback, read the options with `context.ServiceProvider.GetRequiredService<IOptions<WeatherOptions>>().Value`.

</details>

<details>
<summary>Hint 2</summary>

`HttpRetryStrategyOptions` already knows what is worth retrying: 5xx, 408, 429 and network errors. You do not have to list them.

</details>

**Common mistakes**

- Leaving jitter on. It is right for production, but the tests use fixed delays to stay fast and predictable.

**Check it:** `make test M=13 EX=3` &nbsp;·&nbsp; Windows: `.\course test 13 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · `CircuitBreaker`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Build the fuse yourself. After `failureThreshold` failures in a row, stop calling the operation and fail immediately. After `breakDuration`, allow one trial call: if it works, go back to normal; if not, stay open.

**New ideas you will use**

- Three states. **Closed**: normal. **Open**: reject immediately with `CircuitOpenException`. **HalfOpen**: one trial call is in progress.
- You need two private fields: the number of consecutive failures, and the time the circuit opened. Ask the injected `TimeProvider` for the time, so tests can jump forward.

**A plan in plain words**

1. At the start: if Open and the break time has not passed, throw `CircuitOpenException`. If it has passed, switch to HalfOpen and continue.
2. `try`: run the operation. On success set failures to 0, state to Closed, return the result.
3. `catch`: count the failure. If the state is HalfOpen, or the count reached the threshold, switch to Open and remember the time. Then `throw;` so the caller sees the original error.

<details>
<summary>Hint 1</summary>

`if (clock.GetUtcNow() - _openedAt < breakDuration) throw new CircuitOpenException();`

</details>

**Common mistakes**

- Counting all failures ever, not consecutive ones. A success must reset the count, otherwise three failures spread over a month open the circuit.
- Swallowing the operation's exception. The breaker observes failures; it does not hide them.

**Check it:** `make test M=13 EX=4` &nbsp;·&nbsp; Windows: `.\course test 13 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- Always dispose `HttpResponseMessage` (`using`), or the connection is not returned to the pool
  until the GC gets around to it.
- For large bodies use `HttpCompletionOption.ResponseHeadersRead` and stream.
- `HttpClient.Timeout` (default 100 s) is almost never what you want. Set explicit, short timeouts.
- Pass the request's `CancellationToken` so abandoned requests stop calling downstream.
- Outbound calls are already traced and metered (`http.client.request.duration`); `traceparent` is
  propagated for you (module 12).
- Contract-test the edges: your typed client against recorded responses, and one smoke test
  against the real thing in CI.
