using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace M30.ControlThreads.Support
{
    /// <summary>
    /// A connection to one device: one TCP socket to a PLC, one serial port. It can do ONE thing at a
    /// time. Two callers that use it at once get each other's answers (Modbus TCP) or garbage (serial).
    /// </summary>
    public interface IDeviceConnection
    {
        Task<ushort> ReadAsync(int register, CancellationToken cancel);

        Task WriteAsync(int register, ushort value, CancellationToken cancel);
    }

    /// <summary>
    /// A fake PLC with 100 holding registers. It counts how many callers are inside it at the same
    /// moment, which is how the tests see two requests on one connection.
    /// </summary>
    public sealed class FakeDevice : IDeviceConnection
    {
        private readonly ushort[] _registers = new ushort[100];
        private int _inside;
        private int _maxInside;
        private int _calls;

        /// <summary>The most callers that were inside the device at the same moment. Must be 1.</summary>
        public int MaxConcurrentCalls
        {
            get { return Volatile.Read(ref _maxInside); }
        }

        public int Calls
        {
            get { return Volatile.Read(ref _calls); }
        }

        /// <summary>A register number that makes the device fail, to test what happens to the caller and the owner.</summary>
        public int FailingRegister { get; set; } = -1;

        /// <summary>When set, every call waits here first. Lets a test hold the device "busy".</summary>
        public Task Gate { get; set; }

        public async Task<ushort> ReadAsync(int register, CancellationToken cancel)
        {
            await Enter(register).ConfigureAwait(false);
            try
            {
                return _registers[register];
            }
            finally
            {
                Interlocked.Decrement(ref _inside);
            }
        }

        public async Task WriteAsync(int register, ushort value, CancellationToken cancel)
        {
            await Enter(register).ConfigureAwait(false);
            try
            {
                _registers[register] = value;
            }
            finally
            {
                Interlocked.Decrement(ref _inside);
            }
        }

        public ushort Peek(int register)
        {
            return _registers[register];
        }

        private async Task Enter(int register)
        {
            Interlocked.Increment(ref _calls);
            var now = Interlocked.Increment(ref _inside);
            int seen;
            while (now > (seen = Volatile.Read(ref _maxInside)) && Interlocked.CompareExchange(ref _maxInside, now, seen) != seen)
            {
            }

            try
            {
                if (Gate != null) await Gate.ConfigureAwait(false);
                await Task.Yield();   // give a second caller every chance to come in at the same time
                if (register < 0 || register >= _registers.Length) throw new ArgumentOutOfRangeException("register", "No register " + register + ".");
                if (register == FailingRegister) throw new DeviceException("The device did not answer for register " + register + ".");
            }
            catch
            {
                Interlocked.Decrement(ref _inside);
                throw;
            }
        }
    }

    /// <summary>The device or the line to it failed. Its own type, so that tests can tell it from other failures.</summary>
    public sealed class DeviceException : Exception
    {
        public DeviceException(string message)
            : base(message)
        {
        }
    }

    /// <summary>
    /// An async queue: many writers, one reader who can <c>await</c> the next item. Modern .NET has
    /// this built in as <c>System.Threading.Channels.Channel&lt;T&gt;</c>, and on .NET Framework it is
    /// the NuGet package of the same name. It is twenty lines here so that you can see there is no magic:
    /// a thread-safe queue, plus a semaphore that counts the items in it.
    /// </summary>
    public sealed class Mailbox<T>
    {
        private readonly ConcurrentQueue<T> _items = new ConcurrentQueue<T>();
        private readonly SemaphoreSlim _count = new SemaphoreSlim(0);
        private int _closed;

        public bool IsClosed
        {
            get { return Volatile.Read(ref _closed) == 1; }
        }

        /// <summary>Adds an item. Returns false once the mailbox is closed.</summary>
        public bool Post(T item)
        {
            if (IsClosed) return false;
            _items.Enqueue(item);
            _count.Release();
            return true;
        }

        /// <summary>Waits for the next item. Throws OperationCanceledException when <paramref name="cancel"/> fires.</summary>
        public async Task<T> TakeAsync(CancellationToken cancel)
        {
            await _count.WaitAsync(cancel).ConfigureAwait(false);
            T item;
            _items.TryDequeue(out item);
            return item;
        }

        /// <summary>Stops new posts and hands back everything still waiting, so the owner can answer it.</summary>
        public IReadOnlyList<T> Close()
        {
            Interlocked.Exchange(ref _closed, 1);
            var left = new List<T>();
            T item;
            while (_count.Wait(0) && _items.TryDequeue(out item)) left.Add(item);
            return left;
        }
    }

    /// <summary>
    /// One scan's worth of tag values, frozen. Nobody can change it after it is built, so any number
    /// of threads can read it without a lock. A new scan builds a new snapshot.
    /// </summary>
    public sealed class TagSnapshot
    {
        public static readonly TagSnapshot Empty = new TagSnapshot(0, new Dictionary<string, double>());

        private readonly Dictionary<string, double> _values;

        /// <summary>Copies <paramref name="values"/>. Changing the dictionary afterwards does not change the snapshot.</summary>
        public TagSnapshot(long scan, IDictionary<string, double> values)
        {
            Scan = scan;
            _values = new Dictionary<string, double>(values, StringComparer.Ordinal);
        }

        public long Scan { get; }

        public int Count
        {
            get { return _values.Count; }
        }

        public IEnumerable<string> Tags
        {
            get { return _values.Keys; }
        }

        public double this[string tag]
        {
            get { return _values[tag]; }
        }

        public bool TryGet(string tag, out double value)
        {
            return _values.TryGetValue(tag, out value);
        }

        /// <summary>A copy with one tag changed (or added). This snapshot itself is not changed.</summary>
        public TagSnapshot With(string tag, double value)
        {
            var copy = new Dictionary<string, double>(_values, StringComparer.Ordinal);
            copy[tag] = value;
            return new TagSnapshot(Scan, copy);
        }
    }

    /// <summary>
    /// A clock that only goes forward: in production a Stopwatch, never DateTime.Now (module 31 shows
    /// why). The loop asks it what time it is and asks it to wait.
    /// </summary>
    public interface IMonotonicClock
    {
        /// <summary>Time since an arbitrary start. Only differences mean anything.</summary>
        TimeSpan Elapsed { get; }

        Task Delay(TimeSpan time, CancellationToken cancel);
    }

    public sealed class StopwatchClock : IMonotonicClock
    {
        private readonly System.Diagnostics.Stopwatch _watch = System.Diagnostics.Stopwatch.StartNew();

        public TimeSpan Elapsed
        {
            get { return _watch.Elapsed; }
        }

        public Task Delay(TimeSpan time, CancellationToken cancel)
        {
            return time > TimeSpan.Zero ? Task.Delay(time, cancel) : Task.CompletedTask;
        }
    }

    /// <summary>
    /// A clock for tests. Time stands still until somebody waits (Delay moves it forward by exactly the
    /// time asked for) or a test calls Advance to pretend that a scan took a while.
    /// </summary>
    public sealed class FakeClock : IMonotonicClock
    {
        private readonly List<TimeSpan> _delays = new List<TimeSpan>();

        public TimeSpan Elapsed { get; private set; }

        public IReadOnlyList<TimeSpan> Delays
        {
            get { return _delays.ToArray(); }
        }

        public void Advance(TimeSpan time)
        {
            Elapsed += time;
        }

        public void AdvanceMs(double milliseconds)
        {
            Advance(TimeSpan.FromMilliseconds(milliseconds));
        }

        public async Task Delay(TimeSpan time, CancellationToken cancel)
        {
            _delays.Add(time);
            if (_delays.Count > 10000) throw new InvalidOperationException("10,000 waits: the loop does not come to an end.");
            if (time < TimeSpan.Zero) throw new ArgumentOutOfRangeException("time", "Asked to wait " + time.TotalMilliseconds + " ms. A wait cannot be negative.");
            await Task.Yield();
            cancel.ThrowIfCancellationRequested();
            Elapsed += time;
        }
    }

    /// <summary>What the scan loop does when a scan takes longer than its period.</summary>
    public enum OverrunPolicy
    {
        /// <summary>Drop the scans that were missed and continue on the original grid. A PLC does this.</summary>
        Skip = 0,

        /// <summary>Run the missed scans at once, one after the other, until back on time.</summary>
        CatchUp = 1,
    }

    /// <summary>A storage bin with a quantity and its own lock object.</summary>
    public sealed class Bin
    {
        public Bin(int id, int quantity)
        {
            Id = id;
            Quantity = quantity;
        }

        /// <summary>Every bin has a different id. The id gives the order in which bins are locked.</summary>
        public int Id { get; }

        /// <summary>Only change it while holding <see cref="Gate"/>.</summary>
        public int Quantity { get; set; }

        /// <summary>The lock object of this bin. Private objects like this one are what you lock on, never the bin itself.</summary>
        public object Gate { get; } = new object();
    }

    public enum TransferResult
    {
        Moved = 0,
        NotEnoughStock = 1,
        TimedOut = 2,
    }

    /// <summary>
    /// A stand-in for the WinForms or WPF user-interface thread. Work posted to it waits in a queue
    /// until the test runs it with <see cref="RunPending"/>, as the real UI thread would between two
    /// clicks. While it runs, <see cref="IsRunningHere"/> is true.
    /// </summary>
    public sealed class FakeUiContext : SynchronizationContext
    {
        private readonly ConcurrentQueue<Tuple<SendOrPostCallback, object>> _queue = new ConcurrentQueue<Tuple<SendOrPostCallback, object>>();
        private int _posts;
        [ThreadStatic] private static bool _here;

        public int Posts
        {
            get { return Volatile.Read(ref _posts); }
        }

        public int Waiting
        {
            get { return _queue.Count; }
        }

        public static bool IsRunningHere
        {
            get { return _here; }
        }

        public override void Post(SendOrPostCallback d, object state)
        {
            Interlocked.Increment(ref _posts);
            _queue.Enqueue(Tuple.Create(d, state));
        }

        public override void Send(SendOrPostCallback d, object state)
        {
            throw new InvalidOperationException("Send blocks the caller until the UI thread is free. Use Post.");
        }

        /// <summary>Runs everything posted so far, on the calling thread, as the UI thread would. Returns how many.</summary>
        public int RunPending()
        {
            var ran = 0;
            Tuple<SendOrPostCallback, object> item;
            var before = SynchronizationContext.Current;
            SetSynchronizationContext(this);
            _here = true;
            try
            {
                while (_queue.TryDequeue(out item))
                {
                    item.Item1(item.Item2);
                    ran++;
                    if (ran > 10000) throw new InvalidOperationException("10,000 posts in one go: something posts in a loop.");
                }
            }
            finally
            {
                _here = false;
                SetSynchronizationContext(before);
            }

            return ran;
        }
    }

    /// <summary>A delay for tests that records what was asked for and returns almost at once.</summary>
    public sealed class FakeDelay
    {
        private readonly List<TimeSpan> _requested = new List<TimeSpan>();
        private readonly object _gate = new object();

        public IReadOnlyList<TimeSpan> Requested
        {
            get
            {
                lock (_gate) return _requested.ToArray();
            }
        }

        public async Task Wait(TimeSpan time, CancellationToken cancel)
        {
            lock (_gate)
            {
                _requested.Add(time);
                if (_requested.Count > 10000) throw new InvalidOperationException("10,000 waits: the loop does not come to an end.");
            }

            await Task.Yield();
            cancel.ThrowIfCancellationRequested();
        }
    }
}
