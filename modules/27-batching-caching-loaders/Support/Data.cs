using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace M27.Batching.Support
{
    public sealed class Product
    {
        public Product(int id, string name, decimal price)
        {
            Id = id;
            Name = name;
            Price = price;
        }

        public int Id { get; }

        public string Name { get; }

        public decimal Price { get; }

        public override string ToString()
        {
            return "#" + Id + " " + Name;
        }
    }

    /// <summary>One measurement from a machine.</summary>
    public sealed class Reading
    {
        public Reading(string machineId, double value)
        {
            MachineId = machineId;
            Value = value;
        }

        public string MachineId { get; }

        public double Value { get; }
    }

    /// <summary>
    /// The target refused a batch because of the DATA in it (a value too long, a broken
    /// reference). Sending the same batch again will fail again. Compare module 24: this is a
    /// permanent failure, not a transient one.
    /// </summary>
    public sealed class BatchRejectedException : Exception
    {
        public BatchRejectedException(string message)
            : base(message)
        {
        }
    }

    /// <summary>The outcome of a bulk load: how many rows went in, and which ones were refused.</summary>
    public sealed class LoadReport<T>
    {
        public LoadReport(int written, IReadOnlyList<T> rejected)
        {
            Written = written;
            Rejected = rejected;
        }

        public int Written { get; }

        /// <summary>The rows the target refused, in their original order.</summary>
        public IReadOnlyList<T> Rejected { get; }
    }

    /// <summary>Where a value that a cache handed out came from.</summary>
    public enum CacheSource
    {
        /// <summary>It was in the cache and still fresh. Nothing was loaded.</summary>
        Cache,

        /// <summary>It was loaded just now.</summary>
        Loaded,

        /// <summary>Loading failed. This is the last value that is known, and it is old.</summary>
        Stale,
    }

    /// <summary>A value from a cache, with where it came from and how old it is.</summary>
    public sealed class Cached<T>
    {
        public Cached(T value, CacheSource source, DateTime loadedAt)
        {
            Value = value;
            Source = source;
            LoadedAt = loadedAt;
        }

        public T Value { get; }

        public CacheSource Source { get; }

        /// <summary>When this value was read from its owner. Show it to the user when Source is Stale.</summary>
        public DateTime LoadedAt { get; }
    }

    /// <summary>
    /// Stands in for a Products table on a server that is a network round trip away. It counts
    /// the round trips, because in this module they are what you are trying to save.
    /// </summary>
    public sealed class FakeProductTable
    {
        private readonly SortedDictionary<int, Product> _rows = new SortedDictionary<int, Product>();

        public FakeProductTable(IEnumerable<int> ids)
        {
            foreach (var id in ids) _rows.Add(id, new Product(id, "product " + id, id * 1.5m));
            BatchCalls = new List<IReadOnlyList<int>>();
        }

        /// <summary>How many queries have been sent, of any kind.</summary>
        public int RoundTrips { get; private set; }

        /// <summary>The key lists of all GetByIdsAsync calls, in order.</summary>
        public List<IReadOnlyList<int>> BatchCalls { get; }

        /// <summary>Test hook: every query throws while this is true ("the server is down").</summary>
        public bool IsDown { get; set; }

        public int Count
        {
            get { return _rows.Count; }
        }

        /// <summary>SELECT ... WHERE Id = @id. Returns null when there is no such row.</summary>
        public Task<Product> GetByIdAsync(int id)
        {
            CountRoundTrip();
            if (IsDown) return Failed<Product>();

            Product product;
            return Task.FromResult(_rows.TryGetValue(id, out product) ? product : null);
        }

        /// <summary>SELECT ... WHERE Id IN (...). One round trip for many rows. Unknown ids are simply missing from the result.</summary>
        public Task<IDictionary<int, Product>> GetByIdsAsync(IReadOnlyList<int> ids)
        {
            CountRoundTrip();
            BatchCalls.Add(ids.ToList());
            if (IsDown) return Failed<IDictionary<int, Product>>();

            IDictionary<int, Product> found = new Dictionary<int, Product>();
            foreach (var id in ids)
            {
                Product product;
                if (_rows.TryGetValue(id, out product)) found[id] = product;
            }

            return Task.FromResult(found);
        }

        /// <summary>SELECT TOP (@pageSize) ... WHERE Id > @afterId ORDER BY Id. Keyset paging.</summary>
        public Task<IReadOnlyList<Product>> GetPageAfterAsync(int afterId, int pageSize)
        {
            CountRoundTrip();
            if (IsDown) return Failed<IReadOnlyList<Product>>();

            IReadOnlyList<Product> page = _rows.Values.Where(product => product.Id > afterId).Take(pageSize).ToList();
            return Task.FromResult(page);
        }

        /// <summary>SELECT ... ORDER BY Id OFFSET @skip ROWS FETCH NEXT @pageSize ROWS ONLY. Offset paging, for the examples.</summary>
        public Task<IReadOnlyList<Product>> GetPageByOffsetAsync(int skip, int pageSize)
        {
            CountRoundTrip();
            IReadOnlyList<Product> page = _rows.Values.Skip(skip).Take(pageSize).ToList();
            return Task.FromResult(page);
        }

        public void Delete(int id)
        {
            _rows.Remove(id);
        }

        public void Insert(int id)
        {
            _rows.Add(id, new Product(id, "product " + id, id * 1.5m));
        }

        private void CountRoundTrip()
        {
            RoundTrips++;
            if (RoundTrips > 10000) throw new InvalidOperationException("10,000 queries: this looks like a loop that never ends.");
        }

        private static Task<T> Failed<T>()
        {
            var source = new TaskCompletionSource<T>();
            source.SetException(new TimeoutException("The database did not answer."));
            return source.Task;
        }
    }
}
