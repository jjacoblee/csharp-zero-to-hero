using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace M14.BackgroundServices.Exercises;

public interface IHeartbeatSink
{
    Task BeatAsync(DateTimeOffset at, CancellationToken ct);
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 1: A timer-driven worker. Every `interval`, call sink.BeatAsync(clock.GetUtcNow(), token).
//   - use a PeriodicTimer built on the injected TimeProvider: new PeriodicTimer(interval, clock)
//   - a failing sink must not end the loop: log the error and keep ticking
//   - when the stopping token fires, finish quietly (no exception out of ExecuteAsync)
// ---------------------------------------------------------------------------------------------
public sealed class HeartbeatService(IHeartbeatSink sink, TimeProvider clock, TimeSpan interval, ILogger<HeartbeatService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.CompletedTask;
        throw new NotImplementedException("TODO");
    }
}

/// <summary>A unit of background work. It receives a scoped IServiceProvider, like a request does.</summary>
public delegate Task WorkItem(IServiceProvider services, CancellationToken ct);

public interface IBackgroundQueue
{
    ValueTask EnqueueAsync(WorkItem work, CancellationToken ct = default);
    IAsyncEnumerable<WorkItem> DequeueAllAsync(CancellationToken ct);
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 2: An in-memory work queue on System.Threading.Channels.
//   - BOUNDED to `capacity`; when it is full, EnqueueAsync WAITS (backpressure) instead of
//     dropping work or growing without limit
//   - DequeueAllAsync yields items in FIFO order until cancelled
//   Hints: Channel.CreateBounded<T>(new BoundedChannelOptions(capacity) { FullMode = Wait }),
//          Writer.WriteAsync, Reader.ReadAllAsync.
// ---------------------------------------------------------------------------------------------
public sealed class BackgroundQueue : IBackgroundQueue
{
    // TODO: field

    public BackgroundQueue(int capacity)
    {
        // TODO
    }

    public ValueTask EnqueueAsync(WorkItem work, CancellationToken ct = default)
    {
        throw new NotImplementedException("TODO");
    }

    public IAsyncEnumerable<WorkItem> DequeueAllAsync(CancellationToken ct)
    {
        throw new NotImplementedException("TODO");
    }
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 3: The worker that drains the queue.
//   For each item, in order:
//   - create a NEW DI scope, pass scope.ServiceProvider to the work item, dispose the scope afterwards
//     (this worker is a singleton; scoped services like a DbContext must come from a per-item scope)
//   - if the item throws, log the error and carry on with the next one
//   - stop quietly when the stopping token fires
// ---------------------------------------------------------------------------------------------
public sealed class QueueWorker(IBackgroundQueue queue, IServiceScopeFactory scopes, ILogger<QueueWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.CompletedTask;
        throw new NotImplementedException("TODO");
    }
}
