using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using M29.Operations.Solutions;
using M29.Operations.Support;
using Xunit;

// Run with:  make examples M=29     (Windows: .\course examples 29)
// The examples use the finished classes from the Solutions folder, so they always run.

namespace M29.Operations.Examples
{
    public class OperationsTour
    {
        private readonly ITestOutputHelper _output;

        public OperationsTour(ITestOutputHelper output)
        {
            _output = output;
        }

        [Fact]
        public async Task A_timer_does_not_wait_for_the_previous_run()
        {
            // The classic Framework service: a System.Threading.Timer that fires every 10 ms.
            // The work takes 80 ms. The timer does not care.
            var active = 0;
            var maxActive = 0;

            using (var timer = new Timer(_ =>
            {
                var now = Interlocked.Increment(ref active);
                InterlockedMax(ref maxActive, now);
                Thread.Sleep(80);
                Interlocked.Decrement(ref active);
            }, null, 0, 10))
            {
                for (var i = 0; i < 100 && Volatile.Read(ref maxActive) < 2; i++) await Task.Delay(50);
            }

            _output.WriteLine("timer: up to " + maxActive + " runs at the same time");
            Assert.True(maxActive >= 2);

            // Two runs at once means two threads reading the same due rows (module 26) and doing the work twice.
            // The loop of exercise 1 cannot overlap: it starts the next run only after the last one has returned.
            var stop = new CancellationTokenSource();
            var loopActive = 0;
            var loopMax = 0;
            var runs = 0;

            await WorkerLoop.RunAsync(async token =>
            {
                loopMax = Math.Max(loopMax, ++loopActive);
                await Task.Delay(5);
                loopActive--;
                if (++runs == 5) stop.Cancel();
            }, TimeSpan.FromMilliseconds(1), Task.Delay, error => { }, stop.Token);

            _output.WriteLine("loop:  " + loopMax + " run at a time");
            Assert.Equal(1, loopMax);
        }

        private static void InterlockedMax(ref int target, int value)
        {
            int seen;
            while ((seen = Volatile.Read(ref target)) < value)
            {
                Interlocked.CompareExchange(ref target, value, seen);
            }
        }

        [Fact]
        public async Task The_life_of_a_service_start_work_stop()
        {
            var log = new FakeLog();
            var polls = 0;
            var firstPoll = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            // This is all that the Windows service shell in Hosts/ does, without Windows.
            var runner = new ServiceRunner(stop => WorkerLoop.RunAsync(
                async token =>
                {
                    polls++;
                    log.Write("poll " + polls);
                    firstPoll.TrySetResult(true);
                    await Task.Delay(1, token);
                },
                TimeSpan.FromMilliseconds(5),
                Task.Delay,
                error => log.Write("ERROR " + error.Message),
                stop));

            runner.Start();                                                  // OnStart: returns at once
            await firstPoll.Task;
            Assert.True(runner.IsRunning);

            var clean = await runner.StopAsync(TimeSpan.FromSeconds(5));     // OnStop: cancel and wait

            _output.WriteLine(polls + " polls, stopped cleanly: " + clean);
            Assert.True(clean);
            Assert.False(runner.IsRunning);
            Assert.DoesNotContain(log.Lines, line => line.StartsWith("ERROR"));
        }

        [Fact]
        public async Task The_poller_of_module_26_is_just_the_work_of_the_loop()
        {
            // Module 26 ended with a poller: "run the workflows that are due". Module 29 gives it a home.
            // Here a queue of due work stands in for the workflow table.
            var due = new Queue<string>(new[] { "order 4711", "order 4712", "order 4713" });
            var done = new List<string>();
            var stop = new CancellationTokenSource();
            var delay = new FakeDelay();
            var databaseIsDown = true;
            var errors = new List<string>();

            Func<CancellationToken, Task> runDue = token =>
            {
                if (databaseIsDown)
                {
                    databaseIsDown = false;
                    throw new InvalidOperationException("SQL Server is restarting");
                }

                if (due.Count > 0) done.Add(due.Dequeue());
                else stop.Cancel();
                return Task.CompletedTask;
            };

            await WorkerLoop.RunAsync(runDue, TimeSpan.FromSeconds(5), delay.Wait, error => errors.Add(error.Message), stop.Token);

            _output.WriteLine("done: " + string.Join(", ", done) + "; errors survived: " + errors.Count);
            Assert.Equal(new[] { "order 4711", "order 4712", "order 4713" }, done);
            Assert.Equal(new[] { "SQL Server is restarting" }, errors);      // one bad poll, and the service is still alive

            // In production the line is:  token => poller.RunDueAsync(DateTime.UtcNow)
        }

