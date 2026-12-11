using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace M14.BackgroundServices.Examples;

public class HostingTour
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private static HostApplicationBuilder NewHost()
    {
        var builder = Host.CreateApplicationBuilder();   // the same host WebApplication is built on, minus HTTP
        builder.Logging.ClearProviders();
        return builder;
    }

    private sealed class Lifecycle(string name, List<string> log) : IHostedService
    {
        public Task StartAsync(CancellationToken ct) { log.Add($"start {name}"); return Task.CompletedTask; }
        public Task StopAsync(CancellationToken ct) { log.Add($"stop {name}"); return Task.CompletedTask; }
    }

    [Fact]
    public async Task Hosted_services_start_in_order_and_stop_in_reverse()
    {
        var log = new List<string>();
        var builder = NewHost();
        builder.Services.AddSingleton<IHostedService>(new Lifecycle("A", log));
        builder.Services.AddSingleton<IHostedService>(new Lifecycle("B", log));
        using var host = builder.Build();

        await host.StartAsync();
        await host.StopAsync();

        Assert.Equal(["start A", "start B", "stop B", "stop A"], log);
    }

    private sealed class Looper(TaskCompletionSource started, TaskCompletionSource stopped) : BackgroundService
    {
        // BackgroundService = IHostedService whose StartAsync kicks off this long-running method.
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            started.SetResult();
            try
            {
                await Task.Delay(Timeout.Infinite, stoppingToken);   // "do work until told to stop"
            }
            catch (OperationCanceledException)
            {
                stopped.SetResult();                                  // graceful shutdown path
            }
        }
    }

    [Fact]
    public async Task The_stopping_token_is_how_shutdown_reaches_you()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var builder = NewHost();
        builder.Services.AddHostedService(_ => new Looper(started, stopped));
        using var host = builder.Build();

        await host.StartAsync();
        await started.Task.WaitAsync(Patience);

        await host.StopAsync();   // SIGTERM / Ctrl+C does this in production

        await stopped.Task.WaitAsync(Patience);
    }

    [Fact]
    public async Task PeriodicTimer_ticks_on_an_injected_clock()
    {
        var clock = new FakeTimeProvider();
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), clock);   // setInterval, but awaitable and non-overlapping

        var tick = timer.WaitForNextTickAsync().AsTask();
        Assert.False(tick.IsCompleted);

        clock.Advance(TimeSpan.FromMinutes(1));

        Assert.True(await tick.WaitAsync(Patience));
    }

    private sealed class Crasher : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Yield();
            throw new InvalidOperationException("unhandled in a background service");
        }
    }

    [Fact]
    public async Task An_unhandled_exception_in_a_background_service_stops_the_whole_host()
    {
        // Default since .NET 6: BackgroundServiceExceptionBehavior.StopHost. Better a crash (and a
        // restart by the orchestrator) than a process that looks alive while its worker is dead.
        var builder = NewHost();
        builder.Services.AddHostedService<Crasher>();
        using var host = builder.Build();
        var stopping = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.Register(() => stopping.TrySetResult());

        await host.StartAsync();

        await stopping.Task.WaitAsync(Patience);
    }
}
