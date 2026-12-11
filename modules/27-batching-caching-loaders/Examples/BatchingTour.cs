using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using M27.Batching.Support;
using Xunit;

// Run with:  make examples M=27     (Windows: .\course examples 27)

namespace M27.Batching.Examples
{
    public class BatchingTour
    {
        private readonly ITestOutputHelper _output;

        public BatchingTour(ITestOutputHelper output)
        {
            _output = output;
        }

        [Fact]
        public async Task N_plus_one_the_most_common_performance_bug_there_is()
        {
            // 40 order lines. Each needs its product's name. The natural code asks inside the loop.
            var table = new FakeProductTable(Enumerable.Range(1, 50));
            var productIds = Enumerable.Range(0, 40).Select(line => 1 + line % 5).ToList();

            foreach (var id in productIds)
            {
                await table.GetByIdAsync(id);
            }

            var oneByOne = table.RoundTrips;                                   // 40. On a plant network at 5 ms each: 200 ms.

            // The same information in one question: "give me these five".
            var products = await table.GetByIdsAsync(productIds.Distinct().ToList());
            var batched = table.RoundTrips - oneByOne;

            _output.WriteLine("one by one: " + oneByOne + " round trips, as a batch: " + batched);
            Assert.Equal(40, oneByOne);
            Assert.Equal(1, batched);
            Assert.Equal(5, products.Count);
        }

        [Fact]
        public void Chunk_is_built_in_on_modern_dotnet_only()
        {
            var numbers = Enumerable.Range(1, 8);

#if NET6_0_OR_GREATER
            // Since .NET 6 this is part of LINQ. It returns arrays.
            var chunks = numbers.Chunk(3).Select(chunk => chunk.Length).ToArray();
#else
            // .NET Framework has no Enumerable.Chunk. A common stand-in, fine for small lists
            // (it walks the source once per chunk and is not lazy). Exercise 1 is the real thing.
            var list = numbers.ToList();
            var chunks = Enumerable.Range(0, (list.Count + 2) / 3).Select(i => list.Skip(i * 3).Take(3).Count()).ToArray();
#endif

            Assert.Equal(new[] { 3, 3, 2 }, chunks);
        }

        [Fact]
        public async Task Reading_everything_at_once_or_a_page_at_a_time()
        {
            var table = new FakeProductTable(Enumerable.Range(1, 10000));

            // All at once: simple, and the whole table sits in memory. Fine for 10,000 products.
            // Not fine for a year of sensor readings.
            var everything = await table.GetPageAfterAsync(0, int.MaxValue);
            var peakAllAtOnce = everything.Count;

            // A page at a time: the most you ever hold is one page.
            var peakPaged = 0;
            var lastId = 0;
            while (true)
            {
                var page = await table.GetPageAfterAsync(lastId, 500);
                if (page.Count == 0) break;
                peakPaged = Math.Max(peakPaged, page.Count);
                lastId = page[page.Count - 1].Id;
            }

            _output.WriteLine("rows in memory at the worst moment: " + peakAllAtOnce + " against " + peakPaged);
            Assert.Equal(10000, peakAllAtOnce);
            Assert.Equal(500, peakPaged);
        }

        [Fact]
        public async Task Offset_paging_skips_a_row_when_the_data_moves()
        {
            // Page 1 by OFFSET, then someone deletes a row from page 1, then page 2 by OFFSET.
            var table = new FakeProductTable(Enumerable.Range(1, 20));
            var seen = new List<int>();

            seen.AddRange((await table.GetPageByOffsetAsync(0, 10)).Select(product => product.Id));    // 1..10
            table.Delete(3);
            seen.AddRange((await table.GetPageByOffsetAsync(10, 10)).Select(product => product.Id));   // "skip 10" now starts at id 12

            // Product 11 moved up into position 10 and was never returned. No error, no warning.
            Assert.DoesNotContain(11, seen);

            // Keyset paging asks "what comes after id 10?" and cannot be fooled this way.
            var afterTen = await table.GetPageAfterAsync(10, 10);
            Assert.Equal(11, afterTen[0].Id);
        }

