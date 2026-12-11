using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using M27.Batching.Support;

namespace M27.Batching.Solutions
{
    /// <summary>
    /// A cache for master data that a line cannot work without. Values are fresh for a short
    /// time. When the owner (the ERP) cannot be reached, the last known value is still handed
    /// out for a longer time, clearly marked as stale, instead of stopping production.
    /// </summary>
    public sealed class StaleOnErrorCache<TKey, TValue>
    {
        private sealed class Entry
        {
            public TValue Value;
            public DateTime LoadedAt;
        }

        private readonly object _gate = new object();
        private readonly Dictionary<TKey, Entry> _entries = new Dictionary<TKey, Entry>();
        private readonly TimeSpan _freshFor;
        private readonly TimeSpan _usableFor;

        /// <param name="freshFor">How long a value is served without asking the owner.</param>
        /// <param name="usableFor">How long a value may still be served when the owner cannot be reached.</param>
        public StaleOnErrorCache(TimeSpan freshFor, TimeSpan usableFor)
        {
            _freshFor = freshFor;
            _usableFor = usableFor;
        }

        // EXERCISE 6: Return the value with where it came from. Age = now - entry.LoadedAt.
        //   - There is an entry younger than _freshFor -> Cached(value, CacheSource.Cache, its LoadedAt).
        //     Do not call load.
        //   - Otherwise await load(key).
        //       It worked -> store it with LoadedAt = now, return Cached(value, CacheSource.Loaded, now).
        //       It threw, and there is an entry younger than _usableFor
        //                 -> Cached(old value, CacheSource.Stale, its LoadedAt). Keep the entry as it is.
        //       It threw, and there is no such entry -> let the exception pass.
        // Use lock (_gate) around every access to _entries, and never around the await.
        public async Task<Cached<TValue>> GetAsync(TKey key, Func<TKey, Task<TValue>> load, DateTime now)
        {
            Entry entry;
            lock (_gate)
            {
                _entries.TryGetValue(key, out entry);
            }

            if (entry != null && now - entry.LoadedAt < _freshFor)
            {
                return new Cached<TValue>(entry.Value, CacheSource.Cache, entry.LoadedAt);
            }

            try
            {
                var value = await load(key).ConfigureAwait(false);

                lock (_gate)
                {
                    _entries[key] = new Entry { Value = value, LoadedAt = now };
                }

                return new Cached<TValue>(value, CacheSource.Loaded, now);
            }
            catch (Exception) when (entry != null && now - entry.LoadedAt < _usableFor)
            {
                return new Cached<TValue>(entry.Value, CacheSource.Stale, entry.LoadedAt);
            }
        }
    }
}
