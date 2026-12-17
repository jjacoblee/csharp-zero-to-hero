using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime;
using System.Threading;
using System.Threading.Tasks;
using M30.ControlThreads.Solutions;
using M30.ControlThreads.Support;
using Xunit;

// Run with:  make examples M=30     (Windows: .\course examples 30)
// The examples use the finished classes from the Solutions folder, so they always run.
// Several of them print measurements of YOUR machine; read the output, the numbers differ per PC.

namespace M30.ControlThreads.Examples
{
    public class ControlThreadsTour
    {
        private readonly ITestOutputHelper _output;

        public ControlThreadsTour(ITestOutputHelper output)
        {
            _output = output;
        }

        [Fact]
        public async Task A_counter_shared_by_four_threads_loses_parts()
        {
            // The part counter of the README: four threads add parts to one shared number.
            // count++ is read, add, write. Interlocked.Increment is one indivisible step.
            var plain = 0;
            var atomic = 0;

            await Task.WhenAll(Enumerable.Range(0, 4).Select(t => Task.Run(() =>
            {
                for (var i = 0; i < 250000; i++)
                {
                    plain++;
                    Interlocked.Increment(ref atomic);
                }
            })));

            _output.WriteLine("expected 1,000,000. plain ++: " + plain.ToString("N0") + "   Interlocked: " + atomic.ToString("N0"));
            Assert.Equal(1000000, atomic);
            // 'plain' is usually lower, and different every run. That is a race condition.
        }

        [Fact]
        public async Task One_owner_means_the_device_never_sees_two_callers()
        {
            var device = new FakeDevice();
            var owner = new DeviceOwner(device);
            var stop = new CancellationTokenSource();
            var run = owner.RunAsync(stop.Token);

            // The poller, the HMI and a recipe download, all at once, from different threads.
            var poller = Task.Run(async () => { for (var i = 0; i < 100; i++) await owner.ReadAsync(i % 10); });
            var hmi = Task.Run(async () => { for (var i = 0; i < 100; i++) await owner.WriteAsync(50, (ushort)i); });
            var recipe = Task.Run(async () => { for (var i = 0; i < 100; i++) await owner.WriteAsync(60 + (i % 10), 7); });
            await Task.WhenAll(poller, hmi, recipe);

            _output.WriteLine(device.Calls + " calls, at most " + device.MaxConcurrentCalls + " at the same time");
            Assert.Equal(1, device.MaxConcurrentCalls);

            stop.Cancel();
            await run;
        }

        [Fact]
        public void Readers_hold_a_snapshot_and_the_writer_swaps_in_the_next_one()
        {
            var table = new TagTable();
            table.Publish(1, new Dictionary<string, double> { { "Pressure", 4.1 }, { "Temp", 71.0 } });

            var screen = table.Current;                       // a screen takes the snapshot of scan 1
            table.Publish(2, new Dictionary<string, double> { { "Pressure", 4.3 }, { "Temp", 72.5 } });

            _output.WriteLine("the screen still paints scan " + screen.Scan + ": " + screen["Pressure"] + " bar, " + screen["Temp"] + " C");
            _output.WriteLine("the next repaint gets scan " + table.Current.Scan + ": " + table.Current["Pressure"] + " bar, " + table.Current["Temp"] + " C");
            Assert.Equal(4.1, screen["Pressure"]);
            Assert.Equal(72.5, table.Current["Temp"]);
        }

        [Fact]
        public void How_precise_is_a_short_sleep_on_this_machine()
        {
            // Windows is not a real-time operating system. Ask for 1 ms, 50 times, and measure.
            // On many Windows PCs the answer is about 15.6 ms (the default timer tick), on others
            // about 1 to 2 ms. Linux is usually close to 1 ms. None of them promise anything.
            var samples = new List<double>();
            for (var i = 0; i < 50; i++)
            {
                var watch = Stopwatch.StartNew();
                Thread.Sleep(1);
                samples.Add(watch.Elapsed.TotalMilliseconds);
            }

            _output.WriteLine("Thread.Sleep(1) took: min " + samples.Min().ToString("0.00") + " ms, average " + samples.Average().ToString("0.00") +
                              " ms, max " + samples.Max().ToString("0.00") + " ms");
            _output.WriteLine("Stopwatch resolution: " + (1e9 / Stopwatch.Frequency).ToString("0.#") + " ns per tick, high resolution: " + Stopwatch.IsHighResolution);
            Assert.True(samples.Min() >= 0.9);
        }

