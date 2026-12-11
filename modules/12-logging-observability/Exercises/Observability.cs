using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Logging;

namespace M12.Observability.Exercises;

public record Order(int Id, string Customer, decimal Total);

public sealed class PaymentDeclinedException(string reason) : Exception($"Declined: {reason}")
{
    public string Reason { get; } = reason;
}

public interface IPaymentGateway
{
    Task ChargeAsync(Order order);   // throws PaymentDeclinedException
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 1: Structured logging. ChargeAsync must write, using message TEMPLATES (not $""):
//   1. before calling the gateway  Information  "Charging order {OrderId} for {Customer}"
//   2. on success                  Information  "Order {OrderId} charged {Total}"            -> return true
//   3. on PaymentDeclinedException Warning      "Payment declined for order {OrderId}: {Reason}"
//                                  with the exception object attached                        -> return false
//   Any other exception must escape, unlogged here (the global handler logs it once).
// ---------------------------------------------------------------------------------------------
public sealed class PaymentService(ILogger<PaymentService> logger, IPaymentGateway gateway)
{
    public async Task<bool> ChargeAsync(Order order)
    {
        await gateway.ChargeAsync(order);
        throw new NotImplementedException("TODO");
    }
}

public static class CorrelationScope
{
    // EXERCISE 2: Log scopes. Run `action` inside a scope whose state is a
    //   Dictionary<string, object> with the single entry "CorrelationId" = correlationId.
    //   The scope must end when the action finishes, including when it throws.
    public static async Task RunAsync(ILogger logger, string correlationId, Func<Task> action)
    {
        throw new NotImplementedException("TODO");
    }
}

// EXERCISE 3: High-performance logging. Turn StockLow into a source-generated [LoggerMessage]
//   partial method:  EventId 1001, Warning, "Stock low for {Sku}: {Remaining} left".
//   (Signature: public static partial void StockLow(this ILogger logger, string sku, int remaining);)
public static partial class InventoryLog
{
    public static void StockLow(this ILogger logger, string sku, int remaining) =>
        throw new NotImplementedException("TODO");
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 4: Metrics. Using the injected IMeterFactory, create a meter named OrderMetrics.MeterName with
//   - a Counter<long>      "orders.processed"  tagged status = "ok" or "failed"
//   - a Histogram<double>  "orders.value"      recording the order total of successful orders
//   Processed(total): counter +1 with status=ok, and record the total.   Failed(): counter +1 with status=failed.
// ---------------------------------------------------------------------------------------------
public sealed class OrderMetrics
{
    public const string MeterName = "M12.Orders";

    // TODO: fields for your instruments

    public OrderMetrics(IMeterFactory meterFactory)
    {
        // TODO
    }

    public void Processed(decimal total)
    {
        throw new NotImplementedException("TODO");
    }

    public void Failed()
    {
        throw new NotImplementedException("TODO");
    }
}

public static class OrderTracing
{
    public static readonly ActivitySource Source = new("M12.Orders");

    // EXERCISE 5: Tracing. Wrap `work` in an activity (span) started from Source:
    //   - operation name = `operation`, with the tag "order.id" = orderId
    //   - on success: status Ok, return the result
    //   - on exception: status Error with the exception message as description, then rethrow
    //   - the activity must be stopped either way (hint: `using`)
    //   Remember StartActivity returns null when nobody is listening.
    public static async Task<T> TraceAsync<T>(string operation, int orderId, Func<Task<T>> work)
    {
        return await work(); // TODO: no span yet
    }
}
