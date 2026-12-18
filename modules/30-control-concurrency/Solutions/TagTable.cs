using System.Collections.Generic;
using System.Threading;
using M30.ControlThreads.Support;

namespace M30.ControlThreads.Solutions
{
    /// <summary>
    /// The current value of every tag, shared by one poller that writes and fifty screens that read.
    /// Readers never lock and never see half a scan: the table holds ONE reference to a frozen
    /// snapshot, and a writer replaces the whole snapshot in one atomic step. Copy-on-write.
    /// </summary>
    public sealed class TagTable
    {
        private TagSnapshot _current = TagSnapshot.Empty;

        // EXERCISE 2a: The snapshot readers see. Read the field with Volatile.Read, so that every
        // thread sees the latest one that was published and never a stale copy.
        public TagSnapshot Current
        {
            get
            {
                return Volatile.Read(ref _current);
            }
        }

        // EXERCISE 2b: Publish one whole scan.
        //   - Build a new TagSnapshot(scan, values). (Its constructor copies the dictionary.)
        //   - Make it the current one with Volatile.Write. One reference changes; nothing else.
        //   Readers that already hold the old snapshot keep reading it, unharmed.
        public void Publish(long scan, IDictionary<string, double> values)
        {
            var next = new TagSnapshot(scan, values);
            Volatile.Write(ref _current, next);
        }

        // EXERCISE 2c: Change ONE tag. Unlike Publish, several threads may call this at once
        // (the HMI and the recipe loader), and no change may be lost.
        //   loop:
        //     - before = Volatile.Read(ref _current)
        //     - after  = before.With(tag, value)
        //     - Interlocked.CompareExchange(ref _current, after, before): it stores 'after' only if the
        //       field still holds 'before', and returns what the field held.
        //     - it returned 'before': done. Otherwise somebody else got in first: start again from their snapshot.
        public void Set(string tag, double value)
        {
            while (true)
            {
                var before = Volatile.Read(ref _current);
                var after = before.With(tag, value);
                if (Interlocked.CompareExchange(ref _current, after, before) == before) return;
            }
        }
    }
}
