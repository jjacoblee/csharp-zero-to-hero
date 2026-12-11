using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace M27.Batching.Solutions
{
    /// <summary>
    /// The cure for "N+1 queries". Code asks for one thing at a time (LoadAsync) and gets a
    /// Task. Nothing is fetched yet. DispatchAsync then fetches everything that was asked for in
    /// ONE round trip and completes all those tasks. Create one loader per request or per job
    /// run, use it from one thread, and throw it away afterwards.
    /// </summary>
    public sealed class BatchLoader<TKey, TValue>
    {
        private readonly Func<IReadOnlyList<TKey>, Task<IDictionary<TKey, TValue>>> _loadMany;
        private readonly Dictionary<TKey, TaskCompletionSource<TValue>> _pending = new Dictionary<TKey, TaskCompletionSource<TValue>>();

        /// <param name="loadMany">Fetches many keys in one round trip. Keys that do not exist are missing from the result.</param>
        public BatchLoader(Func<IReadOnlyList<TKey>, Task<IDictionary<TKey, TValue>>> loadMany)
        {
            _loadMany = loadMany;
        }

        // EXERCISE 7a: Promise a value without fetching it.
        //   - The key is already waiting in _pending -> return the SAME task again.
        //   - Otherwise create a TaskCompletionSource<TValue>, put it into _pending under the key,
        //     and return its Task.
        // Do not call _loadMany here.
        public Task<TValue> LoadAsync(TKey key)
        {
            TaskCompletionSource<TValue> source;
            if (!_pending.TryGetValue(key, out source))
            {
                source = new TaskCompletionSource<TValue>();
                _pending.Add(key, source);
            }

            return source.Task;
        }

        // EXERCISE 7b: Fetch everything that is waiting, in one call, and keep the promises.
        //   - Nothing waiting -> return without calling _loadMany.
        //   - Copy _pending into a local dictionary and Clear _pending, BEFORE the await. Keys asked
        //     for while the fetch is running belong to the next dispatch.
        //   - await _loadMany(list of the keys).
        //   - For each waiting key: found in the result -> SetResult(value).
        //     Not found -> SetException(new KeyNotFoundException(...)).
        //   - _loadMany threw -> every waiting task gets that exception (TrySetException), and
        //     DispatchAsync itself does not throw.
        public async Task DispatchAsync()
        {
            if (_pending.Count == 0) return;

            var batch = new Dictionary<TKey, TaskCompletionSource<TValue>>(_pending);
            _pending.Clear();

            try
            {
                var found = await _loadMany(batch.Keys.ToList()).ConfigureAwait(false);

                foreach (var pair in batch)
                {
                    TValue value;
                    if (found.TryGetValue(pair.Key, out value))
                    {
                        pair.Value.SetResult(value);
                    }
                    else
                    {
                        pair.Value.SetException(new KeyNotFoundException("Nothing was found for key " + pair.Key + "."));
                    }
                }
            }
            catch (Exception error)
            {
                foreach (var source in batch.Values) source.TrySetException(error);
            }
        }
    }
}
