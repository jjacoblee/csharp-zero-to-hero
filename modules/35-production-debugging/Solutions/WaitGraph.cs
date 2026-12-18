using System;
using System.Collections.Generic;
using System.Linq;
using M35.ProductionDebugging.Support;

namespace M35.ProductionDebugging.Solutions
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
            foreach (var start in threads)
            {
                var path = new List<ThreadState>();
                var current = start;
                while (current != null && current.WaitsFor != null && !path.Contains(current))
                {
                    path.Add(current);
                    current = HolderOf(threads, current.WaitsFor);
                }

                if (current == null || current.WaitsFor == null) continue;

                var cycle = path.Skip(path.IndexOf(current)).ToList();
                var first = cycle.IndexOf(cycle.OrderBy(t => t.Thread, StringComparer.Ordinal).First());
                var ordered = cycle.Skip(first).Concat(cycle.Take(first)).ToList();
                var lines = new List<string>();
                for (var i = 0; i < ordered.Count; i++)
                {
                    var thread = ordered[i];
                    var previous = ordered[(i + ordered.Count - 1) % ordered.Count];
                    lines.Add(thread.Thread + " holds " + previous.WaitsFor + ", waits for " + thread.WaitsFor);
                }

                return lines;
            }

            return new List<string>();
        }

        // EXERCISE 3b: Who is everyone ultimately waiting for?
        //   - Follow the arrows from the named thread (unknown name: ArgumentException).
        //   - The first thread that is not waiting for a lock is the head blocker: return
        //     "<thread>: <Doing>" (or just the name when Doing is null). The thread itself, if it is not waiting.
        //   - A lock nobody holds: "<lock>: not held (lost wake-up?)".
        //   - Coming back to a thread already passed: "deadlock".
        public static string HeadBlocker(IReadOnlyList<ThreadState> threads, string thread)
        {
            var current = threads.FirstOrDefault(t => t.Thread == thread);
            if (current == null) throw new ArgumentException("No thread " + thread + " in the dump.");

            var seen = new HashSet<ThreadState>();
            while (current.WaitsFor != null)
            {
                if (!seen.Add(current)) return "deadlock";
                var holder = HolderOf(threads, current.WaitsFor);
                if (holder == null) return current.WaitsFor + ": not held (lost wake-up?)";
                current = holder;
            }

            return current.Doing == null ? current.Thread : current.Thread + ": " + current.Doing;
        }
    }
}
