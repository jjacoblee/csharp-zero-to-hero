using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace M32.FailSafe.Support
{
    // ---- clocks --------------------------------------------------------------------------------

    /// <summary>The time of day, in UTC. Used for timestamps that people read and for expiry of messages.</summary>
    public interface IWallClock
    {
        DateTimeOffset UtcNow { get; }
    }

    /// <summary>A clock that only moves forward (a Stopwatch). Used for timeouts: nothing can set it back.</summary>
    public interface IMonotonicClock
    {
        TimeSpan Elapsed { get; }
    }

    public sealed class SystemClocks : IWallClock, IMonotonicClock
    {
        private readonly System.Diagnostics.Stopwatch _watch = System.Diagnostics.Stopwatch.StartNew();

        public DateTimeOffset UtcNow
        {
            get { return DateTimeOffset.UtcNow; }
        }

        public TimeSpan Elapsed
        {
            get { return _watch.Elapsed; }
        }
    }

    /// <summary>Both clocks for tests. Time only moves when the test says so.</summary>
    public sealed class FakeClocks : IWallClock, IMonotonicClock
    {
        public FakeClocks()
            : this(new DateTimeOffset(2026, 6, 1, 8, 0, 0, TimeSpan.Zero))
        {
        }

        public FakeClocks(DateTimeOffset start)
        {
            UtcNow = start;
        }

        public DateTimeOffset UtcNow { get; private set; }

        public TimeSpan Elapsed { get; private set; }

        public void Pass(TimeSpan time)
        {
            if (time < TimeSpan.Zero) throw new ArgumentOutOfRangeException("time", "Real time never goes backwards.");
            UtcNow += time;
            Elapsed += time;
        }

        public void PassSeconds(double seconds)
        {
            Pass(TimeSpan.FromSeconds(seconds));
        }
    }

    // ---- exercise 1: setpoints -------------------------------------------------------------------

    /// <summary>What the process allows for one setpoint. Comes from the process engineer, not from the programmer.</summary>
    public sealed class SetpointLimits
    {
        public SetpointLimits(string tag, double minimum, double maximum, double maxStep)
        {
            if (maximum < minimum) throw new ArgumentException("maximum is below minimum.");
            if (maxStep <= 0) throw new ArgumentOutOfRangeException("maxStep");
            Tag = tag;
            Minimum = minimum;
            Maximum = maximum;
            MaxStep = maxStep;
        }

        public string Tag { get; }

        public double Minimum { get; }

        public double Maximum { get; }

        /// <summary>The largest change from the current value that one entry may make.</summary>
        public double MaxStep { get; }
    }

    public enum SetpointProblem
    {
        None = 0,
        NotANumber = 1,
        BelowMinimum = 2,
        AboveMaximum = 3,
        StepTooLarge = 4,
    }

    /// <summary>The answer of a setpoint check: accepted with a value, or refused with a reason an operator can read.</summary>
    public sealed class SetpointDecision
    {
        private SetpointDecision(bool accepted, double value, SetpointProblem problem, string message)
        {
            Accepted = accepted;
            Value = value;
            Problem = problem;
            Message = message;
        }

        public bool Accepted { get; }

        public double Value { get; }

        public SetpointProblem Problem { get; }

        public string Message { get; }

        public static SetpointDecision Accept(double value)
        {
            return new SetpointDecision(true, value, SetpointProblem.None, "OK");
        }

        public static SetpointDecision Refuse(SetpointProblem problem, string message)
        {
            return new SetpointDecision(false, double.NaN, problem, message);
        }

        public override string ToString()
        {
            return Accepted ? "accepted " + Value : "refused (" + Problem + "): " + Message;
        }
    }

    // ---- exercise 2: select before operate --------------------------------------------------------

    public enum OperateResult
    {
        Done = 0,
        NotSelected = 1,
        Expired = 2,
        WrongDevice = 3,
        WrongOperator = 4,
    }

    /// <summary>The real equipment behind select-before-operate: a breaker, a valve, a conveyor start. Something that moves.</summary>
    public interface ISwitchgear
    {
        void Operate(string device, string command);
    }

    /// <summary>Switchgear for tests. It records what it was told to do.</summary>
    public sealed class FakeSwitchgear : ISwitchgear
    {
        private readonly List<string> _operations = new List<string>();

        public IReadOnlyList<string> Operations
        {
            get { return _operations; }
        }

        public void Operate(string device, string command)
        {
            _operations.Add(device + ": " + command);
        }
    }

    // ---- exercise 3: commands that wait in a queue ------------------------------------------------

    /// <summary>A command as it arrives from a queue: maybe late, maybe twice, maybe out of order.</summary>
    public sealed class Command
    {
        public Command(string id, string target, long sequence, string action, DateTimeOffset createdUtc, TimeSpan timeToLive)
        {
            Id = id;
            Target = target;
            Sequence = sequence;
            Action = action;
            CreatedUtc = createdUtc;
            TimeToLive = timeToLive;
        }

        /// <summary>Unique per command. The same Id twice is the same command delivered twice.</summary>
        public string Id { get; }

        /// <summary>What it acts on: "conveyor-3", "press-1/setpoint".</summary>
        public string Target { get; }

        /// <summary>Increases with every command the sender makes for one target. Higher is newer.</summary>
        public long Sequence { get; }

        public string Action { get; }

        public DateTimeOffset CreatedUtc { get; }

        /// <summary>How long the command stays meaningful. "Start conveyor" from 40 minutes ago is not.</summary>
        public TimeSpan TimeToLive { get; }

        public override string ToString()
        {
            return Id + " " + Target + " #" + Sequence + " " + Action;
        }
    }

    public enum CommandVerdict
    {
        Execute = 0,
        Duplicate = 1,
        Expired = 2,
        Superseded = 3,
    }

    // ---- exercise 4: write, then read back -------------------------------------------------------

    /// <summary>Thrown by a device for a failed call: a timeout, a refused write, a lost connection.</summary>
    public sealed class DeviceException : Exception
    {
        public DeviceException(string message)
            : base(message)
        {
        }
    }

    /// <summary>Named values on a controller, the way OPC UA or a tag-based PLC driver shows them.</summary>
    public interface ITagDevice
    {
        Task WriteAsync(string tag, double value, CancellationToken cancel);

        Task<double> ReadAsync(string tag, CancellationToken cancel);
    }

    /// <summary>
    /// A PLC with the habits of real ones. It can clamp a value to its own limit, ignore remote writes
    /// (the panel is switched to "local"), lose a number of writes, or fail calls.
    /// Everything completes at once; nothing waits.
    /// </summary>
    public sealed class FakeTagDevice : ITagDevice
    {
        private readonly Dictionary<string, double> _tags = new Dictionary<string, double>();
        private readonly Dictionary<string, double> _clamp = new Dictionary<string, double>();

        public int Writes { get; private set; }

        public int Reads { get; private set; }

        /// <summary>True: the operator switched the panel to local. Remote writes are accepted and ignored.</summary>
        public bool LocalMode { get; set; }

        /// <summary>The next n writes are acknowledged but lost (a lost packet after the acknowledge, a scan that overwrote it).</summary>
        public int LoseNextWrites { get; set; }

        /// <summary>The next n writes throw DeviceException.</summary>
        public int FailNextWrites { get; set; }

        /// <summary>The next n reads throw DeviceException.</summary>
        public int FailNextReads { get; set; }

        public void Set(string tag, double value)
        {
            _tags[tag] = value;
        }

        public double Peek(string tag)
        {
            double value;
            return _tags.TryGetValue(tag, out value) ? value : 0;
        }

        /// <summary>The PLC program limits this tag to at most 'maximum', whatever is written.</summary>
        public void ClampAt(string tag, double maximum)
        {
            _clamp[tag] = maximum;
        }

        public Task WriteAsync(string tag, double value, CancellationToken cancel)
        {
            cancel.ThrowIfCancellationRequested();
            Writes++;
            if (FailNextWrites > 0)
            {
                FailNextWrites--;
                return FromException(new DeviceException("write to " + tag + " timed out"));
            }

            if (LoseNextWrites > 0)
            {
                LoseNextWrites--;
                return Task.FromResult(0);
            }

            if (!LocalMode)
            {
                double max;
                _tags[tag] = _clamp.TryGetValue(tag, out max) ? Math.Min(value, max) : value;
            }

            return Task.FromResult(0);
        }

        public Task<double> ReadAsync(string tag, CancellationToken cancel)
        {
            cancel.ThrowIfCancellationRequested();
            Reads++;
            if (FailNextReads > 0)
            {
                FailNextReads--;
                var failed = new TaskCompletionSource<double>();
                failed.SetException(new DeviceException("read of " + tag + " timed out"));
                return failed.Task;
            }

            return Task.FromResult(Peek(tag));
        }

        private static Task FromException(Exception error)
        {
            var failed = new TaskCompletionSource<int>();
            failed.SetException(error);
            return failed.Task;
        }
    }

    public enum WriteOutcome
    {
        Verified = 0,
        Mismatch = 1,
        Failed = 2,
    }

    public sealed class WriteResult
    {
        public WriteResult(WriteOutcome outcome, int attempts, double readBack, string error)
        {
            Outcome = outcome;
            Attempts = attempts;
            ReadBack = readBack;
            Error = error;
        }

        public WriteOutcome Outcome { get; }

        /// <summary>How many writes were tried.</summary>
        public int Attempts { get; }

        /// <summary>The last value read back, or NaN when no read succeeded.</summary>
        public double ReadBack { get; }

        /// <summary>The last error message, or null.</summary>
        public string Error { get; }

        public override string ToString()
        {
            return Outcome + " after " + Attempts + " attempt(s), read back " + ReadBack + (Error == null ? "" : " (" + Error + ")");
        }
    }

    // ---- exercise 5: heartbeats ------------------------------------------------------------------

    public enum LinkState
    {
        Starting = 0,
        Healthy = 1,
        Lost = 2,
    }

    // ---- exercise 6: audit trail -----------------------------------------------------------------

    /// <summary>One line of the audit trail. Never changed after it is written.</summary>
    public sealed class AuditEntry
    {
        public AuditEntry(long number, DateTimeOffset atUtc, string user, string tag, string oldValue, string newValue, string reason, string previousHash, string hash)
        {
            Number = number;
            AtUtc = atUtc;
            User = user;
            Tag = tag;
            OldValue = oldValue;
            NewValue = newValue;
            Reason = reason;
            PreviousHash = previousHash;
            Hash = hash;
        }

        public long Number { get; }

        public DateTimeOffset AtUtc { get; }

        public string User { get; }

        public string Tag { get; }

        public string OldValue { get; }

        public string NewValue { get; }

        public string Reason { get; }

        /// <summary>The Hash of the entry before this one ("" for the first).</summary>
        public string PreviousHash { get; }

        /// <summary>SHA-256 of this entry's fields and PreviousHash, as lowercase hex.</summary>
        public string Hash { get; }

        public override string ToString()
        {
            return "#" + Number + " " + AtUtc.ToString("u") + " " + User + " " + Tag + ": " + OldValue + " -> " + NewValue + " (" + Reason + ")";
        }
    }

    /// <summary>Where the entries are kept. In production: a table that the application may only INSERT into.</summary>
    public interface IAuditStore
    {
        IReadOnlyList<AuditEntry> All();

        void Add(AuditEntry entry);
    }

    /// <summary>An in-memory store. <see cref="Tamper"/> lets a test play the part of someone editing the table by hand.</summary>
    public sealed class InMemoryAuditStore : IAuditStore
    {
        private readonly List<AuditEntry> _entries = new List<AuditEntry>();

        public IReadOnlyList<AuditEntry> All()
        {
            return _entries.ToList();
        }

        public void Add(AuditEntry entry)
        {
            _entries.Add(entry);
        }

        /// <summary>Replace entry 'index' (0-based) with a changed copy: a different new value, hash left as it was.</summary>
        public void Tamper(int index, string newValue)
        {
            var e = _entries[index];
            _entries[index] = new AuditEntry(e.Number, e.AtUtc, e.User, e.Tag, e.OldValue, newValue, e.Reason, e.PreviousHash, e.Hash);
        }

        public void RemoveAt(int index)
        {
            _entries.RemoveAt(index);
        }
    }
}
