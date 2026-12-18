using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace M30.ControlThreads.Exercises
{
    /// <summary>
    /// Work for the same line runs in the order it arrived, one item at a time. Work for different
    /// lines runs in parallel. This is how Kafka partitions and per-customer queues keep order
    /// without making everything wait for everything else.
    /// </summary>
    public sealed class PerLineSequencer
    {
        private readonly object _gate = new object();
        private readonly Dictionary<string, Task> _tails = new Dictionary<string, Task>(StringComparer.Ordinal);

        /// <summary>Lines that have work queued or running. Lines with nothing to do are forgotten.</summary>
        public int ActiveLines
        {
            get
            {
                lock (_gate) return _tails.Count;
            }
        }

        // EXERCISE 4: Queue 'work' behind everything already queued for 'line'.
        //   Under the lock:
        //     - previous = the last task queued for this line, or Task.CompletedTask.
        //     - mine = a task that first waits for 'previous' to END (however it ended: a failure of
        //       the item before must not block this one), and then runs work().
        //     - store 'mine' as the line's last task.
        //   Outside the lock, after 'mine' has ended (however it ended):
        //     - under the lock: if the line's last task is still 'mine', remove the line.
        //   Return 'mine', so the caller sees this item's own result or exception.
        public Task EnqueueAsync(string line, Func<Task> work)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 4 (helper): wait for 'previous' to end, ignoring how it ended, then run work().
        private static async Task RunAfter(Task previous, Func<Task> work)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
