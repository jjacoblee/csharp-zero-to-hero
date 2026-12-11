using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace M26.Workflows.Support
{
    public enum WorkflowStatus
    {
        /// <summary>Going forwards: the step at StepIndex is the next one to execute.</summary>
        Running,

        /// <summary>All steps are done.</summary>
        Completed,

        /// <summary>A step failed for good. Going backwards: steps below StepIndex are being undone.</summary>
        Compensating,

        /// <summary>The workflow did not succeed, and everything it had done was undone.</summary>
        Failed,

        /// <summary>An undo keeps failing. A person has to look at it.</summary>
        NeedsAttention,
    }

    /// <summary>
    /// One row of the Workflows table: everything the engine must remember about one run of a
    /// workflow, so that ANY process can pick it up after a restart.
    /// </summary>
    public sealed class WorkflowInstance
    {
        public WorkflowInstance(string id, DateTime runAt)
        {
            Id = id;
            RunAt = runAt;
            Status = WorkflowStatus.Running;
        }

        public string Id { get; }

        public WorkflowStatus Status { get; set; }

        /// <summary>Steps 0 to StepIndex - 1 are complete. StepIndex is the next one to execute.</summary>
        public int StepIndex { get; set; }

        /// <summary>How often the current step has failed so far.</summary>
        public int Attempts { get; set; }

        /// <summary>Do nothing with this instance before this time (UTC). Timers and retry delays live here.</summary>
        public DateTime RunAt { get; set; }

        public string LastError { get; set; }

        public WorkflowInstance Clone()
        {
            return new WorkflowInstance(Id, RunAt)
            {
                Status = Status,
                StepIndex = StepIndex,
                Attempts = Attempts,
                LastError = LastError,
            };
        }
    }

    /// <summary>What a step is told when it runs.</summary>
    public sealed class StepContext
    {
        public StepContext(string instanceId, string stepName, int attempt)
        {
            InstanceId = instanceId;
            StepName = stepName;
            Attempt = attempt;
        }

        public string InstanceId { get; }

        public string StepName { get; }

        /// <summary>1 for the first try of this step, 2 for the first retry, and so on.</summary>
        public int Attempt { get; }

        /// <summary>
        /// The same for every execution of this step of this instance. A step passes it to the
        /// system it calls (module 24), so that running the step twice has the effect of running it once.
        /// </summary>
        public string IdempotencyKey
        {
            get { return InstanceId + ":" + StepName; }
        }
    }

    /// <summary>What a step answers when it has finished.</summary>
    public sealed class StepResult
    {
        private StepResult(TimeSpan delay)
        {
            Delay = delay;
        }

        /// <summary>How long the workflow must wait before its NEXT step. Zero means: carry on.</summary>
        public TimeSpan Delay { get; }

        /// <summary>The step is done. Carry on with the next one.</summary>
        public static StepResult Done()
        {
            return new StepResult(TimeSpan.Zero);
        }

        /// <summary>The step is done, and the next one must not start before the delay has passed ("let it cure for 30 minutes").</summary>
        public static StepResult DoneThenWait(TimeSpan delay)
        {
            return new StepResult(delay);
        }
    }

    public interface IWorkflowStep
    {
        string Name { get; }

        /// <summary>Does the work. May run more than once for the same instance, so it must be idempotent.</summary>
        Task<StepResult> ExecuteAsync(StepContext context);

        /// <summary>Undoes a step that completed. Must also be safe to call more than once.</summary>
        Task CompensateAsync(StepContext context);
    }

    /// <summary>A step built from two lambdas, which also counts how often it ran. Used by the tests and the examples.</summary>
    public sealed class Step : IWorkflowStep
    {
        private readonly Func<StepContext, StepResult> _execute;
        private readonly Action<StepContext> _compensate;

        public Step(string name, Func<StepContext, StepResult> execute = null, Action<StepContext> compensate = null)
        {
            Name = name;
            _execute = execute;
            _compensate = compensate;
            Contexts = new List<StepContext>();
        }

        public string Name { get; }

        public int Executions { get; private set; }

        public int Compensations { get; private set; }

        /// <summary>The context of every execution, in order.</summary>
        public List<StepContext> Contexts { get; }

        public Task<StepResult> ExecuteAsync(StepContext context)
        {
            Executions++;
            if (Executions > 10000) throw new InvalidOperationException("This step has run 10,000 times: a loop does not come to an end.");
            Contexts.Add(context);
            try
            {
                return Task.FromResult(_execute == null ? StepResult.Done() : _execute(context));
            }
            catch (Exception error)
            {
                return FromException<StepResult>(error);
            }
        }

        public Task CompensateAsync(StepContext context)
        {
            Compensations++;
            try
            {
                if (_compensate != null) _compensate(context);
                return Task.FromResult(true);
            }
            catch (Exception error)
            {
                return FromException<bool>(error);
            }
        }

        private static Task<T> FromException<T>(Exception error)
        {
            var source = new TaskCompletionSource<T>();
            source.SetException(error);
            return source.Task;
        }
    }

    /// <summary>How often a failing step is tried, and how long to wait between tries.</summary>
    public sealed class RetrySettings
    {
        public RetrySettings(int maxAttempts, TimeSpan baseDelay, TimeSpan maxDelay)
        {
            MaxAttempts = maxAttempts;
            BaseDelay = baseDelay;
            MaxDelay = maxDelay;
        }

        public int MaxAttempts { get; }

        public TimeSpan BaseDelay { get; }

        public TimeSpan MaxDelay { get; }

        /// <summary>
        /// Exponential backoff as in module 24: base, 2 x base, 4 x base ... capped at MaxDelay.
        /// (No jitter here, to keep the tests exact. In production add it.)
        /// </summary>
        public TimeSpan DelayAfter(int failedAttempts)
        {
            var factor = Math.Pow(2, Math.Max(0, failedAttempts - 1));
            var ticks = Math.Min(BaseDelay.Ticks * factor, MaxDelay.Ticks);
            return TimeSpan.FromTicks((long)ticks);
        }
    }

    /// <summary>
    /// Stands in for a Workflows table in SQL Server. Load gives you a COPY (as a query would), and
    /// nothing you do to that copy is remembered until you Save it.
    /// </summary>
    public sealed class FakeWorkflowTable
    {
        private sealed class Row
        {
            public WorkflowInstance Instance;
            public string LockedBy;
            public DateTime LockedUntil;
        }

        private readonly Dictionary<string, Row> _rows = new Dictionary<string, Row>();

        public int SaveCount { get; private set; }

        /// <summary>Test hook: the next Save throws, as if the process died just before it.</summary>
        public bool FailNextSave { get; set; }

        public void Insert(WorkflowInstance instance)
        {
            _rows.Add(instance.Id, new Row { Instance = instance.Clone() });
        }

        public WorkflowInstance Load(string id)
        {
            return _rows[id].Instance.Clone();
        }

        public void Save(WorkflowInstance instance)
        {
            if (FailNextSave)
            {
                FailNextSave = false;
                throw new InvalidOperationException("The process died before the checkpoint was written.");
            }

            SaveCount++;
            _rows[instance.Id].Instance = instance.Clone();
        }

        /// <summary>
        /// Ids of the instances that have work to do right now: still going (Running or
        /// Compensating), RunAt reached, and not claimed by a worker. Oldest RunAt first.
        /// </summary>
        public List<string> FindDue(DateTime now, int max)
        {
            return _rows.Values
                .Where(row => row.Instance.Status == WorkflowStatus.Running || row.Instance.Status == WorkflowStatus.Compensating)
                .Where(row => row.Instance.RunAt <= now)
                .Where(row => row.LockedBy == null || row.LockedUntil <= now)
                .OrderBy(row => row.Instance.RunAt)
                .ThenBy(row => row.Instance.Id, StringComparer.Ordinal)
                .Take(max)
                .Select(row => row.Instance.Id)
                .ToList();
        }

        /// <summary>
        /// Puts the worker's name on the row for a limited time (a lease), unless another worker
        /// holds an unexpired lease. Like
        /// <c>UPDATE ... SET LockedBy = @me, LockedUntil = @until WHERE Id = @id AND (LockedBy IS NULL OR LockedUntil &lt;= @now)</c>.
        /// </summary>
        public bool TryClaim(string id, string worker, DateTime now, TimeSpan lease)
        {
            var row = _rows[id];
            if (row.LockedBy != null && row.LockedUntil > now) return false;

            row.LockedBy = worker;
            row.LockedUntil = now + lease;
            return true;
        }

        /// <summary>Gives the row back, if this worker still holds it.</summary>
        public void Release(string id, string worker)
        {
            var row = _rows[id];
            if (row.LockedBy == worker) row.LockedBy = null;
        }

        /// <summary>Who holds the row at this moment, or null.</summary>
        public string LockedBy(string id, DateTime now)
        {
            var row = _rows[id];
            return row.LockedBy != null && row.LockedUntil > now ? row.LockedBy : null;
        }
    }
}
