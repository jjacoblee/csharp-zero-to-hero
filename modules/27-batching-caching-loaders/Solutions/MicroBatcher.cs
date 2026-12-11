using System;
using System.Collections.Generic;

namespace M27.Batching.Solutions
{
    /// <summary>
    /// Collects single items (sensor readings, log lines, events) and hands them back in batches:
    /// when enough have arrived, or when the oldest one has waited long enough, whichever comes
    /// first. The caller writes each batch in one round trip.
    /// </summary>
    public sealed class MicroBatcher<T>
    {
        private readonly object _gate = new object();
        private readonly int _maxSize;
        private readonly TimeSpan _maxWait;
        private List<T> _buffer = new List<T>();
        private DateTime _oldest;

        public MicroBatcher(int maxSize, TimeSpan maxWait)
        {
            _maxSize = maxSize;
            _maxWait = maxWait;
        }

        /// <summary>Given: everything that is waiting, for shutdown. Null when nothing is waiting.</summary>
        public IReadOnlyList<T> Flush()
        {
            lock (_gate)
            {
                return _buffer.Count == 0 ? null : TakeBuffer();
            }
        }

        /// <summary>Given: hands out the buffer and starts a new, empty one. Call it inside the lock.</summary>
        private IReadOnlyList<T> TakeBuffer()
        {
            var batch = _buffer;
            _buffer = new List<T>();
            return batch;
        }

        // EXERCISE 2a: Add one item. Many threads call this at the same time, so do all of it
        // inside lock (_gate).
        //   - If the buffer is empty, this item is the oldest: remember 'now' in _oldest.
        //   - Add the item.
        //   - The buffer has reached _maxSize -> return TakeBuffer(). Otherwise return null.
        public IReadOnlyList<T> Add(T item, DateTime now)
        {
            lock (_gate)
            {
                if (_buffer.Count == 0) _oldest = now;
                _buffer.Add(item);

                return _buffer.Count >= _maxSize ? TakeBuffer() : null;
            }
        }

        // EXERCISE 2b: A timer calls this every few hundred milliseconds. Inside lock (_gate):
        //   - Nothing waiting, or the oldest item has waited less than _maxWait -> return null.
        //   - Otherwise return TakeBuffer(), however few items it holds.
        public IReadOnlyList<T> Tick(DateTime now)
        {
            lock (_gate)
            {
                if (_buffer.Count == 0 || now - _oldest < _maxWait) return null;

                return TakeBuffer();
            }
        }
    }
}
