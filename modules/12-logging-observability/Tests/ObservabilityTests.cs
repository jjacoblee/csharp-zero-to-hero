using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace M12.Observability.Tests;

public class ObservabilityTests
{
    private sealed class Gateway(Exception? failure = null) : IPaymentGateway
    {
        public Task ChargeAsync(Order order) => failure is null ? Task.CompletedTask : Task.FromException(failure);
    }

    private static readonly Order Sample = new(42, "ada", 99m);

    [Fact]
    public async Task Ex1_Successful_charge_logs_two_structured_information_entries()
    {
        var logger = new FakeLogger<PaymentService>();

        var ok = await new PaymentService(logger, new Gateway()).ChargeAsync(Sample);

        var records = logger.Collector.GetSnapshot();
        Assert.True(ok);
        Assert.Equal(2, records.Count);
        Assert.All(records, r => Assert.Equal(LogLevel.Information, r.Level));
        Assert.Equal("Charging order 42 for ada", records[0].Message);
        Assert.Equal("42", records[0].GetStructuredStateValue("OrderId"));
        Assert.Equal("ada", records[0].GetStructuredStateValue("Customer"));
        Assert.StartsWith("Order 42 charged", records[1].Message);
        Assert.Contains(records[1].StructuredState!, kv => kv.Key == "Total");
    }

    [Fact]
    public async Task Ex1_Declined_charge_is_a_warning_with_the_exception_attached()
    {
        var logger = new FakeLogger<PaymentService>();
        var declined = new PaymentDeclinedException("insufficient funds");

        var ok = await new PaymentService(logger, new Gateway(declined)).ChargeAsync(Sample);

        var warning = logger.LatestRecord;
        Assert.False(ok);
        Assert.Equal(LogLevel.Warning, warning.Level);
        Assert.Equal("Payment declined for order 42: insufficient funds", warning.Message);
        Assert.Equal("insufficient funds", warning.GetStructuredStateValue("Reason"));
        Assert.Same(declined, warning.Exception);
    }

    [Fact]
    public async Task Ex1_Unexpected_failures_escape_without_being_logged_here()
    {
        var logger = new FakeLogger<PaymentService>();

        await Assert.ThrowsAsync<TimeoutException>(() => new PaymentService(logger, new Gateway(new TimeoutException())).ChargeAsync(Sample));

        Assert.DoesNotContain(logger.Collector.GetSnapshot(), r => r.Level >= LogLevel.Warning);
    }

    private static bool HasCorrelationId(FakeLogRecord record, string id) =>
        record.Scopes.OfType<IEnumerable<KeyValuePair<string, object>>>()
            .SelectMany(scope => scope)
            .Any(kv => kv.Key == "CorrelationId" && Equals(kv.Value, id));

    [Fact]
    public async Task Ex2_Logs_inside_the_action_carry_the_correlation_id()
    {
        var logger = new FakeLogger<ObservabilityTests>();

        await CorrelationScope.RunAsync(logger, "req-7", async () =>
        {
            await Task.Yield();
            logger.LogInformation("inside");
        });
        logger.LogInformation("outside");

        var records = logger.Collector.GetSnapshot();
        Assert.True(HasCorrelationId(records[0], "req-7"));
        Assert.False(HasCorrelationId(records[1], "req-7"));
    }

    [Fact]
    public async Task Ex2_The_scope_ends_even_when_the_action_throws()
    {
        var logger = new FakeLogger<ObservabilityTests>();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CorrelationScope.RunAsync(logger, "req-8", () => throw new InvalidOperationException()));
        logger.LogInformation("after");

        Assert.False(HasCorrelationId(logger.LatestRecord, "req-8"));
    }

    [Fact]
    public void Ex3_StockLow_is_a_generated_log_method()
    {
        var logger = new FakeLogger<ObservabilityTests>();

        logger.StockLow("KB-1", 3);

        var record = logger.LatestRecord;
        Assert.Equal(LogLevel.Warning, record.Level);
        Assert.Equal(1001, record.Id.Id);
        Assert.Equal("Stock low for KB-1: 3 left", record.Message);
        Assert.Equal("KB-1", record.GetStructuredStateValue("Sku"));
        Assert.Equal("3", record.GetStructuredStateValue("Remaining"));
        Assert.Contains(
            typeof(InventoryLog).GetMethod(nameof(InventoryLog.StockLow))!.GetCustomAttributesData(),
            a => a.AttributeType.Name == "GeneratedCodeAttribute");
    }

    [Fact]
    public void Ex4_OrderMetrics_counts_by_status_and_records_values()
    {
        using var services = new ServiceCollection().AddMetrics().BuildServiceProvider();
        var meterFactory = services.GetRequiredService<IMeterFactory>();
        var metrics = new OrderMetrics(meterFactory);
        using var processed = new MetricCollector<long>(meterFactory, OrderMetrics.MeterName, "orders.processed");
        using var value = new MetricCollector<double>(meterFactory, OrderMetrics.MeterName, "orders.value");

        metrics.Processed(20m);
        metrics.Processed(30.5m);
        metrics.Failed();

        var counts = processed.GetMeasurementSnapshot();
        Assert.Equal(2, counts.Where(m => Equals(m.Tags["status"], "ok")).Sum(m => m.Value));
        Assert.Equal(1, counts.Where(m => Equals(m.Tags["status"], "failed")).Sum(m => m.Value));
        Assert.Equal([20d, 30.5d], value.GetMeasurementSnapshot().Select(m => m.Value));
    }

    private static (ActivityListener Listener, List<Activity> Stopped) Listen()
    {
        var stopped = new List<Activity>();
        var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "M12.Orders",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = activity => { lock (stopped) stopped.Add(activity); },
        };
        ActivitySource.AddActivityListener(listener);
        return (listener, stopped);
    }

    [Fact]
    public async Task Ex5_TraceAsync_records_a_successful_span()
    {
        var (listener, stopped) = Listen();
        using var _ = listener;

        var result = await OrderTracing.TraceAsync("Ex5.Success", 42, async () => { await Task.Yield(); return "done"; });

        Activity span;
        lock (stopped) span = Assert.Single(stopped, a => a.OperationName == "Ex5.Success");
        Assert.Equal("done", result);
        Assert.Equal(42, span.GetTagItem("order.id"));
        Assert.Equal(ActivityStatusCode.Ok, span.Status);
    }

    [Fact]
    public async Task Ex5_TraceAsync_marks_failures_and_rethrows()
    {
        var (listener, stopped) = Listen();
        using var _ = listener;

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            OrderTracing.TraceAsync<int>("Ex5.Failure", 7, () => throw new InvalidOperationException("kaput")));

        Activity span;
        lock (stopped) span = Assert.Single(stopped, a => a.OperationName == "Ex5.Failure");
        Assert.Equal(ActivityStatusCode.Error, span.Status);
        Assert.Equal("kaput", span.StatusDescription);
    }

    [Fact]
    public async Task Ex5_TraceAsync_works_when_nobody_listens() =>
        Assert.Equal(5, await OrderTracing.TraceAsync("Ex5.Unobserved", 1, () => Task.FromResult(5)));
}
