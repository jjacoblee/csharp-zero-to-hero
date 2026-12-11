using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using M27.Batching.Support;

namespace M27.Batching.Solutions
{
    /// <summary>
    /// Writes many rows in batches. When the target refuses a batch because of one bad row, it
    /// does not fall back to row-by-row. It cuts the batch in half and tries each half, again
    /// and again, until the bad rows stand alone.
    /// </summary>
    public sealed class BulkLoader<T>
    {
        private readonly int _batchSize;
        private readonly Func<IReadOnlyList<T>, Task> _writeBatch;

        /// <param name="batchSize">Rows per round trip.</param>
        /// <param name="writeBatch">Writes one batch, all rows or none. Throws BatchRejectedException when a row in it is bad.</param>
        public BulkLoader(int batchSize, Func<IReadOnlyList<T>, Task> writeBatch)
        {
            _batchSize = batchSize;
            _writeBatch = writeBatch;
        }

        // EXERCISE 3a: Cut 'rows' into batches of _batchSize (the last one may be shorter), give
        // each to WriteOrSplitAsync, and add up what it returns. Collect refused rows in one
        // list. Return new LoadReport<T>(written, rejected).
        public async Task<LoadReport<T>> LoadAsync(IReadOnlyList<T> rows)
        {
            var written = 0;
            var rejected = new List<T>();

            for (var start = 0; start < rows.Count; start += _batchSize)
            {
                var batch = rows.Skip(start).Take(_batchSize).ToList();
                written += await WriteOrSplitAsync(batch, rejected).ConfigureAwait(false);
            }

            return new LoadReport<T>(written, rejected);
        }

        // EXERCISE 3b: Write one batch and return how many of its rows were written.
        //   - await _writeBatch(batch). It worked -> return batch.Count.
        //   - It threw BatchRejectedException:
        //       one row in the batch -> that row is the culprit: add it to 'rejected', return 0.
        //       more than one        -> split into a first half and a second half and call this
        //                               method for each (first half first). Return the sum.
        //   - Any other exception (the server is down) is not about the data. Let it pass.
        private async Task<int> WriteOrSplitAsync(IReadOnlyList<T> batch, List<T> rejected)
        {
            try
            {
                await _writeBatch(batch).ConfigureAwait(false);
                return batch.Count;
            }
            catch (BatchRejectedException)
            {
                if (batch.Count == 1)
                {
                    rejected.Add(batch[0]);
                    return 0;
                }

                var half = batch.Count / 2;
                var first = await WriteOrSplitAsync(batch.Take(half).ToList(), rejected).ConfigureAwait(false);
                var second = await WriteOrSplitAsync(batch.Skip(half).ToList(), rejected).ConfigureAwait(false);
                return first + second;
            }
        }
    }
}
