# 12 · Logging and observability

**Level:** intermediate → advanced · **Time:** 2–3 hours · **Prerequisites:** 07, 08

<!-- real-world:start -->
## Real-world example

**The situation.** "It stopped working sometime Tuesday." The log has 2 GB of `Processing...` lines
and not one order number.

**What goes wrong.** `Console.WriteLine` with no context. No metrics, so nobody saw the queue grow
for six hours. No way to follow one order through the three services it passed. Finding the cause
takes two days of reading text files.

**The solved pattern.** **Logs with fields, numbers over time, and one id per journey.** Structured
logs keep `OrderId` and `Line` as fields you can search. Metrics count rates and queue lengths so an
alert fires before the line stops. Traces carry one id across services (OpenTelemetry, the standard
most monitoring tools accept). Exercise 1 writes structured logs, 2 carries a correlation id, 3
makes logging cheap, 4 records metrics, and 5 traces a request. Module 35 uses all of this when
production breaks.

**Interview version:** "How would you debug a slow API?"
**Job version:** answer "what happened to order 4711 at 14:02?" with one search, not two days of
reading.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

Once your program runs on a server, you cannot watch it or attach a debugger. **Observability**
means the program tells you what it is doing, through three kinds of signals:

```mermaid
flowchart LR
    APP["Your running app"] --> L["<b>Logs</b><br/>a diary: 'what happened?'<br/>one line per event"]
    APP --> M["<b>Metrics</b><br/>numbers over time: 'how many? how fast?'<br/>cheap, good for dashboards and alerts"]
    APP --> T["<b>Traces</b><br/>the journey of ONE request:<br/>'where did the time go?'"]
```

| Question you have at 3 a.m. | Signal |
| --- | --- |
| "Is something wrong?" | a metric crossing a limit raises an alert |
| "Where is it slow or failing?" | a trace shows which step |
| "Why exactly?" | the logs of that request tell the story |

**Logs.** Each log line has a **level** that says how serious it is. From quiet to loud: `Trace`,
`Debug`, `Information`, `Warning`, `Error`, `Critical`. In production you usually keep
`Information` and above.

The one logging rule to remember: write a **message template** with named holes, and pass the
values separately.

```csharp
logger.LogInformation("Order {OrderId} charged {Total}", order.Id, order.Total);   // good
logger.LogInformation($"Order {order.Id} charged {order.Total}");                  // bad
```

Both print the same text. But the first also stores `OrderId = 42` as a separate field, so you can
later ask your log system for "all lines where OrderId is 42". That is **structured logging**.

**Metrics** are numbers with a name: a **counter** only goes up (orders processed), a
**histogram** records a spread of values (order totals, request durations). **Tags** slice a
metric: `orders.processed` with `status=ok` or `status=failed`.

**Traces** are made of **spans**. A span is one timed step with a name, a start and an end. Spans
nest, which gives you a picture like this for one request:

```mermaid
gantt
    title One request, as a trace
    dateFormat X
    axisFormat %L ms
    section API
    POST /orders            :0, 120
    section Service
    charge-order            :10, 100
    section Database
    INSERT order            :30, 60
    section Payment gateway
    HTTP POST /charge       :60, 95
```

