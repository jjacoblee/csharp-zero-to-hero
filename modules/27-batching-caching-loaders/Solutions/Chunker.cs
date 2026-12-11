using System;
using System.Collections.Generic;

namespace M27.Batching.Solutions
{
    /// <summary>
    /// Cuts a long sequence into pieces of a fixed size. Modern .NET has Enumerable.Chunk for
    /// this; .NET Framework does not, so there you write it once and keep it.
    /// </summary>
    public static class Chunker
    {
        // EXERCISE 1: Chunk(source, 3) over 1..8 gives [1,2,3], [4,5,6], [7,8].
        //   - source null -> ArgumentNullException, size below 1 -> ArgumentOutOfRangeException.
        //     Both at the moment Chunk is CALLED, not when somebody starts the foreach.
        //   - Lazy: read only as many items from the source as the chunks that were asked for need.
        //   - The last chunk may be shorter. There is never an empty chunk.
        //   - Every chunk is its own list. Do not hand out one list and refill it.
        public static IEnumerable<IReadOnlyList<T>> Chunk<T>(IEnumerable<T> source, int size)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (size < 1) throw new ArgumentOutOfRangeException(nameof(size), "A chunk needs at least one item.");

            return ChunkIterator(source, size);
        }

        // Still exercise 1: the lazy part. A method with 'yield return' runs only while somebody
        // is pulling items out of it, which is why the argument checks live in Chunk above.
        private static IEnumerable<IReadOnlyList<T>> ChunkIterator<T>(IEnumerable<T> source, int size)
        {
            var chunk = new List<T>(size);

            foreach (var item in source)
            {
                chunk.Add(item);
                if (chunk.Count == size)
                {
                    yield return chunk;
                    chunk = new List<T>(size);
                }
            }

            if (chunk.Count > 0) yield return chunk;
        }
    }
}
