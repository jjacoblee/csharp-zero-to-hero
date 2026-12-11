using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace M14.BackgroundServices.Tests;

public class HeartbeatServiceTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);

    private sealed class RecordingSink : IHeartbeatSink
    {
        private readonly Channel<DateTimeOffset> _beats = Channel.CreateUnbounded<DateTimeOffset>();
        public int FailNext;
        public TaskCompletionSource Failed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task BeatAsync(DateTimeOffset at, CancellationToken ct)
        {
            if (FailNext > 0)
            {
                FailNext--;
                Failed.TrySetResult();
                throw new IOException("sink is down");
            }

            _beats.Writer.TryWrite(at);
            return Task.CompletedTask;
        }

        public async Task<DateTimeOffset> NextAsync() => await _beats.Reader.ReadAsync().AsTask().WaitAsync(Patience);
        public bool HasPending => _beats.Reader.Count > 0;
    }

    /// <summary>
    /// A fake clock that also tells the test when the service has created its timer. Since .NET 10,
    /// ExecuteAsync runs entirely on a background thread, so StartAsync returning does NOT mean the
    /// loop is ready. Waiting for a signal beats sprinkling Task.Delay over the test.
    /// </summary>
    private sealed class SignalingClock() : FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))
    {
        public TaskCompletionSource TimerCreated { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = base.CreateTimer(callback, state, dueTime, period);
            TimerCreated.TrySetResult();
            return timer;
        }
    }

    private readonly SignalingClock _clock = new();
    private readonly RecordingSink _sink = new();

    private async Task<HeartbeatService> StartAsync()
    {
        var service = new HeartbeatService(_sink, _clock, Interval, NullLogger<HeartbeatService>.Instance);
        await service.StartAsync(CancellationToken.None);
        await _clock.TimerCreated.Task.WaitAsync(Patience);   // "did you build the PeriodicTimer on the injected clock?"
        return service;
    }

    [Fact]
    public async Task Ex1_Beats_once_per_interval_with_the_clock_time()
    {
        using var service = await StartAsync();
        Assert.False(_sink.HasPending);   // nothing before the first interval has passed

        _clock.Advance(Interval);
        Assert.Equal(_clock.GetUtcNow(), await _sink.NextAsync());

        _clock.Advance(Interval);
        Assert.Equal(_clock.GetUtcNow(), await _sink.NextAsync());

        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Ex1_A_failing_sink_does_not_stop_the_loop()
    {
        _sink.FailNext = 1;
        using var service = await StartAsync();

        _clock.Advance(Interval);                     // this beat throws inside the sink
        await _sink.Failed.Task.WaitAsync(Patience);
        _clock.Advance(Interval);                     // this one must still arrive

        Assert.Equal(_clock.GetUtcNow(), await _sink.NextAsync());
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Ex1_Stops_cleanly()
    {
        using var service = await StartAsync();

        await service.StopAsync(CancellationToken.None).WaitAsync(Patience);

        Assert.True(service.ExecuteTask!.IsCompletedSuccessfully, "ExecuteAsync should end without throwing.");
    }
}

public class BackgroundQueueTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);
    private static readonly WorkItem Noop = (_, _) => Task.CompletedTask;

    [Fact]
    public async Task Ex2_Items_come_out_in_FIFO_order()
    {
        var queue = new BackgroundQueue(10);
        var seen = new List<int>();
        for (var i = 1; i <= 3; i++)
        {
            var n = i;
            await queue.EnqueueAsync((_, _) => { seen.Add(n); return Task.CompletedTask; });
        }

        await foreach (var work in queue.DequeueAllAsync(CancellationToken.None))
        {
            await work(null!, CancellationToken.None);
            if (seen.Count == 3) break;
        }

        Assert.Equal([1, 2, 3], seen);
    }

    [Fact]
    public async Task Ex2_A_full_queue_applies_backpressure()
    {
        var queue = new BackgroundQueue(1);
        await queue.EnqueueAsync(Noop);

        var second = queue.EnqueueAsync(Noop).AsTask();
        await Task.Delay(50);
        Assert.False(second.IsCompleted, "The second enqueue should wait while the queue is full.");

        await using var reader = queue.DequeueAllAsync(CancellationToken.None).GetAsyncEnumerator();
        Assert.True(await reader.MoveNextAsync().AsTask().WaitAsync(Patience));   // take one out...

        await second.WaitAsync(Patience);                                          // ...and the writer gets in
    }

    [Fact]
    public async Task Ex2_Dequeue_ends_when_cancelled()
    {
        var queue = new BackgroundQueue(1);
        using var cts = new CancellationTokenSource();
        await using var reader = queue.DequeueAllAsync(cts.Token).GetAsyncEnumerator();

        var pending = reader.MoveNextAsync().AsTask();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending.WaitAsync(Patience));
    }
}

public class QueueWorkerTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private sealed class ScopedThing : IDisposable
    {
        public static int Disposed;
        public Guid Id { get; } = Guid.NewGuid();
        public void Dispose() => Interlocked.Increment(ref Disposed);
    }

    private static async Task<IHost> StartHostAsync()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<IBackgroundQueue>(new BackgroundQueue(10));
        builder.Services.AddScoped<ScopedThing>();
        builder.Services.AddHostedService<QueueWorker>();
        var host = builder.Build();
        await host.StartAsync();
        return host;
    }

    [Fact]
    public async Task Ex3_Each_item_runs_in_its_own_scope_in_order()
    {
        using var host = await StartHostAsync();
        var queue = host.Services.GetRequiredService<IBackgroundQueue>();
        var results = Channel.CreateUnbounded<(int N, Guid Scoped, bool SameWithinScope)>();
        var disposedBefore = ScopedThing.Disposed;

        for (var i = 1; i <= 3; i++)
        {
            var n = i;
            await queue.EnqueueAsync((services, _) =>
            {
                var a = services.GetRequiredService<ScopedThing>();
                var b = services.GetRequiredService<ScopedThing>();
                results.Writer.TryWrite((n, a.Id, ReferenceEquals(a, b)));
                return Task.CompletedTask;
            });
        }

        var seen = new List<(int N, Guid Scoped, bool SameWithinScope)>();
        while (seen.Count < 3) seen.Add(await results.Reader.ReadAsync().AsTask().WaitAsync(Patience));
        await host.StopAsync();

        Assert.Equal([1, 2, 3], seen.Select(s => s.N));
        Assert.All(seen, s => Assert.True(s.SameWithinScope));
        Assert.Equal(3, seen.Select(s => s.Scoped).Distinct().Count());
        Assert.Equal(disposedBefore + 3, ScopedThing.Disposed);
    }

    [Fact]
    public async Task Ex3_A_failing_item_does_not_kill_the_worker()
    {
        using var host = await StartHostAsync();
        var queue = host.Services.GetRequiredService<IBackgroundQueue>();
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        await queue.EnqueueAsync((_, _) => throw new InvalidOperationException("bad item"));
        await queue.EnqueueAsync((_, _) => { done.SetResult(); return Task.CompletedTask; });

        await done.Task.WaitAsync(Patience);
        await host.StopAsync();
    }

    [Fact]
    public async Task Ex3_Stops_promptly_even_while_idle()
    {
        using var host = await StartHostAsync();

        await host.StopAsync().WaitAsync(Patience);
    }
}
