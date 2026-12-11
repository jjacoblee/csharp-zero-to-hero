# Solutions explained · 12 · Logging and observability

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### PaymentService

*Traced with Order(42, "Ada", 99.50) and a gateway that declines*

![Line-by-line walkthrough of PaymentService](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
public sealed class PaymentService(ILogger<PaymentService> logger, IPaymentGateway gateway)
{
    public async Task<bool> ChargeAsync(Order order)
    {
        logger.LogInformation("Charging order {OrderId} for {Customer}", order.Id, order.Customer);

        try
        {
            await gateway.ChargeAsync(order);
            logger.LogInformation("Order {OrderId} charged {Total}", order.Id, order.Total);
            return true;
        }
        catch (PaymentDeclinedException ex)
        {
            logger.LogWarning(ex, "Payment declined for order {OrderId}: {Reason}", order.Id,
                ex.Reason);
            return false;
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The logger is injected. Its type argument becomes the log CATEGORY, so every line says where it came from. | `category = PaymentService` |
| 5 | A message TEMPLATE with named holes. The values are passed separately, not glued into the text. | `text: Charging order 42 for Ada`<br>`OrderId = 42, Customer = "Ada"` |
| 9 | Call the payment gateway. This time it throws PaymentDeclinedException. | `declined: card expired` |
| 13 | A decline is an expected business outcome, not a crash. | `ex.Reason = "card expired"` |
| 15 | Warning level. The exception goes FIRST, as its own argument, so its stack trace is kept. | `WARN Payment declined for order 42`<br>`OrderId = 42, Reason = card expired` |
| 17 | Report the outcome to the caller. | `returns false` |
| 10 | On success, this line would have logged the amount and the method returned true. | `(success) INFO Order 42 charged 99.50` |

**Why it is written this way**

- With a template the log system stores `OrderId = 42` as a searchable field. With string interpolation (`$"...{order.Id}"`) it only gets flat text, and you are back to searching with regular expressions.
- Using the **same** property name (`OrderId`) in every message is what makes "show me everything about order 42" a one-line query.
- Levels carry meaning: Information for normal flow, Warning for an expected problem, Error for something a person must look at.

## Exercise 2

### CorrelationScope.RunAsync

*Traced with correlationId = "req-7" and an action that logs twice*

![Line-by-line walkthrough of CorrelationScope.RunAsync](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public static async Task RunAsync(ILogger logger, string correlationId, Func<Task> action)
{
    using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
    {
        await action();
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Open a scope: a set of properties attached to EVERY log line written until it closes. | `scope: CorrelationId = "req-7"` |
| 5 | The action runs. It logs without knowing anything about the scope... | `INFO step one   [CorrelationId = req-7]` |
| 5 | ...even from other classes, and even after an await: the scope follows the async flow. | `INFO step one   [CorrelationId = req-7]`<br>`INFO step two   [CorrelationId = req-7]` |
| 3 | Leaving the using block closes the scope, also when the action throws. | `scope closed` |

**Why it is written this way**

- Passing a correlation id as a parameter through every method does not scale. A scope attaches it once, at the edge.
- The state is a dictionary (key and value) so that it becomes a named field. A plain string scope would only be text.
- ASP.NET Core opens such a scope for every request (with the request id), which is why web logs can be grouped by request.

## Exercise 3

### InventoryLog.StockLow

*A log method whose body is written by the compiler*

![Line-by-line walkthrough of InventoryLog.StockLow](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public static partial class InventoryLog
{
    [LoggerMessage(EventId = 1001, Level = LogLevel.Warning,
        Message = "Stock low for {Sku}: {Remaining} left")]
    public static partial void StockLow(this ILogger logger, string sku, int remaining);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | 'partial' means: part of this class is written elsewhere. Here, by a source generator during the build. |  |
| 3 | The attribute holds everything fixed about the message: id, level and template. | `EventId 1001, Warning` |
| 5 | You write only the signature. Parameter names match the holes in the template. | `sku -> {Sku}`<br>`remaining -> {Remaining}` |
| 5 | The generated body first checks whether Warning is enabled, then logs without boxing or allocating. | `logger.StockLow("KB-1", 3)`<br>`WARN Stock low for KB-1: 3 left` |

**Why it is written this way**

- An ordinary `LogWarning("...", sku, remaining)` parses the template and boxes the `int` on every call, even when the level is switched off. On a hot path that is measurable.
- The generated method is strongly typed: passing arguments in the wrong order or forgetting one is a compile error.
- All messages of an area end up in one file with stable event ids, which helps when writing alerts.

## Exercise 4

### OrderMetrics

*Traced with  Processed(20)  Processed(30)  Failed()*

![Line-by-line walkthrough of OrderMetrics](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public sealed class OrderMetrics
{
    public const string MeterName = "M12.Orders";

    private readonly Counter<long> _processed;
    private readonly Histogram<double> _value;

    public OrderMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);
        _processed = meter.CreateCounter<long>("orders.processed");
        _value = meter.CreateHistogram<double>("orders.value");
    }

    public void Processed(decimal total)
    {
        _processed.Add(1, new KeyValuePair<string, object?>("status", "ok"));
        _value.Record((double)total);
    }

    public void Failed()
    {
        _processed.Add(1, new KeyValuePair<string, object?>("status", "failed"));
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 10 | A meter is a named group of instruments. Creating it through the factory makes it testable and tied to DI. | `meter "M12.Orders"` |
| 11 | A counter only ever goes up: 'how many?' | `orders.processed = 0` |
| 12 | A histogram records the spread of values: 'how big, typically?' | `orders.value = [ ]` |
| 17 | Processed(20): add 1, labelled with a TAG. Tags split one number into slices. | `orders.processed {ok} = 1` |
| 18 | And record the order value. | `orders.value = [20]` |
| 17 | Processed(30). | `orders.processed {ok} = 2`<br>`orders.value = [20, 30]` |
| 23 | Failed(): the SAME counter with a different tag value. | `orders.processed {ok} = 2`<br>`orders.processed {failed} = 1` |

**Why it is written this way**

- Logs describe single events. Metrics are cheap running totals that answer "how many per minute" and "how slow at the 95th percentile" without storing every event.
- One counter with a `status` tag beats two counters: dashboards can show the total, the split, or the failure **rate** from the same data.
- Keep tag values to a small fixed set. A tag with a customer id would create one time series per customer.

## Exercise 5

### OrderTracing.TraceAsync

*Traced with operation = "charge", orderId = 42*

![Line-by-line walkthrough of OrderTracing.TraceAsync](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public static async Task<T> TraceAsync<T>(string operation, int orderId, Func<Task<T>> work)
{
    using var activity = Source.StartActivity(operation);
    activity?.SetTag("order.id", orderId);

    try
    {
        var result = await work();
        activity?.SetStatus(ActivityStatusCode.Ok);
        return result;
    }
    catch (Exception ex)
    {
        activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
        throw;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Start a span: a timed piece of work. It returns NULL when nobody is listening, which costs nothing. | `span "charge" started` |
| 4 | '?.' means 'only if not null'. Tags are searchable facts about this span. | `order.id = 42` |
| 8 | Run the real work inside the span. Anything it starts becomes a child span automatically. | `work running ... 120 ms` |
| 9 | Success: mark the span Ok. | `status = Ok` |
| 10 | Return the result; 'using' ends the span and records its duration. | `span ended: 120 ms` |
| 14 | If the work throws: mark the span as an error with the message... | `(on failure) status = Error` |
| 15 | ...and rethrow. Tracing must observe, never swallow. | `(on failure) exception continues` |

**Why it is written this way**

- A trace shows one request as a tree of timed spans across services. It answers "where did the 2 seconds go?", which neither logs nor metrics can.
- `throw;` (without `ex`) keeps the original stack trace. `throw ex;` would reset it.
- `Activity` and `ActivitySource` are the .NET names for OpenTelemetry's span and tracer; exporting them is configuration, not code.
