using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace M12.Observability.Examples;

public partial class LoggingTour
{
    [Fact]
    public void Message_templates_keep_the_data_structured()
    {
        var logger = new FakeLogger<LoggingTour>();

        // NOT string interpolation. The placeholders are NAMES; the values travel separately.
        logger.LogInformation("Order {OrderId} placed by {Customer}", 42, "ada");

        var record = logger.LatestRecord;
        Assert.Equal("Order 42 placed by ada", record.Message);          // humans read this
        Assert.Equal("42", record.GetStructuredStateValue("OrderId"));   // machines query this: OrderId = 42
        Assert.Equal("ada", record.GetStructuredStateValue("Customer"));
    }

    [Fact]
    public void Interpolated_strings_throw_the_structure_away()
    {
        var logger = new FakeLogger<LoggingTour>();
        var orderId = 42;

#pragma warning disable CA2254 // the analyzer flags exactly this mistake
        logger.LogInformation($"Order {orderId} placed");
#pragma warning restore CA2254

        // Same text, but no OrderId field to filter on, a new "template" per order (which wrecks
        // grouping in your log tool), and the string is built even when the level is disabled.
        Assert.Equal("Order 42 placed", logger.LatestRecord.Message);
        Assert.DoesNotContain(logger.LatestRecord.StructuredState!, kv => kv.Key == "OrderId");
    }

    [Fact]
    public void Levels_and_category_filters()
    {
        var provider = new FakeLoggerProvider();
        using var factory = LoggerFactory.Create(logging => logging
            .AddProvider(provider)
            .SetMinimumLevel(LogLevel.Information)                 // "Logging:LogLevel:Default" in appsettings
            .AddFilter("Noisy.Library", LogLevel.Error));          // "Logging:LogLevel:Noisy.Library"

        var mine = factory.CreateLogger("MyApp.Orders");           // ILogger<T> uses T's full name as category
        var theirs = factory.CreateLogger("Noisy.Library.Http");

        mine.LogDebug("hidden: below the minimum");
        mine.LogInformation("shown");
        theirs.LogWarning("hidden: this category only gets Error and up");
        theirs.LogError("shown too");

        Assert.Equal(["shown", "shown too"], provider.Collector.GetSnapshot().Select(r => r.Message));
        Assert.False(mine.IsEnabled(LogLevel.Debug));
    }

    [Fact]
    public void Exceptions_go_in_the_first_argument_not_in_the_message()
    {
        var logger = new FakeLogger<LoggingTour>();
        var failure = new InvalidOperationException("disk full");

        logger.LogError(failure, "Could not save report {ReportId}", 7);

        Assert.Same(failure, logger.LatestRecord.Exception);       // full type + stack trace preserved
        Assert.Equal("Could not save report 7", logger.LatestRecord.Message);
    }

    [Fact]
    public void Scopes_attach_context_to_every_log_inside_them()
    {
        var logger = new FakeLogger<LoggingTour>();

        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = "abc-123" }))
        {
            logger.LogInformation("inside");
        }
        logger.LogInformation("outside");

        var records = logger.Collector.GetSnapshot();
        Assert.Single(records[0].Scopes);    // ASP.NET Core opens one per request (RequestId, TraceId, path)
        Assert.Empty(records[1].Scopes);
    }

    // The compiler writes the method body: no boxing, no params array, no template parsing at
    // runtime, and the level check is built in. This is the form to use in real code.
    [LoggerMessage(EventId = 2001, Level = LogLevel.Warning, Message = "Retrying {Operation}, attempt {Attempt}")]
    private static partial void LogRetry(ILogger logger, string operation, int attempt);

    [Fact]
    public void Source_generated_logging()
    {
        var logger = new FakeLogger<LoggingTour>();

        LogRetry(logger, "charge", 2);

        Assert.Equal("Retrying charge, attempt 2", logger.LatestRecord.Message);
        Assert.Equal(2001, logger.LatestRecord.Id.Id);
        Assert.Equal(LogLevel.Warning, logger.LatestRecord.Level);
    }
}

public class TracingTour
{
    private static readonly ActivitySource Source = new("M12.Examples");

    [Fact]
    public void Activities_are_spans()
    {
        var finished = new List<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "M12.Examples",   // OpenTelemetry does this for you
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = finished.Add,
        };
        ActivitySource.AddActivityListener(listener);

        using (var parent = Source.StartActivity("HandleRequest"))
        {
            parent?.SetTag("http.route", "/orders/{id}");

            using var child = Source.StartActivity("QueryDatabase");   // parent is picked up from Activity.Current
            child?.SetTag("db.rows", 3);
        }

        var request = finished.Single(a => a.OperationName == "HandleRequest");
        var query = finished.Single(a => a.OperationName == "QueryDatabase");

        Assert.Equal(request.TraceId, query.TraceId);          // one trace...
        Assert.Equal(request.SpanId, query.ParentSpanId);      // ...as a tree of spans
        Assert.Equal(3, query.GetTagItem("db.rows"));
        Assert.True(request.Duration >= query.Duration);
    }

    [Fact]
    public void Without_a_listener_tracing_costs_nothing()
    {
        using var nobodyListens = new ActivitySource("M12.Unobserved");

        Assert.Null(nobodyListens.StartActivity("Work"));   // hence the `?.` on every call
    }
}

public class MetricsTour
{
    [Fact]
    public void Counters_and_histograms()
    {
        using var services = new ServiceCollection().AddMetrics().BuildServiceProvider();
        var meterFactory = services.GetRequiredService<IMeterFactory>();

        var meter = meterFactory.Create("M12.Examples");
        var requests = meter.CreateCounter<long>("http.requests");             // only goes up: rates
        var duration = meter.CreateHistogram<double>("http.duration", "ms");   // distribution: p50/p95/p99

        using var requestCollector = new MetricCollector<long>(requests);
        using var durationCollector = new MetricCollector<double>(duration);

        requests.Add(1, new KeyValuePair<string, object?>("status", 200));
        requests.Add(1, new KeyValuePair<string, object?>("status", 500));
        duration.Record(12.5);

        Assert.Equal(2, requestCollector.GetMeasurementSnapshot().EvaluateAsCounter());
        Assert.Equal(500, requestCollector.LastMeasurement!.Tags["status"]);   // tags = dimensions. Keep them low-cardinality!
        Assert.Equal(12.5, durationCollector.LastMeasurement!.Value);
    }
}