In .NET a span is called an `Activity`. **OpenTelemetry** is the vendor-neutral standard that
ships all three signals to whichever tool your company uses.

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **`ILogger<T>`** | the logger you inject; `T` names the class the lines come from |
| **log level** | how serious a line is: Information, Warning, Error, ... |
| **message template** | text with `{Named}` holes; values are passed separately |
| **structured logging** | logs stored as fields you can query, not just text |
| **scope** | extra fields attached to every log line written inside a block |
| **correlation id** | one id shared by all log lines of one request, to find them together |
| **`[LoggerMessage]`** | an attribute that makes the compiler generate a fast logging method |
| **counter / histogram** | a number that only goes up / a recorded spread of values |
| **tag** | a label on a measurement, like `status=ok` |
| **span / `Activity`** | one timed step inside a trace |
| **`ActivitySource`** | the object that creates activities (spans) |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> The built-in `ILogger<T>` pipeline is not there by default. Framework code bases mostly use
> **log4net**, **NLog** or **Serilog** directly, configured in `web.config` or code. Structured
> logging, levels, scopes and correlation ids are the same ideas. `Microsoft.Extensions.Logging`
> runs on Framework if the team adds it, and OpenTelemetry has instrumentation for classic ASP.NET;
> `System.Diagnostics.Activity` comes from the `System.Diagnostics.DiagnosticSource` package.
>
> More: [module 22, .NET Framework for modern .NET developers](../22-dotnet-framework/README.md).

## The short version, for experienced developers

When production misbehaves you cannot attach a debugger. What you have is what the code emitted:
**logs** (what happened), **metrics** (how much, how fast) and **traces** (where the time went
across services). .NET has all three built into the base class library, and OpenTelemetry simply
subscribes to them.

## Node → .NET

| Node | .NET |
| --- | --- |
| `pino` / `winston` logger | `ILogger<T>` (injected; provider-agnostic) |
| `logger.info({ orderId }, 'order placed')` | `logger.LogInformation("Order {OrderId} placed", orderId)` |
| `logger.child({ requestId })` | `using (logger.BeginScope(new Dictionary<string, object> { ["RequestId"] = id }))` |
| `LOG_LEVEL=debug` | `Logging:LogLevel:Default` in config (per category, changeable without redeploy) |
| `AsyncLocalStorage` request context | `Activity.Current` (flows across `await` automatically) |
| `@opentelemetry/api` tracer / span | `ActivitySource` / `Activity` |
| `prom-client` counter / histogram | `Meter` → `Counter<T>` / `Histogram<T>` |
| `@opentelemetry/sdk-node` | `OpenTelemetry.Extensions.Hosting` + exporters |

## Logging rules that matter

**1. Templates, not interpolation.**

```csharp
logger.LogInformation("Order {OrderId} placed by {Customer}", order.Id, order.Customer);   // yes
logger.LogInformation($"Order {order.Id} placed by {order.Customer}");                      // no
```

The first keeps `OrderId = 42` as a queryable field and one stable template to group by. The second
is just text, and builds the string even when the level is off.

**2. Levels mean something.**

| Level | Use for | Production default |
| --- | --- | --- |
| `Trace` / `Debug` | developer detail | off |
| `Information` | business-relevant events (order placed) | on |
| `Warning` | handled but unexpected (retry, declined payment) | on |
| `Error` | an operation failed | on, alert on rate |
| `Critical` | the process cannot continue | page someone |

**3. Pass the exception object** as the first argument. `ex.Message` alone loses the type and stack.

**4. Log once.** Catch-log-rethrow at every layer gives five entries per failure. Let it bubble to
the global handler unless you add context or handle it.

**5. Never log secrets or personal data.** Tokens, passwords, full card numbers, email bodies.

**6. Use `[LoggerMessage]`** for anything on a hot path: the source generator writes an
allocation-free method with the level check built in.

```csharp
[LoggerMessage(EventId = 1001, Level = LogLevel.Warning, Message = "Stock low for {Sku}: {Remaining} left")]
public static partial void StockLow(this ILogger logger, string sku, int remaining);
```

## Metrics

```csharp
public sealed class OrderMetrics(IMeterFactory factory)
{
    private readonly Counter<long> _processed = factory.Create("Shop.Orders").CreateCounter<long>("orders.processed");
    public void Processed(string status) => _processed.Add(1, new KeyValuePair<string, object?>("status", status));
}
```

Counter (rates), Histogram (latency percentiles), UpDownCounter / ObservableGauge (current values).
Tags are dimensions; each distinct combination is a time series you pay for, so never tag with
user ids, order ids or URLs with ids in them.

