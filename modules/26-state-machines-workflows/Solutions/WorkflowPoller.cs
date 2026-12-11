using System;
using System.Threading.Tasks;
using M26.Workflows.Support;

namespace M26.Workflows.Solutions
{
    /// <summary>
    /// The heartbeat of the engine. A background service calls RunDueAsync every few seconds. It
    /// finds the instances whose time has come, claims each one so that no second worker takes
    /// it, and hands it to the 'advance' function (which executes or compensates one step).
    /// </summary>
    public sealed class WorkflowPoller
    {
        private readonly FakeWorkflowTable _table;
        private readonly string _worker;
        private readonly TimeSpan _lease;
        private readonly int _batchSize;
        private readonly Func<WorkflowInstance, DateTime, Task> _advance;

        public WorkflowPoller(FakeWorkflowTable table, string worker, TimeSpan lease, int batchSize, Func<WorkflowInstance, DateTime, Task> advance)
        {
            _table = table;
            _worker = worker;
            _lease = lease;
            _batchSize = batchSize;
            _advance = advance;
        }

        // EXERCISE 7: One round of polling. Return how many instances were advanced.
        // For each id from _table.FindDue(now, _batchSize):
        //   - _table.TryClaim(id, _worker, now, _lease). false -> another worker has it: skip it.
        //   - Load the instance AFTER claiming it, and await _advance(instance, now).
        //   - It returned: count it, and Release the claim.
        //   - It threw: that is a bug or a dying process, not a failed step (those are handled
        //     inside advance). Do NOT release and do not count. The lease runs out by itself, and
        //     the instance is picked up again then. Carry on with the next id.
        public async Task<int> RunDueAsync(DateTime now)
        {
            var advanced = 0;

            foreach (var id in _table.FindDue(now, _batchSize))
            {
                if (!_table.TryClaim(id, _worker, now, _lease)) continue;

                try
                {
                    var instance = _table.Load(id);
                    await _advance(instance, now).ConfigureAwait(false);

                    advanced++;
                    _table.Release(id, _worker);
                }
                catch (Exception)
                {
                    // Leave the claim in place. It expires, and the next round after that retries.
                }
            }

            return advanced;
        }
    }
}
