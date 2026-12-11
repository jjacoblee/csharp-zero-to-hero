using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using M28.Devices.Support;

namespace M28.Devices.Solutions
{
    /// <summary>
    /// The edge device's promise: measure now, deliver when possible. Samples go into a local
    /// store first, always. A separate step sends the oldest ones to the server and removes them
    /// only after the server has confirmed them.
    /// </summary>
    public sealed class StoreAndForward
    {
        private readonly FakeBufferStore _store;
        private readonly int _capacity;

        public StoreAndForward(FakeBufferStore store, int capacity)
        {
            _store = store;
            _capacity = capacity;
        }

        /// <summary>How many samples were thrown away because the store was full.</summary>
        public int Dropped { get; private set; }

        // EXERCISE 5a: Keep a sample. This must never fail because the server is unreachable, so
        // it does not talk to the server at all.
        //   - The store already holds _capacity samples -> remove the OLDEST one and count it in Dropped.
        //   - Append the sample.
        public void Record(Sample sample)
        {
            if (_store.Count >= _capacity)
            {
                _store.RemoveOldest(1);
                Dropped++;
            }

            _store.Append(sample);
        }

        // EXERCISE 5b: Send what is waiting, oldest first, in batches. Return how many samples were delivered.
        // Repeat:
        //   - Peek at the oldest batchSize samples (do not remove them). None -> finished.
        //   - await send(batch).
        //   - It returned: the server has them. NOW remove that many from the store, and count them.
        //   - It threw IOException: the link is down. Stop, and leave everything where it is.
        //     The next call tries again from the same sample.
        public async Task<int> FlushAsync(Func<IReadOnlyList<Sample>, Task> send, int batchSize)
        {
            var delivered = 0;

            while (true)
            {
                var batch = _store.Peek(batchSize);
                if (batch.Count == 0) break;

                try
                {
                    await send(batch).ConfigureAwait(false);
                }
                catch (IOException)
                {
                    break;
                }

                _store.RemoveOldest(batch.Count);
                delivered += batch.Count;
            }

            return delivered;
        }
    }
}
