using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using M30.ControlThreads.Support;
using Xunit;
#if USE_SOLUTIONS
using M30.ControlThreads.Solutions;
#else
using M30.ControlThreads.Exercises;
#endif

namespace M30.ControlThreads.Tests
{
    internal static class Wait
    {
        // Every await in these tests has a limit. A wrong answer is a red test, never a test run that hangs.
        public static async Task Soon(Task task, int seconds = 5)
        {
            var first = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds)));
            Assert.True(first == task, "The call did not finish within " + seconds + " seconds.");
            await task;
        }

        public static async Task<T> Soon<T>(Task<T> task, int seconds = 5)
        {
            var first = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds)));
            Assert.True(first == task, "The call did not finish within " + seconds + " seconds.");
            return await task;
        }

        public static async Task Until(Func<bool> condition, int seconds = 5)
        {
            var limit = DateTime.UtcNow.AddSeconds(seconds);
            while (!condition())
            {
                Assert.True(DateTime.UtcNow < limit, "The condition did not become true within " + seconds + " seconds.");
                await Task.Delay(5);
            }
        }
    }

    public class Ex1_DeviceOwnerTests
    {
        [Fact]
        public async Task Ex1_A_read_returns_the_register_value()
        {
            var device = new FakeDevice();
            await device.WriteAsync(7, 1234, CancellationToken.None);
            var owner = new DeviceOwner(device);
            var stop = new CancellationTokenSource();
            var run = owner.RunAsync(stop.Token);

            Assert.Equal((ushort)1234, await Wait.Soon(owner.ReadAsync(7)));

            stop.Cancel();
            await Wait.Soon(run);
        }

        [Fact]
        public async Task Ex1_Requests_made_before_the_owner_runs_wait_for_it()
        {
            var device = new FakeDevice();
            var owner = new DeviceOwner(device);
            var write = owner.WriteAsync(3, 42);

            Assert.False(write.IsCompleted);
            Assert.Equal(0, device.Calls);

            var stop = new CancellationTokenSource();
            var run = owner.RunAsync(stop.Token);
            await Wait.Soon(write);
            Assert.Equal((ushort)42, device.Peek(3));

            stop.Cancel();
            await Wait.Soon(run);
        }

        [Fact]
        public async Task Ex1_Five_hundred_callers_on_many_threads_never_overlap_on_the_device()
        {
            var device = new FakeDevice();
            var owner = new DeviceOwner(device);
            var stop = new CancellationTokenSource();
            var run = owner.RunAsync(stop.Token);

            var calls = Enumerable.Range(0, 500).Select(i => Task.Run(async () =>
            {
                var register = i % 50;
                await owner.WriteAsync(register, (ushort)i);
                await owner.ReadAsync(register);
            })).ToArray();

            await Wait.Soon(Task.WhenAll(calls), 10);

            Assert.Equal(1000, device.Calls);
            Assert.Equal(1, device.MaxConcurrentCalls);

            stop.Cancel();
            await Wait.Soon(run);
        }

        [Fact]
        public async Task Ex1_Requests_are_served_in_the_order_they_arrived()
        {
            var device = new FakeDevice();
            var owner = new DeviceOwner(device);
            var writes = Enumerable.Range(1, 20).Select(i => owner.WriteAsync(5, (ushort)i)).ToArray();
            var read = owner.ReadAsync(5);

            var stop = new CancellationTokenSource();
            var run = owner.RunAsync(stop.Token);

            Assert.Equal((ushort)20, await Wait.Soon(read));

            stop.Cancel();
            await Wait.Soon(run);
        }

        [Fact]
        public async Task Ex1_A_failing_request_fails_only_its_own_caller_and_the_owner_carries_on()
        {
            var device = new FakeDevice { FailingRegister = 13 };
            await device.WriteAsync(14, 99, CancellationToken.None);
            var owner = new DeviceOwner(device);
            var stop = new CancellationTokenSource();
            var run = owner.RunAsync(stop.Token);

            var bad = owner.ReadAsync(13);
            var good = owner.ReadAsync(14);

            await Assert.ThrowsAsync<DeviceException>(() => Wait.Soon(bad));
            Assert.Equal((ushort)99, await Wait.Soon(good));
            Assert.False(run.IsCompleted, "One failed request stopped the owner for everybody.");

            stop.Cancel();
            await Wait.Soon(run);
        }

        [Fact]
        public async Task Ex1_Stopping_cancels_the_requests_nobody_served_and_refuses_new_ones()
        {
            var device = new FakeDevice();
            var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            device.Gate = gate.Task;
            var owner = new DeviceOwner(device);
            var stop = new CancellationTokenSource();
            var run = owner.RunAsync(stop.Token);

            var busy = owner.ReadAsync(1);
            await Wait.Until(() => device.Calls == 1);
            var waiting = owner.ReadAsync(2);

            stop.Cancel();
            gate.SetResult(true);
            await Wait.Soon(run);

            await Wait.Soon(busy);
            var waited = await Assert.ThrowsAnyAsync<Exception>(() => Wait.Soon(waiting));
            Assert.IsAssignableFrom<OperationCanceledException>(waited);

            var late = owner.ReadAsync(3);
            await Assert.ThrowsAsync<ObjectDisposedException>(() => Wait.Soon(late));
        }

        [Fact]
        public async Task Ex1_Stop_with_nothing_to_do_returns_normally()
        {
            var owner = new DeviceOwner(new FakeDevice());
            var stop = new CancellationTokenSource();
            var run = owner.RunAsync(stop.Token);
            stop.Cancel();
            await Wait.Soon(run);
            Assert.True(run.Status == TaskStatus.RanToCompletion, "A stop is not an error: the task should end normally.");
        }
    }

    public class Ex2_TagTableTests
    {
        private static Dictionary<string, double> Scan(double value, int tags = 4)
        {
            return Enumerable.Range(0, tags).ToDictionary(i => "T" + i, i => value);
        }

        [Fact]
        public void Ex2_A_new_table_is_empty()
        {
            var table = new TagTable();
            Assert.NotNull(table.Current);
            Assert.Equal(0, table.Current.Count);
        }

        [Fact]
        public void Ex2_Publish_makes_the_scan_current()
        {
            var table = new TagTable();
            table.Publish(1, Scan(5.5));

            Assert.Equal(1, table.Current.Scan);
            Assert.Equal(5.5, table.Current["T3"]);
        }

        [Fact]
        public void Ex2_A_snapshot_a_reader_holds_does_not_change_under_it()
        {
            var table = new TagTable();
            table.Publish(1, Scan(1));
            var held = table.Current;

            table.Publish(2, Scan(2));

            Assert.Equal(1, held.Scan);
            Assert.Equal(1.0, held["T0"]);
            Assert.Equal(2, table.Current.Scan);
        }

        [Fact]
        public void Ex2_Changing_the_dictionary_after_publishing_does_not_change_the_snapshot()
        {
            var table = new TagTable();
            var values = Scan(1);
            table.Publish(1, values);
            values["T0"] = 999;

            Assert.Equal(1.0, table.Current["T0"]);
        }

        [Fact]
        public async Task Ex2_Readers_never_see_half_a_scan()
        {
            var table = new TagTable();
            table.Publish(0, Scan(0, 20));
            var stop = new CancellationTokenSource();
            var torn = 0;

            var writer = Task.Run(() =>
            {
                for (var scan = 1; scan <= 3000; scan++) table.Publish(scan, Scan(scan, 20));
                stop.Cancel();
            });
            var readers = Enumerable.Range(0, 4).Select(r => Task.Run(() =>
            {
                while (!stop.IsCancellationRequested)
                {
                    var snapshot = table.Current;
                    foreach (var tag in snapshot.Tags)
                    {
                        if (snapshot[tag] != snapshot.Scan) Interlocked.Increment(ref torn);
                    }
                }
            })).ToArray();

            await Wait.Soon(Task.WhenAll(readers.Concat(new[] { writer })), 10);
            Assert.Equal(0, torn);
            Assert.Equal(3000, table.Current.Scan);
        }

        [Fact]
        public void Ex2_Set_changes_one_tag_and_keeps_the_others()
        {
            var table = new TagTable();
            table.Publish(4, Scan(1));
            var before = table.Current;

            table.Set("T1", 7);

            Assert.Equal(7.0, table.Current["T1"]);
            Assert.Equal(1.0, table.Current["T2"]);
            Assert.Equal(1.0, before["T1"]);
        }

        [Fact]
        public async Task Ex2_Set_from_many_threads_at_once_loses_nothing()
        {
            var table = new TagTable();
            var start = new ManualResetEventSlim();
            var writers = Enumerable.Range(0, 8).Select(w => Task.Run(() =>
            {
                start.Wait();
                for (var i = 0; i < 300; i++) table.Set("W" + w + "-" + i, i);
            })).ToArray();

            start.Set();
            await Wait.Soon(Task.WhenAll(writers), 10);

            Assert.Equal(2400, table.Current.Count);
        }
    }

    public class Ex3_ScanLoopTests
    {
        private static readonly TimeSpan Period = TimeSpan.FromMilliseconds(10);

        [Fact]
        public async Task Ex3_Scans_run_on_the_grid_and_the_scan_time_is_not_added_on_top()
        {
            var clock = new FakeClock();
            var loop = new ScanLoop(Period, clock, OverrunPolicy.Skip);
            var stop = new CancellationTokenSource();
            var started = new List<double>();

            await Wait.Soon(loop.RunAsync(n =>
            {
                started.Add(clock.Elapsed.TotalMilliseconds);
                clock.AdvanceMs(3);                     // every scan takes 3 ms
                if (n == 4) stop.Cancel();
            }, stop.Token));

            Assert.Equal(new[] { 0.0, 10, 20, 30, 40 }, started);
            Assert.All(clock.Delays.Take(4), d => Assert.Equal(7, d.TotalMilliseconds));
            Assert.Equal(5, loop.Scans);
            Assert.Equal(0, loop.Overruns);
        }

        [Fact]
        public async Task Ex3_The_scan_number_counts_up_from_zero()
        {
            var clock = new FakeClock();
            var loop = new ScanLoop(Period, clock, OverrunPolicy.Skip);
            var stop = new CancellationTokenSource();
            var numbers = new List<long>();

            await Wait.Soon(loop.RunAsync(n =>
            {
                numbers.Add(n);
                if (numbers.Count == 3) stop.Cancel();
            }, stop.Token));

            Assert.Equal(new long[] { 0, 1, 2 }, numbers);
        }

        [Fact]
        public async Task Ex3_A_long_scan_with_Skip_drops_the_missed_scans_and_stays_on_the_grid()
        {
            var clock = new FakeClock();
            var loop = new ScanLoop(Period, clock, OverrunPolicy.Skip);
            var stop = new CancellationTokenSource();
            var started = new List<double>();
            var numbers = new List<long>();

            await Wait.Soon(loop.RunAsync(n =>
            {
                started.Add(clock.Elapsed.TotalMilliseconds);
                numbers.Add(n);
                clock.AdvanceMs(n == 1 ? 25 : 2);      // scan 1 takes 25 ms: due times 20 and 30 are missed
                if (started.Count == 4) stop.Cancel();
            }, stop.Token));

            Assert.Equal(new[] { 0.0, 10, 40, 50 }, started);
            Assert.Equal(new long[] { 0, 1, 4, 5 }, numbers);
            Assert.Equal(1, loop.Overruns);
            Assert.Equal(2, loop.Skipped);
        }

        [Fact]
        public async Task Ex3_A_scan_that_ends_exactly_on_the_next_due_time_is_not_an_overrun()
        {
            var clock = new FakeClock();
            var loop = new ScanLoop(Period, clock, OverrunPolicy.Skip);
            var stop = new CancellationTokenSource();
            var started = new List<double>();

            await Wait.Soon(loop.RunAsync(n =>
            {
                started.Add(clock.Elapsed.TotalMilliseconds);
                clock.AdvanceMs(10);
                if (started.Count == 3) stop.Cancel();
            }, stop.Token));

            Assert.Equal(new[] { 0.0, 10, 20 }, started);
            Assert.Equal(0, loop.Overruns);
        }

        [Fact]
        public async Task Ex3_With_CatchUp_the_missed_scans_run_at_once_until_back_on_the_grid()
        {
            var clock = new FakeClock();
            var loop = new ScanLoop(Period, clock, OverrunPolicy.CatchUp);
            var stop = new CancellationTokenSource();
            var started = new List<double>();

            await Wait.Soon(loop.RunAsync(n =>
            {
                started.Add(clock.Elapsed.TotalMilliseconds);
                clock.AdvanceMs(n == 1 ? 25 : 1);
                if (started.Count == 6) stop.Cancel();
            }, stop.Token));

            // scan 1 ends at 35: scans 2 (due 20) and 3 (due 30) run late, back to back; scan 4 is on time at 40.
            Assert.Equal(new[] { 0.0, 10, 35, 36, 40, 50 }, started);
            Assert.Equal(0, loop.Skipped);
            Assert.True(loop.Overruns >= 1);
        }

        [Fact]
        public async Task Ex3_It_never_asks_for_a_negative_or_zero_wait()
        {
            var clock = new FakeClock();
            var loop = new ScanLoop(Period, clock, OverrunPolicy.CatchUp);
            var stop = new CancellationTokenSource();
            var count = 0;

            await Wait.Soon(loop.RunAsync(n =>
            {
                clock.AdvanceMs(n % 3 == 0 ? 14 : 4);
                if (++count == 30) stop.Cancel();
            }, stop.Token));

            Assert.All(clock.Delays, d => Assert.True(d > TimeSpan.Zero, "asked to wait " + d.TotalMilliseconds + " ms"));
        }

        [Fact]
        public async Task Ex3_A_stop_ends_the_loop_at_its_next_wait_without_an_exception()
        {
            var clock = new FakeClock();
            var loop = new ScanLoop(Period, clock, OverrunPolicy.Skip);
            var stop = new CancellationTokenSource();

            var run = loop.RunAsync(n =>
            {
                if (n == 2) stop.Cancel();               // Windows asks the service to stop during scan 2
            }, stop.Token);

            await Wait.Soon(run);
            Assert.Equal(TaskStatus.RanToCompletion, run.Status);
            Assert.Equal(3, loop.Scans);
        }
    }

    public class Ex4_PerLineSequencerTests
    {
        [Fact]
        public async Task Ex4_Work_for_one_line_runs_in_order_one_at_a_time()
        {
            var sequencer = new PerLineSequencer();
            var done = new ConcurrentQueue<int>();
            var inside = 0;
            var maxInside = 0;
            var random = new Random(30);
            var delays = Enumerable.Range(0, 30).Select(i => random.Next(0, 4)).ToArray();

            var tasks = Enumerable.Range(0, 30).Select(i => sequencer.EnqueueAsync("Line 1", async () =>
            {
                var now = Interlocked.Increment(ref inside);
                if (now > maxInside) maxInside = now;
                await Task.Delay(delays[i]);
                done.Enqueue(i);
                Interlocked.Decrement(ref inside);
            })).ToArray();

            await Wait.Soon(Task.WhenAll(tasks), 10);
            Assert.Equal(Enumerable.Range(0, 30), done);
            Assert.Equal(1, maxInside);
        }

        [Fact]
        public async Task Ex4_Different_lines_run_at_the_same_time()
        {
            var sequencer = new PerLineSequencer();
            var bothInside = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var inside = 0;

            Func<Task> work = async () =>
            {
                if (Interlocked.Increment(ref inside) == 2) bothInside.TrySetResult(true);
                await Task.WhenAny(bothInside.Task, Task.Delay(3000));
            };

            var a = sequencer.EnqueueAsync("Line 1", work);
            var b = sequencer.EnqueueAsync("Line 2", work);

            await Wait.Soon(Task.WhenAll(a, b));
            Assert.True(bothInside.Task.IsCompleted, "Line 2 waited for line 1. Different lines should not wait for each other.");
        }

        [Fact]
        public async Task Ex4_A_failed_item_is_reported_to_its_caller_and_does_not_block_the_next()
        {
            var sequencer = new PerLineSequencer();
            var ran = false;

            var bad = sequencer.EnqueueAsync("Press 4", () => { throw new InvalidOperationException("bad recipe"); });
            var next = sequencer.EnqueueAsync("Press 4", () => { ran = true; return Task.CompletedTask; });

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Wait.Soon(bad));
            Assert.Equal("bad recipe", error.Message);
            await Wait.Soon(next);
            Assert.True(ran);
        }

        [Fact]
        public async Task Ex4_An_item_does_not_start_before_the_one_before_it_has_finished()
        {
            var sequencer = new PerLineSequencer();
            var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var secondStarted = false;

            var first = sequencer.EnqueueAsync("Line 1", () => release.Task);
            var second = sequencer.EnqueueAsync("Line 1", () => { secondStarted = true; return Task.CompletedTask; });

            await Task.Delay(50);
            Assert.False(secondStarted);

            release.SetResult(true);
            await Wait.Soon(Task.WhenAll(first, second));
            Assert.True(secondStarted);
        }

        [Fact]
        public async Task Ex4_Lines_with_nothing_left_to_do_are_forgotten()
        {
            var sequencer = new PerLineSequencer();
            var tasks = Enumerable.Range(0, 50).Select(i => sequencer.EnqueueAsync("Line " + (i % 5), () => Task.Delay(1))).ToArray();
            Assert.True(sequencer.ActiveLines > 0);

            await Wait.Soon(Task.WhenAll(tasks));
            await Wait.Until(() => sequencer.ActiveLines == 0);
        }
    }

    public class Ex5_ScreenUpdaterTests
    {
        [Fact]
        public void Ex5_A_change_is_painted_on_the_UI_thread_not_on_the_caller()
        {
            var ui = new FakeUiContext();
            var paintedOnUi = new List<bool>();
            var screen = new ScreenUpdater(ui, values => paintedOnUi.Add(FakeUiContext.IsRunningHere));

            screen.Set("Temp", 71.5);
            Assert.Empty(paintedOnUi);

            ui.RunPending();
            Assert.Equal(new[] { true }, paintedOnUi);
        }

        [Fact]
        public void Ex5_Many_changes_before_the_UI_thread_is_free_become_one_repaint_with_the_latest_values()
        {
            var ui = new FakeUiContext();
            var paints = new List<IReadOnlyDictionary<string, double>>();
            var screen = new ScreenUpdater(ui, values => paints.Add(values));

            for (var i = 1; i <= 1000; i++)
            {
                screen.Set("Speed", i);
                screen.Set("Temp", 1000 + i);
            }

            Assert.Equal(1, ui.Posts);
            ui.RunPending();

            var paint = Assert.Single(paints);
            Assert.Equal(1000.0, paint["Speed"]);
            Assert.Equal(2000.0, paint["Temp"]);
        }

        [Fact]
        public async Task Ex5_Changes_from_many_threads_at_once_are_all_painted()
        {
            var ui = new FakeUiContext();
            var latest = new Dictionary<string, double>();
            var screen = new ScreenUpdater(ui, values =>
            {
                foreach (var pair in values) latest[pair.Key] = pair.Value;
            });

            var writers = Enumerable.Range(0, 8).Select(w => Task.Run(() =>
            {
                for (var i = 0; i <= 500; i++) screen.Set("Tag" + w, i);
            })).ToArray();

            while (!Task.WhenAll(writers).IsCompleted)
            {
                ui.RunPending();
                await Task.Yield();
            }

            await Wait.Soon(Task.WhenAll(writers));
            ui.RunPending();

            Assert.Equal(8, latest.Count);
            Assert.All(latest.Values, value => Assert.Equal(500.0, value));
            Assert.True(ui.Posts < 4008, "Every change posted its own repaint. Keep at most one waiting.");
        }

        [Fact]
        public void Ex5_After_a_repaint_the_next_change_posts_a_new_one()
        {
            var ui = new FakeUiContext();
            var paints = 0;
            var screen = new ScreenUpdater(ui, values => paints++);

            screen.Set("A", 1);
            ui.RunPending();
            screen.Set("A", 2);
            ui.RunPending();

            Assert.Equal(2, ui.Posts);
            Assert.Equal(2, paints);
        }

        [Fact]
        public void Ex5_A_change_that_arrives_during_a_repaint_is_not_lost()
        {
            var ui = new FakeUiContext();
            ScreenUpdater screen = null;
            var seen = new List<double>();
            screen = new ScreenUpdater(ui, values =>
            {
                seen.Add(values["A"]);
                if (values["A"] == 1) screen.Set("A", 2);    // a new value comes in while we paint
            });

            screen.Set("A", 1);
            ui.RunPending();

            Assert.Equal(new[] { 1.0, 2.0 }, seen);
        }

        [Fact]
        public void Ex5_Nothing_changed_means_nothing_is_posted()
        {
            var ui = new FakeUiContext();
            new ScreenUpdater(ui, values => { });
            Assert.Equal(0, ui.Posts);
        }
    }

    public class Ex6_BinTransferTests
    {
        private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

        [Fact]
        public void Ex6_Stock_moves_from_one_bin_to_the_other()
        {
            var a = new Bin(1, 10);
            var b = new Bin(2, 0);

            Assert.Equal(TransferResult.Moved, BinTransfer.TryMove(a, b, 4, Second));
            Assert.Equal(6, a.Quantity);
            Assert.Equal(4, b.Quantity);
        }

        [Fact]
        public void Ex6_Not_enough_stock_moves_nothing()
        {
            var a = new Bin(1, 3);
            var b = new Bin(2, 0);

            Assert.Equal(TransferResult.NotEnoughStock, BinTransfer.TryMove(a, b, 4, Second));
            Assert.Equal(3, a.Quantity);
            Assert.Equal(0, b.Quantity);
        }

        [Fact]
        public void Ex6_A_bin_to_itself_is_refused()
        {
            var a = new Bin(1, 3);
            Assert.Throws<ArgumentException>(() => BinTransfer.TryMove(a, a, 1, Second));
        }

        [Fact]
        public async Task Ex6_Two_people_moving_in_opposite_directions_do_not_deadlock()
        {
            var a = new Bin(1, 1000);
            var b = new Bin(2, 1000);
            var start = new ManualResetEventSlim();

            var there = Task.Run(() =>
            {
                start.Wait();
                for (var i = 0; i < 20000; i++) BinTransfer.TryMove(a, b, 1, TimeSpan.FromSeconds(10));
            });
            var back = Task.Run(() =>
            {
                start.Wait();
                for (var i = 0; i < 20000; i++) BinTransfer.TryMove(b, a, 1, TimeSpan.FromSeconds(10));
            });

            start.Set();
            await Wait.Soon(Task.WhenAll(there, back), 8);
            Assert.Equal(2000, a.Quantity + b.Quantity);
        }

        [Fact]
        public async Task Ex6_A_lock_held_elsewhere_times_out_changes_nothing_and_leaks_no_lock()
        {
            var a = new Bin(1, 10);
            var b = new Bin(2, 0);
            var held = new ManualResetEventSlim();
            var release = new ManualResetEventSlim();

            var holder = Task.Run(() =>
            {
                lock (b.Gate)
                {
                    held.Set();
                    release.Wait(5000);
                }
            });

            held.Wait(5000);
            var result = await Wait.Soon(Task.Run(() => BinTransfer.TryMove(a, b, 4, TimeSpan.FromMilliseconds(50))));
            Assert.Equal(TransferResult.TimedOut, result);
            Assert.Equal(10, a.Quantity);

            var aIsFree = await Wait.Soon(Task.Run(() =>
            {
                var taken = Monitor.TryEnter(a.Gate, 0);
                if (taken) Monitor.Exit(a.Gate);
                return taken;
            }));
            Assert.True(aIsFree, "The lock of bin 1 is still held after the transfer gave up.");

            release.Set();
            await Wait.Soon(holder);
        }

        [Fact]
        public async Task Ex6_Many_threads_moving_between_many_bins_keep_the_total()
        {
            var bins = Enumerable.Range(1, 5).Select(id => new Bin(id, 100)).ToArray();
            var workers = Enumerable.Range(0, 6).Select(w => Task.Run(() =>
            {
                var random = new Random(w);
                for (var i = 0; i < 3000; i++)
                {
                    var from = bins[random.Next(5)];
                    var to = bins[random.Next(5)];
                    if (from != to) BinTransfer.TryMove(from, to, random.Next(1, 5), TimeSpan.FromSeconds(10));
                }
            })).ToArray();

            await Wait.Soon(Task.WhenAll(workers), 8);
            Assert.Equal(500, bins.Sum(bin => bin.Quantity));
            Assert.All(bins, bin => Assert.True(bin.Quantity >= 0));
        }
    }

    public class Ex7_SupervisorTests
    {
        [Fact]
        public async Task Ex7_Started_loops_run_and_a_clean_stop_names_nobody()
        {
            var delay = new FakeDelay();
            var log = new ConcurrentQueue<string>();
            var supervisor = new Supervisor(delay.Wait, log.Enqueue);
            var running = 0;

            supervisor.Add("press-1", async stop =>
            {
                Interlocked.Increment(ref running);
                await Task.Delay(Timeout.Infinite, stop);
            });
            supervisor.Add("sender", async stop =>
            {
                Interlocked.Increment(ref running);
                await Task.Delay(Timeout.Infinite, stop);
            });

            supervisor.Start();
            await Wait.Until(() => Volatile.Read(ref running) == 2);

            var stuck = await Wait.Soon(supervisor.StopAsync(TimeSpan.FromSeconds(2)));
            Assert.Empty(stuck);
        }

        [Fact]
        public async Task Ex7_A_crashed_loop_is_restarted_after_a_growing_wait()
        {
            var delay = new FakeDelay();
            var log = new ConcurrentQueue<string>();
            var supervisor = new Supervisor(delay.Wait, log.Enqueue);
            var attempts = 0;

            supervisor.Add("press-1", async stop =>
            {
                if (Interlocked.Increment(ref attempts) <= 7) throw new InvalidOperationException("socket closed");
                await Task.Delay(Timeout.Infinite, stop);
            });

            supervisor.Start();
            await Wait.Until(() => Volatile.Read(ref attempts) == 8);

            Assert.Equal(7, supervisor.Restarts("press-1"));
            Assert.Equal(new[] { 1.0, 2, 4, 8, 16, 30, 30 }, delay.Requested.Select(t => t.TotalSeconds));
            Assert.Contains(log, line => line.Contains("press-1") && line.Contains("socket closed"));

            await Wait.Soon(supervisor.StopAsync(TimeSpan.FromSeconds(2)));
        }

        [Fact]
        public async Task Ex7_One_crashing_loop_does_not_disturb_the_others()
        {
            var delay = new FakeDelay();
            var supervisor = new Supervisor(delay.Wait, line => { });
            var healthyRuns = 0;
            var crashes = 0;

            supervisor.Add("bad", stop =>
            {
                if (Interlocked.Increment(ref crashes) < 50) throw new InvalidOperationException("boom");
                return Task.Delay(Timeout.Infinite, stop);
            });
            supervisor.Add("good", async stop =>
            {
                Interlocked.Increment(ref healthyRuns);
                await Task.Delay(Timeout.Infinite, stop);
            });

            supervisor.Start();
            await Wait.Until(() => Volatile.Read(ref crashes) >= 50);

            Assert.Equal(1, Volatile.Read(ref healthyRuns));
            Assert.Equal(0, supervisor.Restarts("good"));
            await Wait.Soon(supervisor.StopAsync(TimeSpan.FromSeconds(2)));
        }

        [Fact]
        public async Task Ex7_A_loop_that_ignores_the_stop_is_named_after_the_deadline()
        {
            var delay = new FakeDelay();
            var log = new ConcurrentQueue<string>();
            var supervisor = new Supervisor(delay.Wait, log.Enqueue);
            var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var started = 0;

            supervisor.Add("well-behaved", async stop =>
            {
                Interlocked.Increment(ref started);
                await Task.Delay(Timeout.Infinite, stop);
            });
            supervisor.Add("legacy-dll", async stop =>
            {
                Interlocked.Increment(ref started);
                await release.Task;                       // a call that does not take a token
            });

            supervisor.Start();
            await Wait.Until(() => Volatile.Read(ref started) == 2);

            var watch = System.Diagnostics.Stopwatch.StartNew();
            var stuck = await Wait.Soon(supervisor.StopAsync(TimeSpan.FromMilliseconds(200)));
            watch.Stop();

            Assert.Equal(new[] { "legacy-dll" }, stuck);
            Assert.True(watch.ElapsedMilliseconds < 2000, "StopAsync waited far longer than its deadline.");
            Assert.Contains(log, line => line.Contains("legacy-dll") && line.Contains("did not stop"));
            release.SetResult(true);
        }

        [Fact]
        public async Task Ex7_A_loop_that_finishes_by_itself_is_not_restarted()
        {
            var delay = new FakeDelay();
            var log = new ConcurrentQueue<string>();
            var supervisor = new Supervisor(delay.Wait, log.Enqueue);
            var runs = 0;

            supervisor.Add("one-shot", stop =>
            {
                Interlocked.Increment(ref runs);
                return Task.CompletedTask;
            });

            supervisor.Start();
            await Wait.Until(() => log.Any(line => line.Contains("one-shot") && line.Contains("ended")));
            await Task.Delay(50);

            Assert.Equal(1, Volatile.Read(ref runs));
            Assert.Equal(0, supervisor.Restarts("one-shot"));
            await Wait.Soon(supervisor.StopAsync(TimeSpan.FromSeconds(2)));
        }

        [Fact]
        public async Task Ex7_Stopping_is_not_a_crash()
        {
            var delay = new FakeDelay();
            var log = new ConcurrentQueue<string>();
            var supervisor = new Supervisor(delay.Wait, log.Enqueue);
            var started = 0;

            supervisor.Add("press-1", async stop =>
            {
                Interlocked.Increment(ref started);
                await Task.Delay(Timeout.Infinite, stop);
            });

            supervisor.Start();
            await Wait.Until(() => Volatile.Read(ref started) == 1);
            await Wait.Soon(supervisor.StopAsync(TimeSpan.FromSeconds(2)));

            Assert.Equal(0, supervisor.Restarts("press-1"));
            Assert.DoesNotContain(log, line => line.Contains("crashed"));
            Assert.Equal(1, Volatile.Read(ref started));
        }
    }
}