        [Fact]
        public async Task A_scan_loop_on_the_real_clock_stays_on_its_grid()
        {
            // Twenty scans of 20 ms on the real clock. Each scan "works" for 5 ms.
            // Because each wait is computed from the grid, the total is about 20 x 20 ms, not 20 x 25 ms.
            var loop = new ScanLoop(TimeSpan.FromMilliseconds(20), new StopwatchClock(), OverrunPolicy.Skip);
            var stop = new CancellationTokenSource();
            var watch = Stopwatch.StartNew();

            await loop.RunAsync(n =>
            {
                Thread.Sleep(5);
                if (n >= 19) stop.Cancel();
            }, stop.Token);

            _output.WriteLine("20 scans of 20 ms took " + watch.ElapsedMilliseconds + " ms; overruns " + loop.Overruns + ", skipped " + loop.Skipped);
            _output.WriteLine("(a loop that waits 20 ms AFTER each 5 ms scan would take about 500 ms)");
        }

        [Fact]
        public async Task A_dedicated_thread_for_a_loop_that_must_not_wait_for_the_pool()
        {
            // Thread-pool threads are shared with everything else in the process. When a library
            // blocks pool threads (sync over async, .Result), the pool grows slowly, about one
            // thread a second, and a timing loop on the pool waits in line with everybody else.
            // A loop that runs for the life of the service gets its own thread.
            int workers, io;
            ThreadPool.GetMinThreads(out workers, out io);
            _output.WriteLine("thread pool starts with " + workers + " worker threads before it grows slowly");

            var done = new TaskCompletionSource<string>();
            var thread = new Thread(() =>
            {
                Thread.CurrentThread.Priority = ThreadPriority.AboveNormal;   // a little ahead of the crowd; never Highest without measuring
                done.SetResult("ran on its own thread, background: " + Thread.CurrentThread.IsBackground + ", pool thread: " + Thread.CurrentThread.IsThreadPoolThread);
            });
            thread.IsBackground = true;    // a background thread does not keep the process alive at exit
            thread.Name = "Press 4 scan loop";
            thread.Start();

            _output.WriteLine(await done.Task);
            // With tasks: Task.Factory.StartNew(loop, TaskCreationOptions.LongRunning) asks for the same thing.
        }

        [Fact]
        public void The_garbage_collector_has_a_low_latency_setting()
        {
            // A garbage collection can pause every thread of the process for a moment. For a service
            // with a timing loop, SustainedLowLatency asks the GC to avoid the long, blocking kind
            // while the setting is on. It costs memory. Measure before and after; it is not magic.
            var before = GCSettings.LatencyMode;
            try
            {
                GCSettings.LatencyMode = GCLatencyMode.SustainedLowLatency;
                _output.WriteLine("latency mode: " + before + " -> " + GCSettings.LatencyMode + "; server GC: " + GCSettings.IsServerGC);
            }
            finally
            {
                GCSettings.LatencyMode = before;
            }
        }

        [Fact]
        public void Locks_taken_in_one_order_cannot_form_a_circle()
        {
            var a = new Bin(1, 10);
            var b = new Bin(2, 10);

            var results = new[]
            {
                BinTransfer.TryMove(a, b, 3, TimeSpan.FromSeconds(1)),
                BinTransfer.TryMove(b, a, 5, TimeSpan.FromSeconds(1)),
                BinTransfer.TryMove(a, b, 99, TimeSpan.FromSeconds(1)),
            };

            _output.WriteLine(string.Join(", ", results) + "  ->  bin 1: " + a.Quantity + ", bin 2: " + b.Quantity);
            Assert.Equal(20, a.Quantity + b.Quantity);
        }
    }
}