        [Fact]
        public void A_cache_that_never_forgets_serves_yesterdays_truth()
        {
            // The simplest cache is a dictionary. It is also a copy of data that somebody else
            // owns (module 25), and nothing tells it when the owner changes its mind.
            var priceInErp = 10.00m;
            var cache = new Dictionary<string, decimal>();

            Func<string, decimal> getPrice = sku =>
            {
                decimal cached;
                if (cache.TryGetValue(sku, out cached)) return cached;
                cache[sku] = priceInErp;
                return priceInErp;
            };

            Assert.Equal(10.00m, getPrice("valve"));
            priceInErp = 12.50m;                                              // the price list changes

            Assert.Equal(10.00m, getPrice("valve"));                          // and this service will say 10.00 until it is restarted

            // Every cache needs an answer to "how does an old value leave?": after a time, when
            // told, or both. Exercises 5 and 6.
            cache.Remove("valve");
            Assert.Equal(12.50m, getPrice("valve"));
        }

        [Fact]
        public async Task Fifty_callers_and_an_empty_cache_a_stampede()
        {
            // The cache entry has just expired. Fifty requests arrive in the same instant. Each
            // one looks, finds nothing, and goes to load. The slow system behind the cache gets
            // fifty identical queries at the moment it can least afford them.
            var loads = 0;
            var gate = new SemaphoreSlim(0);
            Func<Task<string>> slowLoad = async () =>
            {
                Interlocked.Increment(ref loads);
                await gate.WaitAsync();
                return "recipe";
            };

            var naive = new ConcurrentDictionary<string, string>();
            var callers = Enumerable.Range(0, 50).Select(async _ =>
            {
                string value;
                if (naive.TryGetValue("recipe-7", out value)) return value;
                value = await slowLoad();
                naive["recipe-7"] = value;
                return value;
            }).ToList();
            gate.Release(50);
            await Task.WhenAll(callers);
            Assert.Equal(50, loads);

            // The cure from module 16, exercise 3: cache the TASK, not the value. The first caller
            // starts the load, and everyone else awaits that same task.
            loads = 0;
            var shared = new ConcurrentDictionary<string, Lazy<Task<string>>>();
            var polite = Enumerable.Range(0, 50)
                .Select(_ => shared.GetOrAdd("recipe-7", key => new Lazy<Task<string>>(slowLoad)).Value)
                .ToList();
            gate.Release(50);
            await Task.WhenAll(polite);

            _output.WriteLine("loads with 50 simultaneous callers: 50 without protection, " + loads + " with it");
            Assert.Equal(1, loads);
        }

        [Fact]
        public async Task A_batch_can_be_too_big_so_batches_get_chunked()
        {
            // "WHERE Id IN (@p0, @p1, ...)" is one round trip, but SQL Server accepts at most
            // 2,100 parameters in one command. 5,000 ids in one IN list is an error at run time.
            // So the key list is cut into chunks: batching and chunking are two halves of one tool.
            var table = new FakeProductTable(Enumerable.Range(1, 6000));
            var wanted = Enumerable.Range(1, 5000).ToList();
            var found = new Dictionary<int, Product>();

            for (var start = 0; start < wanted.Count; start += 2000)
            {
                var chunk = wanted.Skip(start).Take(2000).ToList();
                foreach (var pair in await table.GetByIdsAsync(chunk)) found[pair.Key] = pair.Value;
            }

            Assert.Equal(5000, found.Count);
            Assert.Equal(3, table.RoundTrips);                                // not 1 (impossible), and not 5,000
            Assert.Equal(new[] { 2000, 2000, 1000 }, table.BatchCalls.Select(call => call.Count).ToArray());
        }
    }
}