ASP.NET Core, `HttpClient`, Kestrel and EF Core already publish metrics. Watch them live:

```bash
dotnet tool install -g dotnet-counters
dotnet-counters monitor -n TaskTracker.Api --counters Microsoft.AspNetCore.Hosting,TaskTracker
```

## Tracing

An `Activity` is a span. ASP.NET Core starts one per request and reads/writes the W3C
`traceparent` header; `HttpClient` propagates it downstream, so a trace follows a request across
services without any code from you. Add your own spans around meaningful work:

```csharp
using var activity = Source.StartActivity("ChargeCard");   // null when nobody is listening
activity?.SetTag("order.id", order.Id);
```

Every `ILogger` entry written inside a span is stamped with its `TraceId`, which is how you jump
from a slow trace to its logs.

## Wiring OpenTelemetry (what you would add to the capstone)

```csharp
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("TaskTracker.Api"))
    .WithTracing(t => t.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation().AddSource("TaskTracker"))
    .WithMetrics(m => m.AddAspNetCoreInstrumentation().AddRuntimeInstrumentation().AddMeter("TaskTracker"))
    .UseOtlpExporter();   // to an OTel collector, Aspire dashboard, Grafana, Datadog, App Insights...
```

.NET Aspire's `ServiceDefaults` project does exactly this and gives you a local dashboard.

## Run it

```bash
dotnet test --project modules/12-logging-observability --filter-namespace "*.Examples"
dotnet test --project modules/12-logging-observability --filter-namespace "*.Tests"
```

## Exercises, step by step

Open `Exercises/Observability.cs`. The tests capture what your code logs, measures and traces, and check it exactly, so copy message templates character for character from the exercise comments.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `PaymentService`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Charge an order through a payment gateway and log what happens: one line before the charge, one on success, and a warning if the payment is declined. Return `true` or `false`.

**New ideas you will use**

- Use a message template with named holes, never `$"..."`.
- A declined card is a normal business event: log it as a **Warning** and return `false`. Any other exception is a bug or outage: let it escape without logging it here, because the global error handler logs it once.
- When logging an exception, pass it as the **first** argument. The logger then stores the full stack trace.

**A plan in plain words**

1. `LogInformation("Charging order {OrderId} for {Customer}", order.Id, order.Customer)`.
2. `try`: call the gateway, log `"Order {OrderId} charged {Total}"`, return `true`.
3. `catch (PaymentDeclinedException ex)`: `LogWarning(ex, "Payment declined for order {OrderId}: {Reason}", order.Id, ex.Reason)`, return `false`.

<details>
<summary>Hint 1</summary>

The values are matched to the holes by **position**, not by name: first value fills the first hole.

</details>

**Common mistakes**

- `logger.LogWarning("... {Reason}", ex)`: this puts the exception into a hole as text and loses the stack trace.
- Catching `Exception` and logging everything: the same error is then logged twice, here and in the global handler.

**Check it:** `make test M=12 EX=1` &nbsp;·&nbsp; Windows: `.\course test 12 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `CorrelationScope.RunAsync`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Run an action so that every log line written while it runs carries a `CorrelationId` field, without the code inside having to know about it.

**New ideas you will use**

- `logger.BeginScope(state)` returns an `IDisposable`. Lines logged before it is disposed carry the state.
- A `Dictionary<string, object>` as state becomes named fields.

**A plan in plain words**

1. `using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))`
2. Inside the block: `await action();`

<details>
<summary>Hint 1</summary>

`using` disposes at the end of the block even when an exception is thrown, which is exactly the "scope must end when the action throws" requirement.

</details>

**Common mistakes**

- `return action();` without `await` inside the `using`: the method returns, and the scope ends, before the action has finished.

**Check it:** `make test M=12 EX=2` &nbsp;·&nbsp; Windows: `.\course test 12 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · `InventoryLog.StockLow`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Replace a hand-written logging call with a source-generated one. You write only the method's signature and an attribute; the compiler writes the body.

