using Microsoft.Extensions.Options;
using TaskTracker.Api.Features.Tasks;

namespace TaskTracker.Api.Infrastructure;

/// <summary>
/// A background service (module 14): wakes up on an interval, counts overdue tasks and publishes
/// the number as a metric. It is a singleton, so it creates a DI scope per run to get the
/// scoped TaskService/DbContext (module 07, captive dependencies).
/// </summary>
public sealed partial class OverdueScanner(
    IServiceScopeFactory scopes,
    IOptions<TaskTrackerOptions> options,
    TimeProvider clock,
    TaskMetrics metrics,
    ILogger<OverdueScanner> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.OverdueScanInterval, clock);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await ScanOnceAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // normal shutdown
        }
    }

    public async Task ScanOnceAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var overdue = await scope.ServiceProvider.GetRequiredService<TaskService>().CountOverdueAsync(ct);

            metrics.SetOverdue(overdue);
            LogScan(overdue);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogScanFailed(ex);   // one bad run must not kill the loop
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Overdue scan found {Count} task(s)")]
    private partial void LogScan(int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Overdue scan failed")]
    private partial void LogScanFailed(Exception exception);
}
