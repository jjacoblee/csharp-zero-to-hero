from lib import *


class S12E1(Sol):
    title = "12 · Solution 1 · PaymentService"
    goal = "Traced with Order(42, \"Ada\", 99.50) and a gateway that declines"
    module, anchor = "12", "class PaymentService("
    steps = [
        ("ILogger<PaymentService>", "The logger is injected. Its type argument becomes the log CATEGORY, so every line says where it came from.", "category = PaymentService"),
        ("Charging order {OrderId}", "A message TEMPLATE with named holes. The values are passed separately, not glued into the text.", 'text: Charging order 42 for Ada\nOrderId = 42, Customer = "Ada"'),
        ("await gateway.ChargeAsync", "Call the payment gateway. This time it throws PaymentDeclinedException.", "declined: card expired"),
        ("catch (PaymentDeclinedException ex)", "A decline is an expected business outcome, not a crash.", 'ex.Reason = "card expired"'),
        ("LogWarning", "Warning level. The exception goes FIRST, as its own argument, so its stack trace is kept.", "WARN Payment declined for order 42\nOrderId = 42, Reason = card expired"),
        ("return false", "Report the outcome to the caller.", "returns false"),
        ("charged {Total}", "On success, this line would have logged the amount and the method returned true.", "(success) INFO Order 42 charged 99.50"),
    ]
    why = [
        "With a template the log system stores `OrderId = 42` as a searchable field. With string interpolation (`$\"...{order.Id}\"`) it only gets flat text, and you are back to searching with regular expressions.",
        "Using the **same** property name (`OrderId`) in every message is what makes \"show me everything about order 42\" a one-line query.",
        "Levels carry meaning: Information for normal flow, Warning for an expected problem, Error for something a person must look at.",
    ]


class S12E2(Sol):
    title = "12 · Solution 2 · CorrelationScope.RunAsync"
    goal = 'Traced with correlationId = "req-7" and an action that logs twice'
    module, anchor = "12", "RunAsync(ILogger"
    steps = [
        ("BeginScope", "Open a scope: a set of properties attached to EVERY log line written until it closes.", 'scope: CorrelationId = "req-7"'),
        ("await action()", "The action runs. It logs without knowing anything about the scope...", 'INFO step one   [CorrelationId = req-7]'),
        ("await action()", "...even from other classes, and even after an await: the scope follows the async flow.", 'INFO step one   [CorrelationId = req-7]\nINFO step two   [CorrelationId = req-7]'),
        ("using", "Leaving the using block closes the scope, also when the action throws.", "scope closed"),
    ]
    why = [
        "Passing a correlation id as a parameter through every method does not scale. A scope attaches it once, at the edge.",
        "The state is a dictionary (key and value) so that it becomes a named field. A plain string scope would only be text.",
        "ASP.NET Core opens such a scope for every request (with the request id), which is why web logs can be grouped by request.",
    ]


class S12E3(Sol):
    title = "12 · Solution 3 · InventoryLog.StockLow"
    goal = "A log method whose body is written by the compiler"
    module, anchor = "12", "partial class InventoryLog"
    steps = [
        ("static partial class", "'partial' means: part of this class is written elsewhere. Here, by a source generator during the build.", ""),
        ("[LoggerMessage", "The attribute holds everything fixed about the message: id, level and template.", "EventId 1001, Warning"),
        ("static partial void StockLow", "You write only the signature. Parameter names match the holes in the template.", "sku -> {Sku}\nremaining -> {Remaining}"),
        ("static partial void StockLow", "The generated body first checks whether Warning is enabled, then logs without boxing or allocating.", 'logger.StockLow("KB-1", 3)\nWARN Stock low for KB-1: 3 left'),
    ]
    why = [
        "An ordinary `LogWarning(\"...\", sku, remaining)` parses the template and boxes the `int` on every call, even when the level is switched off. On a hot path that is measurable.",
        "The generated method is strongly typed: passing arguments in the wrong order or forgetting one is a compile error.",
        "All messages of an area end up in one file with stable event ids, which helps when writing alerts.",
    ]


class S12E4(Sol):
    title = "12 · Solution 4 · OrderMetrics"
    goal = "Traced with  Processed(20)  Processed(30)  Failed()"
    module, anchor = "12", "class OrderMetrics"
    steps = [
        ("meterFactory.Create", "A meter is a named group of instruments. Creating it through the factory makes it testable and tied to DI.", 'meter "M12.Orders"'),
        ("CreateCounter", "A counter only ever goes up: 'how many?'", "orders.processed = 0"),
        ("CreateHistogram", "A histogram records the spread of values: 'how big, typically?'", "orders.value = [ ]"),
        ('"status", "ok"', "Processed(20): add 1, labelled with a TAG. Tags split one number into slices.", "orders.processed {ok} = 1"),
        ("_value.Record", "And record the order value.", "orders.value = [20]"),
        ('"status", "ok"', "Processed(30).", "orders.processed {ok} = 2\norders.value = [20, 30]"),
        ('"status", "failed"', "Failed(): the SAME counter with a different tag value.", "orders.processed {ok} = 2\norders.processed {failed} = 1"),
    ]
    why = [
        "Logs describe single events. Metrics are cheap running totals that answer \"how many per minute\" and \"how slow at the 95th percentile\" without storing every event.",
        "One counter with a `status` tag beats two counters: dashboards can show the total, the split, or the failure **rate** from the same data.",
        "Keep tag values to a small fixed set. A tag with a customer id would create one time series per customer.",
    ]


class S12E5(Sol):
    title = "12 · Solution 5 · OrderTracing.TraceAsync"
    goal = 'Traced with operation = "charge", orderId = 42'
    module, anchor = "12", "TraceAsync<T>("
    steps = [
        ("StartActivity", "Start a span: a timed piece of work. It returns NULL when nobody is listening, which costs nothing.", 'span "charge" started'),
        ("SetTag", "'?.' means 'only if not null'. Tags are searchable facts about this span.", "order.id = 42"),
        ("await work()", "Run the real work inside the span. Anything it starts becomes a child span automatically.", "work running ... 120 ms"),
        ("ActivityStatusCode.Ok", "Success: mark the span Ok.", "status = Ok"),
        ("return result", "Return the result; 'using' ends the span and records its duration.", "span ended: 120 ms"),
        ("ActivityStatusCode.Error", "If the work throws: mark the span as an error with the message...", "(on failure) status = Error"),
        ("throw;", "...and rethrow. Tracing must observe, never swallow.", "(on failure) exception continues"),
    ]
    why = [
        "A trace shows one request as a tree of timed spans across services. It answers \"where did the 2 seconds go?\", which neither logs nor metrics can.",
        "`throw;` (without `ex`) keeps the original stack trace. `throw ex;` would reset it.",
        "`Activity` and `ActivitySource` are the .NET names for OpenTelemetry's span and tracer; exporting them is configuration, not code.",
    ]
