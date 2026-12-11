using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using M22.NetFramework.Support;
using Xunit;

// Run with:  make examples M=22     (Windows: .\course examples 22)
// On Windows you see every example twice: under .NET Framework 4.8 and under .NET 10.

namespace M22.NetFramework.Examples
{
    public class FrameworkTour
    {
        private readonly ITestOutputHelper _output;

        // No primary constructors in C# 7.3: a field, a constructor, an assignment.
        public FrameworkTour(ITestOutputHelper output)
        {
            _output = output;
        }

        [Fact]
        public void Which_runtime_is_running_this()
        {
            // ".NET Framework 4.8.x" on the Framework run, ".NET 10.0.x" on the other.
            _output.WriteLine(RuntimeInformation.FrameworkDescription);

#if NETFRAMEWORK
            Assert.StartsWith(".NET Framework", RuntimeInformation.FrameworkDescription);
#else
            Assert.StartsWith(".NET ", RuntimeInformation.FrameworkDescription);
#endif
        }

        [Fact]
        public void CSharp_7_3_is_not_stone_age()
        {
            // All of this compiles as C# 7.3 and runs on .NET Framework:

            var numbers = new List<int> { 5, 3, 8 };                       // var, collection initializers
            var evens = numbers.Where(n => n % 2 == 0).ToList();           // LINQ and lambdas
            (int min, int max) = (numbers.Min(), numbers.Max());           // tuples and deconstruction (7.0)
            string text = null;
            var length = text?.Length ?? 0;                                // ?. and ?? (6.0)
            object boxed = 42;
            var description = boxed is int n2 ? $"int {n2}" : "other";     // pattern "is T x" (7.0), $"..." (6.0)
            int Square(int x) => x * x;                                    // local function (7.0), => body (6.0)
            var parsed = int.TryParse("12", out var twelve);               // out var (7.0)

            Assert.Equal(new[] { 8 }, evens);
            Assert.Equal((3, 8), (min, max));
            Assert.Equal(0, length);
            Assert.Equal("int 42", description);
            Assert.Equal(25, Square(5));
            Assert.True(parsed && twelve == 12);
            Assert.Equal("text", nameof(text));                            // nameof (6.0)

            // What is NOT there (each line would be a compile error in this project):
            //   public record Money(decimal Amount, string Currency);    C# 9   records
            //   string? name = null;                                     C# 8   nullable reference types
            //   var cost = item switch { Letter => 1m, _ => 2m };        C# 8   switch expressions
            //   using var file = File.OpenRead(path);                    C# 8   using declarations
            //   if (item is not null) ...                                C# 9   "not" patterns
            //   List<int> list = new();   int[] a = [1, 2, 3];           C# 9, 12
            //   namespace Shop;   global using System;                   C# 10
        }

        [Fact]
        public void ConfigurationManager_reads_the_config_file_as_strings()
        {
            var pageSize = ConfigurationManager.AppSettings["Shop:PageSize"];
            var missing = ConfigurationManager.AppSettings["No:Such:Key"];
            var connection = ConfigurationManager.ConnectionStrings["Shop"];

            Assert.Equal("25", pageSize);          // a string, always. Converting is your job
            Assert.Null(missing);                  // a missing key is null, not an error
            Assert.Equal("System.Data.SqlClient", connection.ProviderName);

#if NETFRAMEWORK
            // An API that exists only on .NET Framework. #if lets one file serve both runtimes.
            _output.WriteLine(AppDomain.CurrentDomain.SetupInformation.ConfigurationFile);
#endif
        }

        private static async Task<string> LoadAsync(bool captureContext)
        {
            // Task.Run: the waiting itself happens on the thread pool, like real I/O would.
            await Task.Run(() => Thread.Sleep(30)).ConfigureAwait(captureContext);
            return "loaded";
        }

        [Fact]
        public void The_classic_deadlock_and_its_two_cures()
        {
            using (var request = new RequestContext())
            {
                // 1. Blocking on a method that wants to come back to the blocked thread: DEADLOCK.
                var finished = request.TryRun(() => { var unused = LoadAsync(captureContext: true).Result; }, TimeSpan.FromMilliseconds(500));
                Assert.False(finished);
            }

            using (var request = new RequestContext())
            {
                // 2. Cure for LIBRARY code: ConfigureAwait(false) finishes on any free thread.
                string result = null;
                var finished = request.TryRun(() => result = LoadAsync(captureContext: false).Result, TimeSpan.FromSeconds(3));
                Assert.True(finished);
                Assert.Equal("loaded", result);
            }

            using (var request = new RequestContext())
            {
                // 3. Cure for APPLICATION code: do not block at all. "async all the way".
                var done = new ManualResetEventSlim();
                string result = null;
                var continuedOn = 0;
                request.Post(async _ =>
                {
                    result = await LoadAsync(captureContext: true);        // the request thread is FREE while waiting
                    continuedOn = Thread.CurrentThread.ManagedThreadId;    // ...and the method continues on it
                    done.Set();
                }, null);

                Assert.True(done.Wait(TimeSpan.FromSeconds(3)));
                Assert.Equal("loaded", result);
                Assert.Equal(request.ThreadId, continuedOn);
            }
        }

        [Fact]
        public void Without_a_synchronization_context_blocking_does_not_deadlock()
        {
            // A console app, a test runner thread, and ALL of ASP.NET Core have no such context.
            // Blocking there is "only" a waste of a thread. That is why the same code can work in a
            // unit test and hang in the old web application.
            var result = Task.Run(() => LoadAsync(captureContext: true).Result).Result;

            Assert.Equal("loaded", result);
        }
    }
}
