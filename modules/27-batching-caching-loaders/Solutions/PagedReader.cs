using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace M27.Batching.Solutions
{
    /// <summary>
    /// Reads a table that is too large for memory, one page at a time, by asking each time for
    /// "the next rows AFTER the last key I saw" (keyset paging).
    /// </summary>
    public sealed class PagedReader<T>
    {
        private readonly Func<int, int, Task<IReadOnlyList<T>>> _fetchPageAfter;
        private readonly Func<T, int> _keyOf;
        private readonly int _pageSize;

        /// <param name="fetchPageAfter">(afterKey, pageSize) -> the next rows with a key above afterKey, ordered by key.</param>
        /// <param name="keyOf">Reads the key out of a row.</param>
        /// <param name="pageSize">Rows per round trip.</param>
        public PagedReader(Func<int, int, Task<IReadOnlyList<T>>> fetchPageAfter, Func<T, int> keyOf, int pageSize)
        {
            _fetchPageAfter = fetchPageAfter;
            _keyOf = keyOf;
            _pageSize = pageSize;
        }

        // EXERCISE 4: Hand every row to 'handlePage', page by page, and return how many rows there were.
        //   - Start after key 0. Fetch a page with _fetchPageAfter(lastKey, _pageSize).
        //   - An empty page: you are done.
        //   - Otherwise await handlePage(page), count its rows, and remember the key of its LAST
        //     row as the new lastKey.
        //   - A page with fewer rows than _pageSize was the last one. Do not ask again.
        // Hold one page in memory at a time. Never collect the pages in a list.
        public async Task<int> ForEachPageAsync(Func<IReadOnlyList<T>, Task> handlePage)
        {
            var lastKey = 0;
            var total = 0;

            while (true)
            {
                var page = await _fetchPageAfter(lastKey, _pageSize).ConfigureAwait(false);
                if (page.Count == 0) break;

                await handlePage(page).ConfigureAwait(false);

                total += page.Count;
                lastKey = _keyOf(page[page.Count - 1]);

                if (page.Count < _pageSize) break;
            }

            return total;
        }
    }
}
