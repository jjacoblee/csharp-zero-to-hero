using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using M24.Resilience.Support;
using Xunit;
#if USE_SOLUTIONS
using M24.Resilience.Solutions;
#else
using M24.Resilience.Exercises;
#endif

namespace M24.Resilience.Tests
{
    public class Ex1_BackoffTests
    {
        private static readonly TimeSpan Base = TimeSpan.FromMilliseconds(200);
        private static readonly TimeSpan Max = TimeSpan.FromSeconds(10);

        [Theory]
        [InlineData(1, 200)]
        [InlineData(2, 400)]
        [InlineData(3, 800)]
        [InlineData(4, 1600)]
        [InlineData(6, 6400)]
        public void Ex1_Exponential_doubles_with_every_attempt(int attempt, int expectedMs)
        {
            Assert.Equal(TimeSpan.FromMilliseconds(expectedMs), Backoff.Exponential(attempt, Base, Max));
        }

        [Theory]
        [InlineData(7)]
        [InlineData(8)]
        [InlineData(64)]
        [InlineData(1000)]
        public void Ex1_Exponential_never_exceeds_the_maximum_and_never_overflows(int attempt)
        {
            Assert.Equal(Max, Backoff.Exponential(attempt, Base, Max));
        }

        [Fact]
        public void Ex1_Exponential_with_a_base_above_the_maximum_is_the_maximum()
        {
            Assert.Equal(TimeSpan.FromSeconds(1), Backoff.Exponential(1, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(1)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Ex1_Attempts_are_counted_from_one(int attempt)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Backoff.Exponential(attempt, Base, Max));
        }

        [Theory]
        [InlineData(1, 0.0, 0)]
        [InlineData(1, 0.5, 100)]
        [InlineData(3, 0.5, 400)]
        [InlineData(3, 0.25, 200)]
        [InlineData(20, 0.5, 5000)]
        public void Ex1_FullJitter_is_a_random_share_of_the_exponential_delay(int attempt, double random, int expectedMs)
        {
            Assert.Equal(TimeSpan.FromMilliseconds(expectedMs), Backoff.FullJitter(attempt, Base, Max, random));
        }

        [Fact]
        public void Ex1_FullJitter_stays_below_the_exponential_delay()
        {
            var delay = Backoff.FullJitter(3, Base, Max, 0.999999);

            Assert.True(delay < TimeSpan.FromMilliseconds(800));
            Assert.True(delay > TimeSpan.FromMilliseconds(799));
        }

        [Theory]
        [InlineData(-0.1)]
        [InlineData(1.0)]
        [InlineData(2.5)]
        public void Ex1_FullJitter_refuses_a_random_number_outside_zero_to_one(double random)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Backoff.FullJitter(1, Base, Max, random));
        }
    }

    public class Ex2_TransientTests
    {
        [Fact]
        public void Ex2_Network_trouble_and_timeouts_are_transient()
        {
            Assert.True(Transient.IsTransient(new HttpRequestException("connection refused")));
            Assert.True(Transient.IsTransient(new TimeoutException()));
            Assert.True(Transient.IsTransient(new TaskCanceledException()));
            Assert.True(Transient.IsTransient(new OperationCanceledException()));
        }

        [Theory]
        [InlineData(408)]
        [InlineData(429)]
        [InlineData(500)]
        [InlineData(502)]
        [InlineData(503)]
        [InlineData(504)]
        public void Ex2_These_statuses_may_heal_by_themselves(int status)
        {
            Assert.True(Transient.IsTransient(new ApiException((HttpStatusCode)status)));
        }

        [Theory]
        [InlineData(400)]
        [InlineData(401)]
        [InlineData(403)]
        [InlineData(404)]
        [InlineData(409)]
        [InlineData(422)]
        [InlineData(501)]
        public void Ex2_These_statuses_will_be_the_same_next_time(int status)
        {
            Assert.False(Transient.IsTransient(new ApiException((HttpStatusCode)status)));
        }

        [Fact]
        public void Ex2_Bugs_are_not_transient()
        {
            Assert.False(Transient.IsTransient(new InvalidOperationException()));
            Assert.False(Transient.IsTransient(new ArgumentNullException("x")));
            Assert.False(Transient.IsTransient(new FormatException()));
            Assert.False(Transient.IsTransient(null));
        }

        [Fact]
        public void Ex2_The_servers_Retry_After_wins_when_it_is_longer()
        {
            var error = new ApiException((HttpStatusCode)429, TimeSpan.FromSeconds(30));

            Assert.Equal(TimeSpan.FromSeconds(30), Transient.DelayFor(error, TimeSpan.FromSeconds(2)));
        }

        [Fact]
        public void Ex2_Our_own_delay_wins_when_it_is_longer()
        {
            var error = new ApiException((HttpStatusCode)503, TimeSpan.FromSeconds(1));

            Assert.Equal(TimeSpan.FromSeconds(8), Transient.DelayFor(error, TimeSpan.FromSeconds(8)));
        }

        [Fact]
        public void Ex2_Without_Retry_After_the_planned_delay_is_used()
        {
            Assert.Equal(TimeSpan.FromSeconds(2), Transient.DelayFor(new ApiException((HttpStatusCode)503), TimeSpan.FromSeconds(2)));
            Assert.Equal(TimeSpan.FromSeconds(2), Transient.DelayFor(new HttpRequestException(), TimeSpan.FromSeconds(2)));
        }
    }

    public class Ex3_RetryTests
    {
        private readonly List<TimeSpan> _slept = new List<TimeSpan>();

        private RetryPolicy Policy(int maxAttempts = 4)
        {
            return new RetryPolicy(
                maxAttempts,
                Transient.IsTransient,
                attempt => TimeSpan.FromSeconds(attempt),          // 1 s after attempt 1, 2 s after attempt 2 ...
                (delay, ct) =>
                {
                    ct.ThrowIfCancellationRequested();
                    _slept.Add(delay);                              // tests do not really wait
                    return Task.CompletedTask;
                });
        }

        [Fact]
        public async Task Ex3_Success_at_the_first_attempt_means_one_call_and_no_waiting()
        {
            var calls = 0;

            var result = await Policy().ExecuteAsync((attempt, ct) => { calls++; return Task.FromResult("ok"); });

            Assert.Equal("ok", result);
            Assert.Equal(1, calls);
            Assert.Empty(_slept);
        }

        [Fact]
        public async Task Ex3_Transient_failures_are_retried_with_the_delay_for_each_attempt()
        {
            var attempts = new List<int>();

            var result = await Policy().ExecuteAsync((attempt, ct) =>
            {
                attempts.Add(attempt);
                if (attempt < 3) throw new HttpRequestException("connection refused");
                return Task.FromResult(42);
            });

            Assert.Equal(42, result);
            Assert.Equal(new[] { 1, 2, 3 }, attempts);
            Assert.Equal(new[] { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2) }, _slept);
        }

        [Fact]
        public async Task Ex3_After_the_last_attempt_the_original_error_comes_out()
        {
            var calls = 0;
            var errors = new List<Exception>();

            var thrown = await Assert.ThrowsAsync<ApiException>(() => Policy(maxAttempts: 3).ExecuteAsync<int>((attempt, ct) =>
            {
                calls++;
                var error = new ApiException(HttpStatusCode.ServiceUnavailable);
                errors.Add(error);
                throw error;
            }));

            Assert.Equal(3, calls);
            Assert.Same(errors[2], thrown);                         // the last one, not a wrapper
            Assert.Equal(2, _slept.Count);                          // no pointless wait after the final failure
        }

        [Fact]
        public async Task Ex3_A_permanent_error_is_not_retried()
        {
            var calls = 0;

            await Assert.ThrowsAsync<ApiException>(() => Policy().ExecuteAsync<int>((attempt, ct) =>
            {
                calls++;
                throw new ApiException(HttpStatusCode.BadRequest);
            }));

            Assert.Equal(1, calls);
            Assert.Empty(_slept);
        }

        [Fact]
        public async Task Ex3_A_bug_is_not_retried()
        {
            var calls = 0;

            await Assert.ThrowsAsync<InvalidOperationException>(() => Policy().ExecuteAsync<int>((attempt, ct) =>
            {
                calls++;
                throw new InvalidOperationException("a bug");
            }));

            Assert.Equal(1, calls);
        }

        [Fact]
        public async Task Ex3_The_servers_Retry_After_is_respected()
        {
            await Policy().ExecuteAsync((attempt, ct) =>
            {
                if (attempt == 1) throw new ApiException((HttpStatusCode)429, TimeSpan.FromSeconds(30));
                return Task.FromResult(0);
            });

            Assert.Equal(new[] { TimeSpan.FromSeconds(30) }, _slept);
        }

        [Fact]
        public async Task Ex3_When_the_caller_cancels_there_is_no_further_attempt()
        {
            var cts = new CancellationTokenSource();
            var calls = 0;

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Policy().ExecuteAsync<int>((attempt, ct) =>
            {
                calls++;
                cts.Cancel();                                       // the service is shutting down
                throw new TaskCanceledException();
            }, cts.Token));

            Assert.Equal(1, calls);
            Assert.Empty(_slept);
        }

        [Fact]
        public async Task Ex3_A_timeout_inside_the_action_IS_retried_while_the_caller_has_not_cancelled()
        {
            var calls = 0;

            var result = await Policy().ExecuteAsync((attempt, ct) =>
            {
                calls++;
                if (attempt == 1) throw new TaskCanceledException("HttpClient timed out");
                return Task.FromResult("ok");
            });

            Assert.Equal("ok", result);
            Assert.Equal(2, calls);
        }

        [Fact]
        public async Task Ex3_The_action_receives_the_callers_token()
        {
            var cts = new CancellationTokenSource();
            var seen = CancellationToken.None;

            await Policy().ExecuteAsync((attempt, ct) => { seen = ct; return Task.FromResult(0); }, cts.Token);

            Assert.Equal(cts.Token, seen);
        }

        [Fact]
        public async Task Ex3_One_attempt_means_no_retry_at_all()
        {
            var calls = 0;

            await Assert.ThrowsAsync<HttpRequestException>(() => Policy(maxAttempts: 1).ExecuteAsync<int>((attempt, ct) =>
            {
                calls++;
                throw new HttpRequestException();
            }));

            Assert.Equal(1, calls);
            Assert.Empty(_slept);
        }
    }

    public class Ex4_DeadlineTests
    {
        private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(50);
        private static readonly TimeSpan Long = TimeSpan.FromSeconds(30);

        private static async Task<string> Forever(CancellationToken ct)
        {
            await Task.Delay(Timeout.Infinite, ct);
            return "never";
        }

        [Fact]
        public async Task Ex4_An_action_that_finishes_in_time_returns_its_result()
        {
            Assert.Equal("done", await Deadline.WithTimeoutAsync(ct => Task.FromResult("done"), Long));
        }

        [Fact]
        public async Task Ex4_An_action_that_takes_too_long_becomes_a_TimeoutException()
        {
            var error = await Assert.ThrowsAsync<TimeoutException>(() => Deadline.WithTimeoutAsync(Forever, Short));

            Assert.IsAssignableFrom<OperationCanceledException>(error.InnerException);
        }

        [Fact]
        public async Task Ex4_The_action_gets_a_token_that_is_cancelled_by_the_timeout()
        {
            var seen = CancellationToken.None;

            await Assert.ThrowsAsync<TimeoutException>(() => Deadline.WithTimeoutAsync(ct => { seen = ct; return Forever(ct); }, Short));

            Assert.True(seen.CanBeCanceled);
            Assert.True(seen.IsCancellationRequested);
        }

        [Fact]
        public async Task Ex4_When_the_caller_cancels_it_is_a_cancellation_not_a_timeout()
        {
            var cts = new CancellationTokenSource();
            var running = Deadline.WithTimeoutAsync(Forever, Long, cts.Token);

            cts.Cancel();

            var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running);
            Assert.IsNotType<TimeoutException>(error);
        }

        [Fact]
        public async Task Ex4_Other_errors_pass_through_unchanged()
        {
            await Assert.ThrowsAsync<HttpRequestException>(() => Deadline.WithTimeoutAsync<int>(ct => throw new HttpRequestException("refused"), Long));
        }

        [Fact]
        public async Task Ex4_A_timeout_is_transient_so_a_retry_policy_tries_again()
        {
            var policy = new RetryPolicy(3, Transient.IsTransient, attempt => TimeSpan.Zero, (delay, ct) => Task.CompletedTask);
            var calls = 0;

            var result = await policy.ExecuteAsync((attempt, ct) => Deadline.WithTimeoutAsync(inner =>
            {
                calls++;
                return attempt == 1 ? Forever(inner) : Task.FromResult("second try");
            }, Short, ct));

            Assert.Equal("second try", result);
            Assert.Equal(2, calls);
        }
    }

    public class Ex5_IdempotentEndpointTests
    {
        private readonly InMemoryIdempotencyStore _store = new InMemoryIdempotencyStore();
        private int _ordersCreated;

        private IdempotentEndpoint Endpoint()
        {
            return new IdempotentEndpoint(_store);
        }

        private Task<StoredResponse> CreateOrder()
        {
            _ordersCreated++;
            return Task.FromResult(new StoredResponse(201, "{\"id\":" + (11 + _ordersCreated) + "}"));
        }

        [Fact]
        public async Task Ex5_The_first_request_runs_the_work_and_returns_its_answer()
        {
            var response = await Endpoint().HandleAsync("key-1", "{\"product\":\"Valve\"}", CreateOrder);

            Assert.Equal(201, response.StatusCode);
            Assert.Equal("{\"id\":12}", response.Body);
            Assert.Equal(1, _ordersCreated);
        }

        [Fact]
        public async Task Ex5_A_repeat_with_the_same_key_gets_the_same_answer_and_the_work_runs_once()
        {
            var endpoint = Endpoint();
            var first = await endpoint.HandleAsync("key-1", "{\"product\":\"Valve\"}", CreateOrder);

            var second = await endpoint.HandleAsync("key-1", "{\"product\":\"Valve\"}", CreateOrder);
            var third = await endpoint.HandleAsync("key-1", "{\"product\":\"Valve\"}", CreateOrder);

            Assert.Equal(1, _ordersCreated);
            Assert.Equal(201, second.StatusCode);
            Assert.Equal(first.Body, second.Body);
            Assert.Equal(first.Body, third.Body);
        }

        [Fact]
        public async Task Ex5_Different_keys_are_different_operations()
        {
            var endpoint = Endpoint();

            var a = await endpoint.HandleAsync("key-1", "{\"product\":\"Valve\"}", CreateOrder);
            var b = await endpoint.HandleAsync("key-2", "{\"product\":\"Valve\"}", CreateOrder);

            Assert.Equal(2, _ordersCreated);
            Assert.NotEqual(a.Body, b.Body);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task Ex5_A_missing_key_is_a_bad_request_and_nothing_runs(string key)
        {
            var response = await Endpoint().HandleAsync(key, "{}", CreateOrder);

            Assert.Equal(400, response.StatusCode);
            Assert.Equal(0, _ordersCreated);
            Assert.Equal(0, _store.Count);
        }

        [Fact]
        public async Task Ex5_The_same_key_with_a_different_body_is_refused()
        {
            var endpoint = Endpoint();
            await endpoint.HandleAsync("key-1", "{\"product\":\"Valve\",\"quantity\":3}", CreateOrder);

            var response = await endpoint.HandleAsync("key-1", "{\"product\":\"Valve\",\"quantity\":300}", CreateOrder);

            Assert.Equal(422, response.StatusCode);
            Assert.Equal(1, _ordersCreated);
        }

        [Fact]
        public async Task Ex5_A_repeat_that_arrives_while_the_first_is_still_running_gets_a_conflict()
        {
            var endpoint = Endpoint();
            var gate = new TaskCompletionSource<StoredResponse>();
            var first = endpoint.HandleAsync("key-1", "{}", () => { _ordersCreated++; return gate.Task; });

            var second = await endpoint.HandleAsync("key-1", "{}", CreateOrder);

            Assert.Equal(409, second.StatusCode);
            Assert.Equal(1, _ordersCreated);

            gate.SetResult(new StoredResponse(201, "{\"id\":12}"));
            Assert.Equal(201, (await first).StatusCode);

            // Now that the first one has finished, a repeat gets its answer:
            var third = await endpoint.HandleAsync("key-1", "{}", CreateOrder);
            Assert.Equal(201, third.StatusCode);
            Assert.Equal(1, _ordersCreated);
        }

        [Fact]
        public async Task Ex5_A_business_refusal_is_remembered_too()
        {
            var endpoint = Endpoint();
            var calls = 0;
            Func<Task<StoredResponse>> refuse = () => { calls++; return Task.FromResult(new StoredResponse(409, "out of stock")); };

            await endpoint.HandleAsync("key-1", "{}", refuse);
            var again = await endpoint.HandleAsync("key-1", "{}", refuse);

            Assert.Equal(409, again.StatusCode);
            Assert.Equal("out of stock", again.Body);
            Assert.Equal(1, calls);
        }

        [Fact]
        public async Task Ex5_A_server_error_is_not_remembered_so_the_retry_can_succeed()
        {
            var endpoint = Endpoint();
            var calls = 0;
            Func<Task<StoredResponse>> flaky = () => Task.FromResult(++calls == 1 ? new StoredResponse(503, "database is down") : new StoredResponse(201, "{\"id\":12}"));

            var first = await endpoint.HandleAsync("key-1", "{}", flaky);
            var second = await endpoint.HandleAsync("key-1", "{}", flaky);

            Assert.Equal(503, first.StatusCode);
            Assert.Equal(201, second.StatusCode);
            Assert.Equal(2, calls);
        }

        [Fact]
        public async Task Ex5_An_exception_is_not_remembered_either_and_comes_out_unchanged()
        {
            var endpoint = Endpoint();
            var calls = 0;
            Func<Task<StoredResponse>> flaky = () =>
            {
                if (++calls == 1) throw new InvalidOperationException("crashed half way");
                return Task.FromResult(new StoredResponse(201, "{\"id\":12}"));
            };

            await Assert.ThrowsAsync<InvalidOperationException>(() => endpoint.HandleAsync("key-1", "{}", flaky));
            Assert.Equal(0, _store.Count);

            Assert.Equal(201, (await endpoint.HandleAsync("key-1", "{}", flaky)).StatusCode);
        }
    }

    public class Ex6_ProductionTallyTests
    {
        private static CounterReading Reading(long sequence, long total, string machine = "press-4")
        {
            return new CounterReading(machine, sequence, total);
        }

        [Fact]
        public void Ex6_The_first_reading_is_only_the_starting_point()
        {
            var tally = new ProductionTally();

            Assert.True(tally.Apply(Reading(1, 1000)));

            Assert.Equal(0, tally.ProducedBy("press-4"));
        }

        [Fact]
        public void Ex6_Later_readings_add_the_difference()
        {
            var tally = new ProductionTally();
            tally.Apply(Reading(1, 1000));

            Assert.True(tally.Apply(Reading(2, 1005)));
            Assert.True(tally.Apply(Reading(3, 1012)));

            Assert.Equal(12, tally.ProducedBy("press-4"));
        }

        [Fact]
        public void Ex6_A_duplicate_changes_nothing()
        {
            var tally = new ProductionTally();
            tally.Apply(Reading(1, 1000));
            tally.Apply(Reading(2, 1005));

            Assert.False(tally.Apply(Reading(2, 1005)));
            Assert.False(tally.Apply(Reading(2, 1005)));

            Assert.Equal(5, tally.ProducedBy("press-4"));
        }

        [Fact]
        public void Ex6_A_lost_message_loses_no_parts()
        {
            var tally = new ProductionTally();
            tally.Apply(Reading(1, 1000));
            // reading 2 (total 1005) never arrives
            tally.Apply(Reading(3, 1012));

            Assert.Equal(12, tally.ProducedBy("press-4"));
        }

        [Fact]
        public void Ex6_An_old_message_that_arrives_late_is_ignored()
        {
            var tally = new ProductionTally();
            tally.Apply(Reading(1, 1000));
            tally.Apply(Reading(3, 1012));

            Assert.False(tally.Apply(Reading(2, 1005)));

            Assert.Equal(12, tally.ProducedBy("press-4"));
        }

        [Fact]
        public void Ex6_Any_delivery_order_with_any_duplicates_gives_the_same_result()
        {
            var readings = new[] { Reading(1, 1000), Reading(2, 1005), Reading(3, 1012), Reading(4, 1020), Reading(5, 1031) };
            var random = new Random(24);

            for (var run = 0; run < 50; run++)
            {
                var tally = new ProductionTally();
                tally.Apply(readings[0]);                            // the starting point is known
                var delivered = readings.Concat(readings).Concat(readings).OrderBy(_ => random.Next()).ToList();
                foreach (var reading in delivered) tally.Apply(reading);

                Assert.Equal(31, tally.ProducedBy("press-4"));
            }
        }

        [Fact]
        public void Ex6_A_counter_reset_is_not_negative_production()
        {
            var tally = new ProductionTally();
            tally.Apply(Reading(1, 1000));
            tally.Apply(Reading(2, 1010));

            // The controller restarted: its counter began again at zero and has reached 4.
            Assert.True(tally.Apply(Reading(3, 4)));
            tally.Apply(Reading(4, 9));

            Assert.Equal(19, tally.ProducedBy("press-4"));
        }

        [Fact]
        public void Ex6_Machines_are_counted_separately()
        {
            var tally = new ProductionTally();
            tally.Apply(Reading(1, 1000, "press-4"));
            tally.Apply(Reading(1, 50, "press-5"));
            tally.Apply(Reading(2, 1003, "press-4"));
            tally.Apply(Reading(2, 58, "press-5"));

            Assert.Equal(3, tally.ProducedBy("press-4"));
            Assert.Equal(8, tally.ProducedBy("press-5"));
            Assert.Equal(0, tally.ProducedBy("unknown"));
        }
    }
}
