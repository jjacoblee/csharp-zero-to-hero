using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using M24.Resilience.Support;
using Xunit;

// Run with:  make examples M=24     (Windows: .\course examples 24)

namespace M24.Resilience.Examples
{
    public class ResilienceTour
    {
        private readonly ITestOutputHelper _output;

        public ResilienceTour(ITestOutputHelper output)
        {
            _output = output;
        }

        [Fact]
        public void Without_jitter_everybody_retries_in_the_same_second()
        {
            // 1000 clients lose their connection at the same moment (the server restarted).
            // Each retries after 1 s, 2 s, 4 s. How many requests hit the server in the busiest
            // tenth of a second?
            const int clients = 1000;
            var random = new Random(1);

            var plain = new Dictionary<int, int>();
            var jittered = new Dictionary<int, int>();
            for (var c = 0; c < clients; c++)
            {
                double tPlain = 0, tJitter = 0;
                foreach (var delay in new[] { 1.0, 2.0, 4.0 })
                {
                    tPlain += delay;
                    tJitter += delay * random.NextDouble();          // full jitter: anywhere between 0 and the delay
                    Count(plain, (int)(tPlain * 10));
                    Count(jittered, (int)(tJitter * 10));
                }
            }

            _output.WriteLine("busiest 100 ms without jitter: " + plain.Values.Max() + " requests");
            _output.WriteLine("busiest 100 ms with jitter:    " + jittered.Values.Max() + " requests");

            Assert.Equal(1000, plain.Values.Max());                  // a wave: all 1000 at once, three times
            Assert.True(jittered.Values.Max() < 400);                // spread out
        }

        [Fact]
        public void Retries_multiply_through_layers()
        {
            // The web app calls service A, which calls service B, which calls the database.
            // Each layer "sensibly" makes 3 attempts. The database is down.
            const int attemptsPerLayer = 3;
            var layers = new[] { "web app", "service A", "service B" };

            var databaseCalls = (int)Math.Pow(attemptsPerLayer, layers.Length);

            _output.WriteLine("one click on the web site = " + databaseCalls + " calls to a database that is already struggling");
            Assert.Equal(27, databaseCalls);

            // The cure: retry in ONE layer (usually the one closest to the failure), not in all.
        }

        [Fact]
        public void A_change_cannot_be_delivered_twice_a_fact_can()
        {
            // The same three messages, and the network delivers the second one twice.

            // Design 1: each message says how many parts were made SINCE THE LAST MESSAGE.
            var changes = new[] { 5, 7, 7, 8 };                      // "+7" arrived twice
            var fromChanges = changes.Sum();

            // Design 2: each message says what the counter SHOWS.
            var facts = new[] { 1005, 1012, 1012, 1020 };            // "1012" arrived twice
            var fromFacts = facts.Last() - 1000;

            _output.WriteLine("really produced: 20, from changes: " + fromChanges + ", from facts: " + fromFacts);
            Assert.Equal(27, fromChanges);                           // wrong, and nobody notices for weeks
            Assert.Equal(20, fromFacts);                             // right, without any duplicate detection
        }

        [Fact]
        public void Set_is_idempotent_add_is_not()
        {
            var stock = new Dictionary<string, int> { { "valve", 10 } };

            // "Add 5" twice: 20. Doing it again changed the result.
            stock["valve"] += 5;
            stock["valve"] += 5;
            Assert.Equal(20, stock["valve"]);

            // "Set to 15" twice: 15. Doing it again changed nothing. That is idempotent.
            stock["valve"] = 15;
            stock["valve"] = 15;
            Assert.Equal(15, stock["valve"]);

            // Same idea for collections: a set ignores what it already has, a list does not.
            var processed = new HashSet<string>();
            Assert.True(processed.Add("movement-881"));
            Assert.False(processed.Add("movement-881"));             // "seen it": the basis of every dedupe table
        }

        [Fact]
        public async Task A_linked_token_is_cancelled_by_whichever_comes_first()
        {
            var caller = new CancellationTokenSource();              // "the service is shutting down"

            using (var linked = CancellationTokenSource.CreateLinkedTokenSource(caller.Token))
            {
                linked.CancelAfter(TimeSpan.FromMilliseconds(30));   // "this attempt may take 30 ms"

                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Task.Delay(Timeout.Infinite, linked.Token));

                // Both arrive as the same exception type. To know WHICH one it was, ask the tokens:
                Assert.True(linked.IsCancellationRequested);
                Assert.False(caller.IsCancellationRequested);        // so: it was the timeout
            }
        }

        [Fact]
        public void Random_numbers_for_jitter_on_dotnet_framework()
        {
            // Modern .NET has Random.Shared, which is safe to use from many threads.
            // .NET Framework does not, and a single `new Random()` used from several threads
            // at once can break and return 0 forever. The classic fix is a lock:
            var random = new Random();
            var gate = new object();
            Func<double> next = () => { lock (gate) return random.NextDouble(); };

            var values = Enumerable.Range(0, 1000).AsParallel().Select(_ => next()).ToList();

            Assert.All(values, v => Assert.InRange(v, 0.0, 1.0));
            Assert.True(values.Distinct().Count() > 900);
        }

        [Fact]
        public void A_fingerprint_tells_whether_two_requests_are_the_same()
        {
            var a = Fingerprint.Of("{\"product\":\"Valve\",\"quantity\":3}");
            var b = Fingerprint.Of("{\"product\":\"Valve\",\"quantity\":3}");
            var c = Fingerprint.Of("{\"product\":\"Valve\",\"quantity\":300}");

            Assert.Equal(a, b);
            Assert.NotEqual(a, c);                                   // same idempotency key + different body = a client bug
        }

        private static void Count(Dictionary<int, int> buckets, int slot)
        {
            buckets.TryGetValue(slot, out var n);
            buckets[slot] = n + 1;
        }
    }
}
