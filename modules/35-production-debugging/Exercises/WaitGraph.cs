using System;
using System.Collections.Generic;
using System.Linq;
using M35.ProductionDebugging.Support;

namespace M35.ProductionDebugging.Exercises
{
    /// <summary>
    /// Reading a hang from a thread dump. Every waiting thread points at the thread holding the lock
    /// it wants. Follow the arrows: a circle is a deadlock; the end of a chain is the head blocker.
    /// </summary>
    public static class WaitGraph
    {
        /// <summary>The thread that holds this lock, or null.</summary>
        public static ThreadState HolderOf(IEnumerable<ThreadState> threads, string lockName)
        {
            return threads.FirstOrDefault(t => t.Holds.Contains(lockName));
        }

        // EXERCISE 3a: Find a deadlock.
        //   - From each thread, follow "waits for a lock -> the thread holding it" until you reach a
        //     thread that is not waiting (no deadlock on this path) or a thread you already passed on
        //     THIS walk (a cycle).
        //   - Return the cycle as lines "<thread> holds <the lock the previous one wants>, waits for <lock>",
        //     starting at the thread whose name sorts first (ordinal), in the order of the arrows.
        //   - No cycle: an empty list.
        public static IReadOnlyList<string> FindDeadlock(IReadOnlyList<ThreadState> threads)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 3b: Who is everyone ultimately waiting for?
        //   - Follow the arrows from the named thread (unknown name: ArgumentException).
        //   - The first thread that is not waiting for a lock is the head blocker: return
        //     "<thread>: <Doing>" (or just the name when Doing is null). The thread itself, if it is not waiting.
        //   - A lock nobody holds: "<lock>: not held (lost wake-up?)".
        //   - Coming back to a thread already passed: "deadlock".
        public static string HeadBlocker(IReadOnlyList<ThreadState> threads, string thread)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