        [Fact]
        public void One_program_four_places_to_configure_it()
        {
            var defaults = new Dictionary<string, string>
            {
                { "Poll:Seconds", "5" },
                { "Erp:Url", "http://localhost:8080" },
                { "Sql:Connection", "Server=(localdb)\\MSSQLLocalDB;Database=Mes;Integrated Security=true" },
            };

            // appsettings.json, or the appSettings section of App.config on Framework: what this plant needs.
            var file = new Dictionary<string, string>
            {
                { "Erp:Url", "https://erp.plant1.example" },
                { "Sql:Connection", "Server=sql01;Database=Mes;User Id=svc_mes;Password=secret:SqlPassword" },
            };

            // Environment variables set on the server: PLANT_Poll__Seconds=30. Prefix removed, "__" means ":".
            var environment = new Dictionary<string, string> { { "PLANT_Poll__Seconds", "30" }, { "PATH", "C:\\Windows" } }
                .Where(pair => pair.Key.StartsWith("PLANT_"))
                .ToDictionary(pair => pair.Key.Substring(6).Replace("__", ":"), pair => pair.Value);

            // The command line, for the one time you start it by hand: --Poll:Seconds=1
            var commandLine = new[] { "--Poll:Seconds=1" }
                .Select(argument => argument.TrimStart('-').Split(new[] { '=' }, 2))
                .ToDictionary(parts => parts[0], parts => parts[1]);

            var onTheServer = new LayeredSettings(defaults, file, environment);
            var startedByHand = new LayeredSettings(defaults, file, environment, commandLine);

            _output.WriteLine("on the server: every " + onTheServer.GetInt("Poll:Seconds", 5) + " s against " + onTheServer.GetRequired("Erp:Url"));
            Assert.Equal(30, onTheServer.GetInt("Poll:Seconds", 5));
            Assert.Equal(1, startedByHand.GetInt("Poll:Seconds", 5));
            Assert.Equal("https://erp.plant1.example", onTheServer.GetRequired("Erp:Url"));
        }

        [Fact]
        public void A_configuration_file_you_can_commit_and_a_log_you_can_share()
        {
            // The file contains a reference, not the password.
            var configured = "Server=sql01;Database=Mes;User Id=svc_mes;Password=secret:SqlPassword";
            var store = new FakeSecretStore().With("SqlPassword", "Tr0ub4dor&3");

            // At start-up: resolve each part, and build the real connection string in memory only.
            var real = string.Join(";", configured.Split(';').Select(part =>
            {
                var pair = part.Split(new[] { '=' }, 2);
                return pair[0] + "=" + Secrets.Resolve(pair[1], store);
            }));

            // Whatever is written to a log goes through Redact first.
            var logLine = "Connecting with " + Secrets.Redact(real);

            _output.WriteLine(logLine);
            Assert.EndsWith("Password=Tr0ub4dor&3", real);
            Assert.DoesNotContain("Tr0ub4dor", logLine);
            Assert.DoesNotContain("Tr0ub4dor", configured);
        }

        [Fact]
        public async Task One_request_three_programs_one_id_to_search_for()
        {
            var logs = new FakeLog();                                        // imagine three log files on three servers
            var spanIds = new Queue<string>(new[] { "1111111111111111", "2222222222222222", "3333333333333333" });

            // Program 3: the ERP adapter.
            Func<string, Task> erpAdapter = async header =>
            {
                TraceContext incoming;
                TraceContext.TryParse(header, out incoming);
                using (TraceScope.Begin(incoming.CreateChild(spanIds.Dequeue())))
                {
                    await Task.Yield();
                    logs.Write("erp-adapter " + TraceScope.Format("Booked 500 pieces"));
                }
            };

            // Program 2: the MES service. It reads the header, works, and passes a NEW header on.
            Func<string, Task> mesService = async header =>
            {
                TraceContext incoming;
                TraceContext.TryParse(header, out incoming);
                using (TraceScope.Begin(incoming.CreateChild(spanIds.Dequeue())))
                {
                    logs.Write("mes-service " + TraceScope.Format("Order 4711 finished"));
                    await erpAdapter(TraceScope.Current.ToHeader());
                    logs.Write("mes-service " + TraceScope.Format("ERP confirmed"));
                }
            };

            // Program 1: the web API. Nobody sent a header, so the trace starts here.
            var start = new TraceContext("4bf92f3577b34da6a3ce929d0e0e4736", spanIds.Dequeue(), null, true);
            using (TraceScope.Begin(start))
            {
                logs.Write("web-api     " + TraceScope.Format("POST /orders/4711/finish"));
                await mesService(TraceScope.Current.ToHeader());
            }

            logs.Write("web-api     " + TraceScope.Format("Some other request"));

            foreach (var line in logs.Lines) _output.WriteLine(line);

            // "What happened to that request?" is now one search across all log files.
            var story = logs.Lines.Where(line => line.Contains("trace=4bf92f3577b34da6a3ce929d0e0e4736")).ToList();
            Assert.Equal(4, story.Count);
            Assert.Contains("span=3333333333333333", story[2]);
        }

        [Fact]
        public async Task Running_is_not_the_same_as_working()
        {
            var bufferCount = 8120;

            var report = await HealthChecker.CheckAsync(new[]
            {
                new HealthCheck("sql", () => Task.FromResult(HealthResult.Healthy())),
                new HealthCheck("store-and-forward buffer", () => Task.FromResult(
                    bufferCount > 5000 ? HealthResult.Degraded(bufferCount + " samples waiting") : HealthResult.Healthy())),
                new HealthCheck("erp", () => { throw new TimeoutException("No answer from erp.plant1.example in 5 s"); }),
            });

            foreach (var entry in report.Entries) _output.WriteLine(entry.ToString());
            _output.WriteLine("overall: " + report.Status + " -> HTTP " + HealthChecker.ToHttpStatus(report.Status));

            // Windows shows this service as "Running" the whole time.
            Assert.Equal(HealthStatus.Unhealthy, report.Status);
            Assert.Equal(503, HealthChecker.ToHttpStatus(report.Status));
            Assert.Equal(HealthStatus.Degraded, report.Entries[1].Status);
        }
    }
}