**New ideas you will use**

- The class must be `static partial`, the method `static partial` with no body.
- Hole names in the message are matched to parameter names, ignoring case: `{Sku}` takes `sku`.

**A plan in plain words**

1. Add `[LoggerMessage(EventId = 1001, Level = LogLevel.Warning, Message = "Stock low for {Sku}: {Remaining} left")]`.
2. Declare `public static partial void StockLow(this ILogger logger, string sku, int remaining);`

<details>
<summary>Hint 1</summary>

`this ILogger logger` makes it an extension method, so callers write `logger.StockLow("A-1", 3)`.

</details>

**Common mistakes**

- Giving the method a body. The generator provides the other half; two bodies do not compile.

**Check it:** `make test M=12 EX=3` &nbsp;·&nbsp; Windows: `.\course test 12 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · `OrderMetrics`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Count processed orders, split into successful and failed, and record the value of each successful order.

**New ideas you will use**

- A `Meter` is a named group of instruments. Get it from the injected `IMeterFactory` (so it is testable), then create instruments from it once, in the constructor.
- A tag is a `KeyValuePair<string, object?>` passed with the measurement.

**A plan in plain words**

1. Constructor: `var meter = meterFactory.Create(MeterName);`, then `CreateCounter<long>("orders.processed")` and `CreateHistogram<double>("orders.value")`. Keep both in fields.
2. `Processed(total)`: add 1 to the counter with tag `status` = `ok`, and record `(double)total` in the histogram.
3. `Failed()`: add 1 to the same counter with tag `status` = `failed`.

<details>
<summary>Hint 1</summary>

`_processed.Add(1, new KeyValuePair<string, object?>("status", "ok"));`

</details>

**Common mistakes**

- Two counters, `orders.ok` and `orders.failed`. One counter with a tag is the convention: dashboards can then show the total and the split.
- Tags with endless different values (an order id, a user id). Every distinct value creates a new time series and metric systems choke on it.

**Check it:** `make test M=12 EX=4` &nbsp;·&nbsp; Windows: `.\course test 12 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · `OrderTracing.TraceAsync`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Wrap a piece of work in a span, so a trace shows how long it took, which order it was for, and whether it succeeded.

**New ideas you will use**

- `Source.StartActivity(name)` starts a span. It returns `null` when no one is collecting traces, so every use needs `?.`.
- `using var activity = ...` stops the span when the method ends, whatever happens.

**A plan in plain words**

1. Start the activity and set the tag `order.id`.
2. `try`: `var result = await work();`, set status `ActivityStatusCode.Ok`, return the result.
3. `catch (Exception ex)`: set status `ActivityStatusCode.Error` with `ex.Message`, then `throw;`.

<details>
<summary>Hint 1</summary>

`activity?.SetStatus(ActivityStatusCode.Error, ex.Message);`

</details>

**Common mistakes**

- `throw ex;` instead of `throw;`. It resets the stack trace, so the error appears to come from your wrapper.
- `activity.SetTag(...)` without `?`. Works in the test, crashes in any environment where tracing is switched off.

**Check it:** `make test M=12 EX=5` &nbsp;·&nbsp; Windows: `.\course test 12 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- Logs are for events, metrics are for aggregates. Counting log lines to build a dashboard is
  slow and expensive; emit a counter.
- Decide log levels per category in configuration, not in code.
- Alert on symptoms users feel (error rate, latency percentiles, saturation), not on every exception.
- Use `IMeterFactory` (DI) rather than `new Meter(...)`: it makes metrics testable and isolates tests.
- Sampling: keep 100% of error traces and a small share of the rest (tail sampling in the collector).
- A health check endpoint is not observability. It answers "should the load balancer send
  traffic here", nothing more (module 20).
