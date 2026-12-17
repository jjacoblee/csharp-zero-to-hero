using System.Collections;
using System.Collections.Generic;

namespace M36.AdvancedTsql.Support
{
    /// <summary>
    /// A sequence that counts how often it is read from the start. Stands in for rows coming from
    /// another system: reading them again is another round trip, or another pass over a file.
    /// </summary>
    public sealed class CountingSequence<T> : IEnumerable<T>
    {
        private readonly IReadOnlyList<T> _items;

        public CountingSequence(IReadOnlyList<T> items)
        {
            _items = items;
        }

        /// <summary>How many times a foreach (or LINQ) started reading this sequence.</summary>
        public int Enumerations { get; private set; }

        public IEnumerator<T> GetEnumerator()
        {
            Enumerations++;
            return _items.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
