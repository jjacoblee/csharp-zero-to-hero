using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using M29.Operations.Support;
using Xunit;
#if USE_SOLUTIONS
using M29.Operations.Solutions;
#else
using M29.Operations.Exercises;
#endif

namespace M29.Operations.Tests
{
    internal static class Wait
    {
        public static async Task Soon(Task task)
        {
            var first = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(5)));
            Assert.True(first == task, "The call did not finish within 5 seconds.");
            await task;
        }

        public static async Task<T> Soon<T>(Task<T> task)
        {
            var first = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(5)));
            Assert.True(first == task, "The call did not finish within 5 seconds.");
            return await task;
        }
    }

    public class Ex1_WorkerLoopTests
    {
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

        [Fact]
        public async Task Ex1_The_work_runs_again_and_again_until_stopped()
        {
            var stop = new CancellationTokenSource();
            var delay = new FakeDelay();
            var runs = 0;

            await Wait.Soon(WorkerLoop.RunAsync(token =>
            {
                runs++;
                if (runs == 4) stop.Cancel();
                return Task.CompletedTask;
            }, Interval, delay.Wait, error => { }, stop.Token));

            Assert.Equal(4, runs);
        }

        [Fact]
        public async Task Ex1_It_waits_for_the_interval_between_runs()
        {
            var stop = new CancellationTokenSource();
            var delay = new FakeDelay();
            var runs = 0;

            await Wait.Soon(WorkerLoop.RunAsync(token =>
            {
                runs++;
                if (runs == 3) stop.Cancel();
                return Task.CompletedTask;
            }, Interval, delay.Wait, error => { }, stop.Token));

            Assert.True(delay.Requested.Count >= 2, "Expected a wait after each run.");
            Assert.All(delay.Requested, time => Assert.Equal(Interval, time));
        }

        [Fact]
        public async Task Ex1_A_stop_that_was_requested_before_the_start_runs_nothing()
        {
            var stop = new CancellationTokenSource();
            stop.Cancel();
            var runs = 0;

            await Wait.Soon(WorkerLoop.RunAsync(token =>
            {
                runs++;
                return Task.CompletedTask;
            }, Interval, new FakeDelay().Wait, error => { }, stop.Token));

            Assert.Equal(0, runs);
        }

        [Fact]
        public async Task Ex1_One_failed_run_is_reported_and_the_loop_goes_on()
        {
            var stop = new CancellationTokenSource();
            var errors = new List<Exception>();
            var runs = 0;

            await Wait.Soon(WorkerLoop.RunAsync(token =>
            {
                runs++;
                if (runs == 2) throw new InvalidOperationException("The database is restarting.");
                if (runs == 5) stop.Cancel();
                return Task.CompletedTask;
            }, Interval, new FakeDelay().Wait, errors.Add, stop.Token));

            Assert.Equal(5, runs);
            var error = Assert.Single(errors);
            Assert.Equal("The database is restarting.", error.Message);
        }

        [Fact]
        public async Task Ex1_It_still_waits_after_a_failed_run()
        {
            // Without the pause, a database that is down is asked thousands of times a second.
            var stop = new CancellationTokenSource();
            var delay = new FakeDelay();
            var runs = 0;

            await Wait.Soon(WorkerLoop.RunAsync(token =>
            {
                runs++;
                if (runs == 3) stop.Cancel();
                throw new InvalidOperationException("down");
            }, Interval, delay.Wait, error => { }, stop.Token));

            Assert.Equal(3, runs);
            Assert.True(delay.Requested.Count >= 2, "Expected a wait after each failed run.");
        }

        [Fact]
        public async Task Ex1_The_work_is_given_the_stop_token()
        {
            var stop = new CancellationTokenSource();
            var seen = CancellationToken.None;

            await Wait.Soon(WorkerLoop.RunAsync(token =>
            {
                seen = token;
                stop.Cancel();
                return Task.CompletedTask;
            }, Interval, new FakeDelay().Wait, error => { }, stop.Token));

            Assert.Equal(stop.Token, seen);
        }

        [Fact]
        public async Task Ex1_Work_that_is_cancelled_by_the_stop_is_not_an_error()
        {
            var stop = new CancellationTokenSource();
            var errors = new List<Exception>();

            await Wait.Soon(WorkerLoop.RunAsync(token =>
            {
                stop.Cancel();
                token.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            }, Interval, new FakeDelay().Wait, errors.Add, stop.Token));

            Assert.Empty(errors);
        }

        [Fact]
        public async Task Ex1_A_timeout_inside_the_work_is_an_error_and_not_a_stop()
        {
            // OperationCanceledException also comes from a per-call timeout (module 24). Nobody asked to stop.
            var stop = new CancellationTokenSource();
            var errors = new List<Exception>();
            var runs = 0;

            await Wait.Soon(WorkerLoop.RunAsync(token =>
            {
                runs++;
                if (runs == 1) throw new OperationCanceledException("The ERP did not answer in 10 seconds.");
                stop.Cancel();
                return Task.CompletedTask;
            }, Interval, new FakeDelay().Wait, errors.Add, stop.Token));

            Assert.Equal(2, runs);
            Assert.IsType<OperationCanceledException>(Assert.Single(errors));
        }

        [Fact]
        public async Task Ex1_A_stop_during_the_wait_ends_the_loop_without_an_exception()
        {
            var stop = new CancellationTokenSource();
            var runs = 0;

            Func<TimeSpan, CancellationToken, Task> delay = async (time, token) =>
            {
                await Task.Yield();
                stop.Cancel();
                token.ThrowIfCancellationRequested();
            };

            await Wait.Soon(WorkerLoop.RunAsync(token =>
            {
                runs++;
                if (runs > 100) throw new InvalidOperationException("The loop does not come to an end.");
                return Task.CompletedTask;
            }, Interval, delay, error => { }, stop.Token));

            Assert.Equal(1, runs);
        }

        [Fact]
        public async Task Ex1_Runs_never_overlap()
        {
            var stop = new CancellationTokenSource();
            var active = 0;
            var maxActive = 0;
            var runs = 0;

            await Wait.Soon(WorkerLoop.RunAsync(async token =>
            {
                active++;
                maxActive = Math.Max(maxActive, active);
                await Task.Yield();
                active--;
                if (++runs == 5) stop.Cancel();
            }, Interval, new FakeDelay().Wait, error => { }, stop.Token));

            Assert.Equal(1, maxActive);
        }
    }

    public class Ex2_ServiceRunnerTests
    {
        private static Task UntilStopped(CancellationToken token)
        {
            var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            token.Register(() => done.TrySetResult(true));
            return done.Task;
        }

        [Fact]
        public async Task Ex2_Start_runs_the_work()
        {
            var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var runner = new ServiceRunner(token =>
            {
                started.TrySetResult(true);
                return UntilStopped(token);
            });

            runner.Start();

            Assert.True(await Wait.Soon(started.Task));
            Assert.True(runner.IsRunning);
            await Wait.Soon(runner.StopAsync(TimeSpan.FromSeconds(5)));
        }

        [Fact]
        public async Task Ex2_Start_returns_at_once_even_when_the_work_blocks()
        {
            // Work that does not give the thread back. Called directly, Start would sit here for two seconds.
            var runner = new ServiceRunner(token =>
            {
                token.WaitHandle.WaitOne(TimeSpan.FromSeconds(2));
                return Task.CompletedTask;
            });
            var watch = Stopwatch.StartNew();

            runner.Start();

            Assert.True(watch.ElapsedMilliseconds < 1000, "Start took " + watch.ElapsedMilliseconds + " ms. It must not run the work itself.");
            await Wait.Soon(runner.StopAsync(TimeSpan.FromSeconds(5)));
        }

        [Fact]
        public async Task Ex2_Starting_twice_is_refused()
        {
            var runner = new ServiceRunner(UntilStopped);
            runner.Start();

            Assert.Throws<InvalidOperationException>(() => runner.Start());

            await Wait.Soon(runner.StopAsync(TimeSpan.FromSeconds(5)));
        }

        [Fact]
        public async Task Ex2_Stop_cancels_the_token_and_waits_for_the_work()
        {
            var cleanedUp = false;
            var runner = new ServiceRunner(async token =>
            {
                await UntilStopped(token);
                await Task.Delay(50);                                        // finishing the row it was working on
                cleanedUp = true;
            });
            runner.Start();

            var clean = await Wait.Soon(runner.StopAsync(TimeSpan.FromSeconds(5)));

            Assert.True(clean);
            Assert.True(cleanedUp, "Stop returned before the work had finished.");
            Assert.False(runner.IsRunning);
        }

        [Fact]
        public async Task Ex2_Stop_gives_up_after_the_timeout_and_says_so()
        {
            var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var runner = new ServiceRunner(token => release.Task);          // ignores the token completely
            runner.Start();

            try
            {
                var clean = await Wait.Soon(runner.StopAsync(TimeSpan.FromMilliseconds(100)));

                Assert.False(clean);
            }
            finally
            {
                release.TrySetResult(true);
            }
        }

        [Fact]
        public async Task Ex2_Stop_without_start_is_harmless()
        {
            var runner = new ServiceRunner(UntilStopped);

            Assert.True(await Wait.Soon(runner.StopAsync(TimeSpan.FromSeconds(5))));
        }

        [Fact]
        public async Task Ex2_Work_that_ends_with_an_error_does_not_make_Stop_throw()
        {
            var runner = new ServiceRunner(async token =>
            {
                await UntilStopped(token);
                throw new InvalidOperationException("Failed while shutting down.");
            });
            runner.Start();

            var clean = await Wait.Soon(runner.StopAsync(TimeSpan.FromSeconds(5)));

            Assert.True(clean);
        }

        [Fact]
        public async Task Ex2_Work_that_ends_by_cancellation_does_not_make_Stop_throw()
        {
            var runner = new ServiceRunner(token => Task.Delay(Timeout.Infinite, token));
            runner.Start();

            Assert.True(await Wait.Soon(runner.StopAsync(TimeSpan.FromSeconds(5))));
        }

        [Fact]
        public async Task Ex2_Runner_and_loop_together_stop_cleanly()
        {
            var runs = 0;
            var firstRun = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var runner = new ServiceRunner(stop => WorkerLoop.RunAsync(token =>
            {
                Interlocked.Increment(ref runs);
                firstRun.TrySetResult(true);
                return Task.CompletedTask;
            }, TimeSpan.FromMilliseconds(5), Task.Delay, error => { }, stop));

            runner.Start();
            await Wait.Soon(firstRun.Task);
            var clean = await Wait.Soon(runner.StopAsync(TimeSpan.FromSeconds(5)));

            Assert.True(clean);
            Assert.True(runs >= 1);
        }
    }

    public class Ex3_LayeredSettingsTests
    {
        private static Dictionary<string, string> Layer(params string[] pairs)
        {
            var layer = new Dictionary<string, string>();
            for (var i = 0; i < pairs.Length; i += 2) layer[pairs[i]] = pairs[i + 1];
            return layer;
        }

        [Fact]
        public void Ex3_A_value_from_the_only_layer_is_found()
        {
            var settings = new LayeredSettings(Layer("Poll:Seconds", "5"));

            string value;
            Assert.True(settings.TryGet("Poll:Seconds", out value));
            Assert.Equal("5", value);
        }

        [Fact]
        public void Ex3_A_missing_key_gives_false_and_null()
        {
            var settings = new LayeredSettings(Layer("Poll:Seconds", "5"));

            string value;
            Assert.False(settings.TryGet("Erp:Url", out value));
            Assert.Null(value);
        }

        [Fact]
        public void Ex3_A_later_layer_overrides_an_earlier_one()
        {
            var defaults = Layer("Poll:Seconds", "5", "Erp:Url", "http://localhost:8080");
            var file = Layer("Erp:Url", "https://erp.plant1.example");
            var environment = Layer("Poll:Seconds", "30");
            var settings = new LayeredSettings(defaults, file, environment);

            string url, seconds;
            settings.TryGet("Erp:Url", out url);
            settings.TryGet("Poll:Seconds", out seconds);

            Assert.Equal("https://erp.plant1.example", url);
            Assert.Equal("30", seconds);
        }

        [Fact]
        public void Ex3_The_last_layer_wins_over_all_others()
        {
            var settings = new LayeredSettings(Layer("Mode", "a"), Layer("Mode", "b"), Layer("Mode", "c"));

            string value;
            settings.TryGet("Mode", out value);

            Assert.Equal("c", value);
        }

        [Fact]
        public void Ex3_Layers_are_merged_key_by_key()
        {
            var settings = new LayeredSettings(Layer("A", "1", "B", "2"), Layer("B", "20", "C", "30"));

            string a, b, c;
            settings.TryGet("A", out a);
            settings.TryGet("B", out b);
            settings.TryGet("C", out c);

            Assert.Equal(new[] { "1", "20", "30" }, new[] { a, b, c });
        }

        [Fact]
        public void Ex3_Keys_are_not_case_sensitive()
        {
            var settings = new LayeredSettings(Layer("Erp:Url", "one"), Layer("ERP:URL", "two"));

            string value;
            Assert.True(settings.TryGet("erp:url", out value));
            Assert.Equal("two", value);
        }

        [Fact]
        public void Ex3_No_layers_at_all_finds_nothing()
        {
            string value;
            Assert.False(new LayeredSettings().TryGet("Anything", out value));
        }

        [Fact]
        public void Ex3_A_required_setting_is_returned_when_present()
        {
            var settings = new LayeredSettings(Layer("Erp:Url", "https://erp.plant1.example"));

            Assert.Equal("https://erp.plant1.example", settings.GetRequired("Erp:Url"));
        }

        [Fact]
        public void Ex3_A_missing_required_setting_fails_and_names_the_key()
        {
            var settings = new LayeredSettings(Layer("Poll:Seconds", "5"));

            var error = Assert.Throws<ConfigurationException>(() => settings.GetRequired("Erp:Url"));

            Assert.Contains("Erp:Url", error.Message);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Ex3_An_empty_required_setting_counts_as_missing(string empty)
        {
            var settings = new LayeredSettings(Layer("Erp:Url", empty));

            Assert.Throws<ConfigurationException>(() => settings.GetRequired("Erp:Url"));
        }

        [Fact]
        public void Ex3_A_number_is_read_as_a_number()
        {
            var settings = new LayeredSettings(Layer("Poll:Seconds", "30"));

            Assert.Equal(30, settings.GetInt("Poll:Seconds", 5));
        }

        [Fact]
        public void Ex3_A_missing_number_gives_the_default()
        {
            Assert.Equal(5, new LayeredSettings().GetInt("Poll:Seconds", 5));
        }

        [Theory]
        [InlineData("thirty")]
        [InlineData("30s")]
        [InlineData("3.5")]
        [InlineData("")]
        public void Ex3_A_value_that_is_not_a_whole_number_fails_loudly(string bad)
        {
            var settings = new LayeredSettings(Layer("Poll:Seconds", bad));

            var error = Assert.Throws<ConfigurationException>(() => settings.GetInt("Poll:Seconds", 5));

            Assert.Contains("Poll:Seconds", error.Message);
            Assert.Contains("'" + bad + "'", error.Message);
        }

        [Fact]
        public void Ex3_A_negative_number_is_a_number()
        {
            var settings = new LayeredSettings(Layer("Offset", "-2"));

            Assert.Equal(-2, settings.GetInt("Offset", 0));
        }
    }

    public class Ex4_SecretsTests
    {
        [Fact]
        public void Ex4_An_ordinary_value_is_returned_unchanged()
        {
            var store = new FakeSecretStore();

            Assert.Equal("https://erp.plant1.example", Secrets.Resolve("https://erp.plant1.example", store));
            Assert.Equal(0, store.Lookups);
        }

        [Fact]
        public void Ex4_A_reference_is_replaced_by_the_secret()
        {
            var store = new FakeSecretStore().With("ErpPassword", "s3cr3t!");

            Assert.Equal("s3cr3t!", Secrets.Resolve("secret:ErpPassword", store));
        }

        [Fact]
        public void Ex4_A_reference_to_an_unknown_secret_fails_and_names_it()
        {
            var store = new FakeSecretStore().With("ErpPassword", "s3cr3t!");

            var error = Assert.Throws<SecretNotFoundException>(() => Secrets.Resolve("secret:MesPassword", store));

            Assert.Equal("MesPassword", error.Name);
        }

        [Fact]
        public void Ex4_Null_stays_null()
        {
            Assert.Null(Secrets.Resolve(null, new FakeSecretStore()));
        }

        [Fact]
        public void Ex4_The_prefix_must_be_at_the_start_and_in_lower_case()
        {
            var store = new FakeSecretStore().With("X", "value");

            Assert.Equal("my secret:X", Secrets.Resolve("my secret:X", store));
            Assert.Equal("Secret:X", Secrets.Resolve("Secret:X", store));
            Assert.Equal(0, store.Lookups);
        }

        [Fact]
        public void Ex4_A_password_in_a_connection_string_is_masked()
        {
            var safe = Secrets.Redact("Server=sql01;Database=Mes;User Id=svc_mes;Password=s3cr3t!");

            Assert.Equal("Server=sql01;Database=Mes;User Id=svc_mes;Password=***", safe);
        }

        [Theory]
        [InlineData("Server=sql01;Pwd=abc", "Server=sql01;Pwd=***")]
        [InlineData("Server=sql01;PASSWORD=abc;Database=Mes", "Server=sql01;PASSWORD=***;Database=Mes")]
        [InlineData("Endpoint=sb://bus.example/;SharedAccessKey=abc123", "Endpoint=sb://bus.example/;SharedAccessKey=***")]
        [InlineData("Url=https://api.example;ApiKey=k-123;AccountKey=zzz", "Url=https://api.example;ApiKey=***;AccountKey=***")]
        public void Ex4_Every_sensitive_key_is_masked_whatever_its_case(string input, string expected)
        {
            Assert.Equal(expected, Secrets.Redact(input));
        }

        [Fact]
        public void Ex4_Spaces_around_the_key_do_not_hide_it()
        {
            Assert.Equal("Server=sql01; Password =***", Secrets.Redact("Server=sql01; Password =abc"));
        }

        [Fact]
        public void Ex4_A_string_without_secrets_is_unchanged()
        {
            var text = "Server=sql01;Database=Mes;Integrated Security=true";

            Assert.Equal(text, Secrets.Redact(text));
        }

        [Fact]
        public void Ex4_A_password_that_contains_an_equals_sign_is_masked_completely()
        {
            Assert.Equal("Server=sql01;Password=***", Secrets.Redact("Server=sql01;Password=a=b=c"));
        }

        [Fact]
        public void Ex4_Parts_without_an_equals_sign_and_a_trailing_semicolon_survive()
        {
            Assert.Equal("Server=sql01;odd;Password=***;", Secrets.Redact("Server=sql01;odd;Password=abc;"));
        }

        [Fact]
        public void Ex4_Redacting_null_gives_null()
        {
            Assert.Null(Secrets.Redact(null));
        }

        [Fact]
        public void Ex4_The_secret_never_appears_in_the_result()
        {
            var store = new FakeSecretStore().With("SqlPassword", "Tr0ub4dor&3");
            var connection = "Server=sql01;User Id=svc;Password=" + Secrets.Resolve("secret:SqlPassword", store);

            Assert.DoesNotContain("Tr0ub4dor&3", Secrets.Redact(connection));
        }
    }

    public class Ex5_TraceContextTests
    {
        private const string TraceId = "4bf92f3577b34da6a3ce929d0e0e4736";
        private const string SpanId = "00f067aa0ba902b7";
        private const string Header = "00-" + TraceId + "-" + SpanId + "-01";

        [Fact]
        public void Ex5_A_valid_header_is_read()
        {
            TraceContext context;

            Assert.True(TraceContext.TryParse(Header, out context));
            Assert.Equal(TraceId, context.TraceId);
            Assert.Equal(SpanId, context.SpanId);
            Assert.Null(context.ParentSpanId);
            Assert.True(context.Sampled);
        }

        [Theory]
        [InlineData("00", false)]
        [InlineData("01", true)]
        [InlineData("02", false)]
        [InlineData("03", true)]
        [InlineData("ff", true)]
        public void Ex5_Sampled_is_the_lowest_bit_of_the_flags(string flags, bool sampled)
        {
            TraceContext context;

            Assert.True(TraceContext.TryParse("00-" + TraceId + "-" + SpanId + "-" + flags, out context));
            Assert.Equal(sampled, context.Sampled);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not a header")]
        [InlineData("00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7")]
        [InlineData("00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01-extra")]
        public void Ex5_The_wrong_number_of_parts_is_refused(string header)
        {
            TraceContext context;

            Assert.False(TraceContext.TryParse(header, out context));
            Assert.Null(context);
        }

        [Theory]
        [InlineData("01-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01")]
        [InlineData("ff-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01")]
        [InlineData("0-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01")]
        public void Ex5_Another_version_is_refused(string header)
        {
            TraceContext context;

            Assert.False(TraceContext.TryParse(header, out context));
        }

        [Theory]
        [InlineData("00-4bf92f3577b34da6a3ce929d0e0e473-00f067aa0ba902b7-01")]
        [InlineData("00-4bf92f3577b34da6a3ce929d0e0e47366-00f067aa0ba902b7-01")]
        [InlineData("00-4BF92F3577B34DA6A3CE929D0E0E4736-00f067aa0ba902b7-01")]
        [InlineData("00-4bf92f3577b34da6a3ce929d0e0e473g-00f067aa0ba902b7-01")]
        [InlineData("00-00000000000000000000000000000000-00f067aa0ba902b7-01")]
        public void Ex5_A_bad_trace_id_is_refused(string header)
        {
            TraceContext context;

            Assert.False(TraceContext.TryParse(header, out context));
        }

        [Theory]
        [InlineData("00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b-01")]
        [InlineData("00-4bf92f3577b34da6a3ce929d0e0e4736-00F067AA0BA902B7-01")]
        [InlineData("00-4bf92f3577b34da6a3ce929d0e0e4736-0000000000000000-01")]
        public void Ex5_A_bad_span_id_is_refused(string header)
        {
            TraceContext context;

            Assert.False(TraceContext.TryParse(header, out context));
        }

        [Theory]
        [InlineData("00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-1")]
        [InlineData("00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-001")]
        [InlineData("00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-zz")]
        public void Ex5_Bad_flags_are_refused(string header)
        {
            TraceContext context;

            Assert.False(TraceContext.TryParse(header, out context));
        }

        [Fact]
        public void Ex5_A_child_keeps_the_trace_and_gets_a_new_span()
        {
            var incoming = new TraceContext(TraceId, SpanId, null, true);

            var child = incoming.CreateChild("b7ad6b7169203331");

            Assert.Equal(TraceId, child.TraceId);
            Assert.Equal("b7ad6b7169203331", child.SpanId);
            Assert.Equal(SpanId, child.ParentSpanId);
            Assert.True(child.Sampled);
        }

        [Fact]
        public void Ex5_A_child_of_an_unsampled_trace_is_unsampled()
        {
            var child = new TraceContext(TraceId, SpanId, null, false).CreateChild("b7ad6b7169203331");

            Assert.False(child.Sampled);
        }

        [Fact]
        public void Ex5_Creating_a_child_does_not_change_the_parent()
        {
            var parent = new TraceContext(TraceId, SpanId, null, true);

            parent.CreateChild("b7ad6b7169203331");

            Assert.Equal(SpanId, parent.SpanId);
        }

        [Fact]
        public void Ex5_The_header_is_written_in_the_agreed_format()
        {
            Assert.Equal(Header, new TraceContext(TraceId, SpanId, null, true).ToHeader());
            Assert.Equal("00-" + TraceId + "-" + SpanId + "-00", new TraceContext(TraceId, SpanId, null, false).ToHeader());
        }

        [Fact]
        public void Ex5_What_is_written_can_be_read_again()
        {
            var original = new TraceContext(TraceId, "b7ad6b7169203331", SpanId, true);

            TraceContext readBack;
            Assert.True(TraceContext.TryParse(original.ToHeader(), out readBack));

            Assert.Equal(original.TraceId, readBack.TraceId);
            Assert.Equal(original.SpanId, readBack.SpanId);
            Assert.Equal(original.Sampled, readBack.Sampled);
        }

        [Fact]
        public void Ex5_Three_programs_in_a_row_share_one_trace_id()
        {
            // The web API receives the header, calls the MES service, which calls the ERP adapter.
            TraceContext atApi;
            TraceContext.TryParse(Header, out atApi);
            var callToMes = atApi.CreateChild("1111111111111111");

            TraceContext atMes;
            Assert.True(TraceContext.TryParse(callToMes.ToHeader(), out atMes));
            var callToErp = atMes.CreateChild("2222222222222222");

            TraceContext atErp;
            Assert.True(TraceContext.TryParse(callToErp.ToHeader(), out atErp));

            Assert.Equal(TraceId, atErp.TraceId);
            Assert.Equal("2222222222222222", atErp.SpanId);
            Assert.Equal("1111111111111111", callToErp.ParentSpanId);
        }
    }

    public class Ex6_TraceScopeTests
    {
        private static TraceContext Context(char digit)
        {
            return new TraceContext(new string(digit, 32), new string(digit, 16), null, true);
        }

        [Fact]
        public void Ex6_Inside_a_scope_the_context_is_current()
        {
            var context = Context('a');

            using (TraceScope.Begin(context))
            {
                Assert.Same(context, TraceScope.Current);
            }
        }

        [Fact]
        public void Ex6_After_the_scope_it_is_gone_again()
        {
            using (TraceScope.Begin(Context('a')))
            {
            }

            Assert.Null(TraceScope.Current);
        }

        [Fact]
        public void Ex6_A_nested_scope_gives_way_to_the_outer_one_when_it_ends()
        {
            var outer = Context('a');
            var inner = Context('b');

            using (TraceScope.Begin(outer))
            {
                using (TraceScope.Begin(inner))
                {
                    Assert.Same(inner, TraceScope.Current);
                }

                Assert.Same(outer, TraceScope.Current);
            }
        }

        [Fact]
        public async Task Ex6_The_context_follows_the_work_across_an_await()
        {
            var context = Context('a');

            using (TraceScope.Begin(context))
            {
                await Task.Delay(10);
                await Task.Yield();

                Assert.Same(context, TraceScope.Current);
            }
        }

        [Fact]
        public async Task Ex6_The_context_follows_the_work_into_another_thread()
        {
            var context = Context('a');

            using (TraceScope.Begin(context))
            {
                var seen = await Wait.Soon(Task.Run(() => TraceScope.Current));

                Assert.Same(context, seen);
            }
        }

        [Fact]
        public async Task Ex6_Two_requests_at_the_same_time_each_see_their_own_context()
        {
            Func<char, Task<TraceContext>> handleRequest = async digit =>
            {
                using (TraceScope.Begin(Context(digit)))
                {
                    await Task.Delay(20);
                    return TraceScope.Current;
                }
            };

            var results = await Wait.Soon(Task.WhenAll(handleRequest('a'), handleRequest('b'), handleRequest('c')));

            Assert.Equal(new string('a', 32), results[0].TraceId);
            Assert.Equal(new string('b', 32), results[1].TraceId);
            Assert.Equal(new string('c', 32), results[2].TraceId);
        }

        [Fact]
        public async Task Ex6_A_scope_that_was_begun_inside_a_called_method_does_not_leak_to_the_caller()
        {
            Func<Task> inner = async () =>
            {
                await Task.Yield();
                TraceScope.Begin(Context('b'));                              // never disposed, on purpose
            };

            using (TraceScope.Begin(Context('a')))
            {
                await inner();

                Assert.Equal(new string('a', 32), TraceScope.Current.TraceId);
            }
        }

        [Fact]
        public void Ex6_A_log_line_carries_the_ids()
        {
            var context = new TraceContext("4bf92f3577b34da6a3ce929d0e0e4736", "00f067aa0ba902b7", null, true);

            using (TraceScope.Begin(context))
            {
                Assert.Equal(
                    "[trace=4bf92f3577b34da6a3ce929d0e0e4736 span=00f067aa0ba902b7] Order 4711 released",
                    TraceScope.Format("Order 4711 released"));
            }
        }

        [Fact]
        public void Ex6_A_log_line_outside_a_trace_says_so()
        {
            Assert.Equal("[trace=-] Service started", TraceScope.Format("Service started"));
        }
    }

    public class Ex7_HealthCheckerTests
    {
        private static HealthCheck Check(string name, HealthResult result)
        {
            return new HealthCheck(name, () => Task.FromResult(result));
        }

        private static HealthCheck Throwing(string name, string message)
        {
            return new HealthCheck(name, () => { throw new InvalidOperationException(message); });
        }

        [Fact]
        public async Task Ex7_One_check_becomes_one_entry()
        {
            var entry = await Wait.Soon(HealthChecker.CheckOneAsync(Check("database", HealthResult.Healthy())));

            Assert.Equal("database", entry.Name);
            Assert.Equal(HealthStatus.Healthy, entry.Status);
            Assert.Equal("ok", entry.Description);
        }

        [Fact]
        public async Task Ex7_The_description_of_a_problem_is_kept()
        {
            var entry = await Wait.Soon(HealthChecker.CheckOneAsync(Check("buffer", HealthResult.Degraded("8,120 samples waiting"))));

            Assert.Equal(HealthStatus.Degraded, entry.Status);
            Assert.Equal("8,120 samples waiting", entry.Description);
        }

        [Fact]
        public async Task Ex7_A_check_that_throws_is_unhealthy_with_the_message()
        {
            var entry = await Wait.Soon(HealthChecker.CheckOneAsync(Throwing("erp", "Connection refused")));

            Assert.Equal("erp", entry.Name);
            Assert.Equal(HealthStatus.Unhealthy, entry.Status);
            Assert.Equal("Connection refused", entry.Description);
        }

        [Fact]
        public async Task Ex7_A_check_that_fails_later_is_unhealthy_too()
        {
            var check = new HealthCheck("broker", async () =>
            {
                await Task.Yield();
                throw new TimeoutException("No answer from the broker");
            });

            var entry = await Wait.Soon(HealthChecker.CheckOneAsync(check));

            Assert.Equal(HealthStatus.Unhealthy, entry.Status);
            Assert.Equal("No answer from the broker", entry.Description);
        }

        [Fact]
        public async Task Ex7_All_healthy_is_healthy()
        {
            var report = await Wait.Soon(HealthChecker.CheckAsync(new[]
            {
                Check("database", HealthResult.Healthy()),
                Check("broker", HealthResult.Healthy()),
            }));

            Assert.Equal(HealthStatus.Healthy, report.Status);
            Assert.Equal(2, report.Entries.Count);
        }

        [Fact]
        public async Task Ex7_One_degraded_makes_the_whole_degraded()
        {
            var report = await Wait.Soon(HealthChecker.CheckAsync(new[]
            {
                Check("database", HealthResult.Healthy()),
                Check("buffer", HealthResult.Degraded("filling up")),
                Check("broker", HealthResult.Healthy()),
            }));

            Assert.Equal(HealthStatus.Degraded, report.Status);
        }

        [Fact]
        public async Task Ex7_One_unhealthy_makes_the_whole_unhealthy_wherever_it_stands()
        {
            var report = await Wait.Soon(HealthChecker.CheckAsync(new[]
            {
                Check("database", HealthResult.Unhealthy("login failed")),
                Check("buffer", HealthResult.Degraded("filling up")),
                Check("broker", HealthResult.Healthy()),
            }));

            Assert.Equal(HealthStatus.Unhealthy, report.Status);
        }

        [Fact]
        public async Task Ex7_A_throwing_check_does_not_stop_the_others()
        {
            var report = await Wait.Soon(HealthChecker.CheckAsync(new[]
            {
                Throwing("erp", "Connection refused"),
                Check("database", HealthResult.Healthy()),
            }));

            Assert.Equal(HealthStatus.Unhealthy, report.Status);
            Assert.Equal(new[] { "erp", "database" }, report.Entries.Select(entry => entry.Name).ToArray());
            Assert.Equal(HealthStatus.Healthy, report.Entries[1].Status);
        }

        [Fact]
        public async Task Ex7_The_entries_are_in_the_order_of_the_checks()
        {
            var slowFirst = new HealthCheck("slow", async () =>
            {
                await Task.Delay(40);
                return HealthResult.Healthy();
            });

            var report = await Wait.Soon(HealthChecker.CheckAsync(new[] { slowFirst, Check("fast", HealthResult.Healthy()) }));

            Assert.Equal(new[] { "slow", "fast" }, report.Entries.Select(entry => entry.Name).ToArray());
        }

        [Fact]
        public async Task Ex7_The_checks_run_at_the_same_time()
        {
            var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var started = 0;
            Func<string, HealthCheck> waiting = name => new HealthCheck(name, async () =>
            {
                Interlocked.Increment(ref started);
                await gate.Task;
                return HealthResult.Healthy();
            });

            var all = HealthChecker.CheckAsync(new[] { waiting("a"), waiting("b"), waiting("c") });

            try
            {
                Assert.Equal(3, started);                                    // all three asked before any has answered
            }
            finally
            {
                gate.TrySetResult(true);
            }

            await Wait.Soon(all);
        }

        [Fact]
        public async Task Ex7_No_checks_is_healthy()
        {
            var report = await Wait.Soon(HealthChecker.CheckAsync(new HealthCheck[0]));

            Assert.Equal(HealthStatus.Healthy, report.Status);
            Assert.Empty(report.Entries);
        }

        [Theory]
        [InlineData(HealthStatus.Healthy, 200)]
        [InlineData(HealthStatus.Degraded, 200)]
        [InlineData(HealthStatus.Unhealthy, 503)]
        public void Ex7_Only_unhealthy_answers_with_503(HealthStatus status, int expected)
        {
            Assert.Equal(expected, HealthChecker.ToHttpStatus(status));
        }
    }
}
