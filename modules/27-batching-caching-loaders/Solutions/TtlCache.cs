using System;
using System.Collections.Generic;

namespace M27.Batching.Solutions
{
    /// <summary>
    /// Cache-aside with an expiry time: look in the cache; if the value is not there or too old,
    /// load it from its owner and keep it for a while.
    /// </summary>
    public sealed class TtlCache<TKey, TValue>
    {
        private sealed class Entry
        {
            public TValue Value;
            public DateTime ExpiresAt;
        }

        private readonly object _gate = new object();
        private readonly Dictionary<TKey, Entry> _entries = new Dictionary<TKey, Entry>();
        private readonly TimeSpan _timeToLive;

        public TtlCache(TimeSpan timeToLive)
        {
            _timeToLive = timeToLive;
        }

        /// <summary>How often a value was served from the cache.</summary>
        public int Hits { get; private set; }

        /// <summary>How often a value had to be loaded.</summary>
        public int Misses { get; private set; }

        // EXERCISE 5a: Return the value for the key.
        //   - Inside lock (_gate): there is an entry and 'now' is BEFORE its ExpiresAt -> count a
        //     hit and return its value.
        //   - Otherwise call load(key) OUTSIDE the lock. A slow load for one key must not make
        //     callers for other keys wait.
        //   - Inside the lock again: store the value with ExpiresAt = now + _timeToLive (replacing
        //     an old entry), count a miss. Return the value.
        //   - If load throws, store nothing and let the exception pass.
        public TValue GetOrAdd(TKey key, Func<TKey, TValue> load, DateTime now)
        {
            lock (_gate)
            {
                Entry entry;
                if (_entries.TryGetValue(key, out entry) && now < entry.ExpiresAt)
                {
                    Hits++;
                    return entry.Value;
                }
            }

            var value = load(key);

            lock (_gate)
            {
                _entries[key] = new Entry { Value = value, ExpiresAt = now + _timeToLive };
                Misses++;
            }

            return value;
        }

        // EXERCISE 5b: Forget the key, so that the next GetOrAdd loads it again. Call this when you
        // KNOW the value changed (you just saved it, or an event told you). Unknown keys are fine.
        public void Invalidate(TKey key)
        {
            lock (_gate)
            {
                _entries.Remove(key);
            }
        }
    }
}
