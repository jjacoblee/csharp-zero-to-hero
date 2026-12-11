using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using M27.Batching.Support;
using Xunit;
#if USE_SOLUTIONS
using M27.Batching.Solutions;
#else
using M27.Batching.Exercises;
#endif

namespace M27.Batching.Tests
{
    public class Ex1_ChunkTests
    {
        [Fact]
        public void Ex1_It_cuts_a_sequence_into_pieces_of_the_given_size()
        {
            var chunks = Chunker.Chunk(Enumerable.Range(1, 8), 3).ToList();

            Assert.Equal(3, chunks.Count);
            Assert.Equal(new[] { 1, 2, 3 }, chunks[0]);
            Assert.Equal(new[] { 4, 5, 6 }, chunks[1]);
            Assert.Equal(new[] { 7, 8 }, chunks[2]);
        }

        [Fact]
        public void Ex1_An_exact_multiple_has_no_empty_chunk_at_the_end()
        {
            var chunks = Chunker.Chunk(Enumerable.Range(1, 6), 3).ToList();

            Assert.Equal(2, chunks.Count);
            Assert.All(chunks, chunk => Assert.Equal(3, chunk.Count));
        }

        [Fact]
        public void Ex1_An_empty_source_gives_no_chunks()
        {
            Assert.Empty(Chunker.Chunk(new int[0], 3));
        }

        [Fact]
        public void Ex1_A_source_shorter_than_one_chunk_gives_one_short_chunk()
        {
            var chunk = Assert.Single(Chunker.Chunk(new[] { "a", "b" }, 100));

            Assert.Equal(new[] { "a", "b" }, chunk);
        }

        [Fact]
        public void Ex1_Size_one_gives_every_item_its_own_chunk()
        {
            var chunks = Chunker.Chunk(new[] { 7, 8, 9 }, 1).ToList();

            Assert.Equal(3, chunks.Count);
            Assert.Equal(new[] { 9 }, chunks[2]);
        }

        [Fact]
        public void Ex1_Nothing_is_lost_and_the_order_is_kept()
        {
            var source = Enumerable.Range(1, 1003).ToList();

            var flattened = Chunker.Chunk(source, 50).SelectMany(chunk => chunk).ToList();

            Assert.Equal(source, flattened);
        }

        [Fact]
        public void Ex1_Every_chunk_is_its_own_list()
        {
            var chunks = Chunker.Chunk(Enumerable.Range(1, 6), 2).ToList();

            // If one list were reused and refilled, all three would show the last contents.
            Assert.Equal(new[] { 1, 2 }, chunks[0]);
            Assert.Equal(new[] { 3, 4 }, chunks[1]);
            Assert.NotSame(chunks[0], chunks[1]);
        }

        private static IEnumerable<int> Endless(Action onRead)
        {
            var i = 0;
            while (true)
            {
                onRead();
                if (i >= 1000) throw new InvalidOperationException("The source was read far beyond what was asked for. Chunk must be lazy.");
                yield return ++i;
            }
        }

        [Fact]
        public void Ex1_It_is_lazy_and_works_on_a_source_that_never_ends()
        {
            var read = 0;

            var firstTwo = Chunker.Chunk(Endless(() => read++), 10).Take(2).ToList();

            Assert.Equal(Enumerable.Range(11, 10), firstTwo[1]);
            Assert.Equal(20, read);                                           // exactly what two chunks need, not one item more
        }

        [Fact]
        public void Ex1_Calling_it_reads_nothing_yet()
        {
            var read = 0;

            Chunker.Chunk(Endless(() => read++), 10);

            Assert.Equal(0, read);
        }

        [Fact]
        public void Ex1_Bad_arguments_are_reported_at_the_call_not_at_the_first_foreach()
        {
            // No ToList and no foreach here: the call itself must throw.
            Assert.Throws<ArgumentNullException>(() => { Chunker.Chunk<int>(null, 3); });
            Assert.Throws<ArgumentOutOfRangeException>(() => { Chunker.Chunk(new[] { 1 }, 0); });
            Assert.Throws<ArgumentOutOfRangeException>(() => { Chunker.Chunk(new[] { 1 }, -5); });
        }
    }

    public class Ex2_MicroBatchTests
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 5, 6, 0, 0, DateTimeKind.Utc);
        private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(2);

        [Fact]
        public void Ex2_Items_are_held_back_until_the_batch_is_full()
        {
            var batcher = new MicroBatcher<int>(3, MaxWait);

            Assert.Null(batcher.Add(1, Now));
            Assert.Null(batcher.Add(2, Now));
        }

        [Fact]
        public void Ex2_The_item_that_fills_the_batch_gets_the_whole_batch_back()
        {
            var batcher = new MicroBatcher<int>(3, MaxWait);
            batcher.Add(1, Now);
            batcher.Add(2, Now);

            var batch = batcher.Add(3, Now);

            Assert.Equal(new[] { 1, 2, 3 }, batch);
        }

        [Fact]
        public void Ex2_After_a_full_batch_it_starts_again_from_empty()
        {
            var batcher = new MicroBatcher<int>(2, MaxWait);
            batcher.Add(1, Now);
            batcher.Add(2, Now);

            Assert.Null(batcher.Add(3, Now));
            Assert.Equal(new[] { 3, 4 }, batcher.Add(4, Now));
        }

        [Fact]
        public void Ex2_Tick_does_nothing_while_the_oldest_item_is_young()
        {
            var batcher = new MicroBatcher<int>(100, MaxWait);
            batcher.Add(1, Now);

            Assert.Null(batcher.Tick(Now.AddSeconds(1.9)));
        }

        [Fact]
        public void Ex2_Tick_hands_out_a_small_batch_once_the_oldest_item_has_waited_long_enough()
        {
            var batcher = new MicroBatcher<int>(100, MaxWait);
            batcher.Add(1, Now);
            batcher.Add(2, Now.AddSeconds(1));

            var batch = batcher.Tick(Now.AddSeconds(2));

            Assert.Equal(new[] { 1, 2 }, batch);
        }

        [Fact]
        public void Ex2_The_wait_is_measured_from_the_OLDEST_item_not_the_newest()
        {
            var batcher = new MicroBatcher<int>(100, MaxWait);
            batcher.Add(1, Now);
            batcher.Add(2, Now.AddSeconds(1.5));                              // a steady trickle must not postpone the flush for ever

            Assert.NotNull(batcher.Tick(Now.AddSeconds(2)));
        }

        [Fact]
        public void Ex2_Tick_on_an_empty_batcher_gives_nothing()
        {
            var batcher = new MicroBatcher<int>(100, MaxWait);

            Assert.Null(batcher.Tick(Now.AddHours(1)));
        }

        [Fact]
        public void Ex2_After_a_tick_the_clock_starts_again_with_the_next_item()
        {
            var batcher = new MicroBatcher<int>(100, MaxWait);
            batcher.Add(1, Now);
            Assert.NotNull(batcher.Tick(Now.AddSeconds(2)));

            batcher.Add(2, Now.AddSeconds(10));

            Assert.Null(batcher.Tick(Now.AddSeconds(11)));                    // item 2 has waited one second
            Assert.Equal(new[] { 2 }, batcher.Tick(Now.AddSeconds(12)));
        }

        [Fact]
        public void Ex2_After_a_full_batch_the_clock_starts_again_too()
        {
            var batcher = new MicroBatcher<int>(2, MaxWait);
            batcher.Add(1, Now);
            batcher.Add(2, Now);                                              // full: handed out

            batcher.Add(3, Now.AddSeconds(5));

            Assert.Null(batcher.Tick(Now.AddSeconds(6)));
        }

        [Fact]
        public void Ex2_A_batch_that_was_handed_out_is_not_changed_by_later_items()
        {
            var batcher = new MicroBatcher<int>(2, MaxWait);
            batcher.Add(1, Now);
            var batch = batcher.Add(2, Now);

            batcher.Add(3, Now);

            Assert.Equal(2, batch.Count);
        }

        [Fact]
        public async Task Ex2_Eight_threads_adding_at_once_lose_and_duplicate_nothing()
        {
            var batcher = new MicroBatcher<int>(50, MaxWait);
            var batches = new List<IReadOnlyList<int>>();

            // Task.Run, not new Thread: an exception on a raw thread would take the whole test run down.
            var workers = Enumerable.Range(0, 8).Select(t => Task.Run(() =>
            {
                for (var i = 0; i < 5000; i++)
                {
                    var batch = batcher.Add(t * 5000 + i, Now);
                    if (batch != null)
                    {
                        lock (batches) batches.Add(batch);
                    }
                }
            })).ToList();
            await Task.WhenAll(workers);

            var rest = batcher.Flush();
            if (rest != null) batches.Add(rest);

            var all = batches.SelectMany(batch => batch).ToList();
            Assert.Equal(40000, all.Count);
            Assert.Equal(40000, all.Distinct().Count());
            Assert.All(batches, batch => Assert.True(batch.Count <= 50));
        }
    }

    public class Ex3_BulkLoadTests
    {
        private readonly List<IReadOnlyList<int>> _calls = new List<IReadOnlyList<int>>();
        private readonly List<int> _stored = new List<int>();

        // A target like SqlBulkCopy inside a transaction: a batch goes in completely or not at all,
        // and one bad row (here: a negative number) makes it refuse the whole batch.
        private Task Write(IReadOnlyList<int> batch)
        {
            _calls.Add(batch);
            if (_calls.Count > 5000) throw new InvalidOperationException("Thousands of round trips: the splitting does not come to an end.");
            if (batch.Any(row => row < 0)) throw new BatchRejectedException("A row in this batch is invalid.");
            _stored.AddRange(batch);
            return Task.FromResult(true);
        }

        [Fact]
        public async Task Ex3_Rows_are_written_in_batches_of_the_given_size()
        {
            var report = await new BulkLoader<int>(100, Write).LoadAsync(Enumerable.Range(1, 250).ToList());

            Assert.Equal(250, report.Written);
            Assert.Empty(report.Rejected);
            Assert.Equal(new[] { 100, 100, 50 }, _calls.Select(call => call.Count).ToArray());
        }

        [Fact]
        public async Task Ex3_The_rows_arrive_in_their_original_order()
        {
            await new BulkLoader<int>(100, Write).LoadAsync(Enumerable.Range(1, 250).ToList());

            Assert.Equal(Enumerable.Range(1, 250), _stored);
        }

        [Fact]
        public async Task Ex3_No_rows_means_no_round_trip()
        {
            var report = await new BulkLoader<int>(100, Write).LoadAsync(new List<int>());

            Assert.Equal(0, report.Written);
            Assert.Empty(_calls);
        }

        [Fact]
        public async Task Ex3_One_bad_row_is_found_and_everything_else_is_written()
        {
            var rows = Enumerable.Range(1, 1000).ToList();
            rows[636] = -1;

            var report = await new BulkLoader<int>(100, Write).LoadAsync(rows);

            Assert.Equal(999, report.Written);
            Assert.Equal(new[] { -1 }, report.Rejected);
            Assert.Equal(999, _stored.Count);
            Assert.DoesNotContain(-1, _stored);
        }

        [Fact]
        public async Task Ex3_Finding_it_takes_a_handful_of_round_trips_not_a_hundred()
        {
            var rows = Enumerable.Range(1, 1000).ToList();
            rows[636] = -1;

            await new BulkLoader<int>(100, Write).LoadAsync(rows);

            // 10 batches, plus halving one batch of 100 down to the bad row: 100 -> 50 -> 25 -> ... about 14 more.
            Assert.InRange(_calls.Count, 11, 30);
        }

        [Fact]
        public async Task Ex3_Several_bad_rows_are_all_found_in_their_original_order()
        {
            var rows = Enumerable.Range(1, 400).ToList();
            rows[3] = -4;
            rows[150] = -151;
            rows[151] = -152;
            rows[399] = -400;

            var report = await new BulkLoader<int>(100, Write).LoadAsync(rows);

            Assert.Equal(new[] { -4, -151, -152, -400 }, report.Rejected);
            Assert.Equal(396, report.Written);
            Assert.Equal(396, _stored.Count);
        }

        [Fact]
        public async Task Ex3_A_batch_of_one_bad_row_is_rejected_without_further_splitting()
        {
            var report = await new BulkLoader<int>(100, Write).LoadAsync(new List<int> { -1 });

            Assert.Equal(new[] { -1 }, report.Rejected);
            Assert.Single(_calls);
        }

        [Fact]
        public async Task Ex3_The_first_half_is_tried_before_the_second()
        {
            await new BulkLoader<int>(4, Write).LoadAsync(new List<int> { 1, 2, -3, 4 });

            Assert.Equal(
                new[] { "1,2,-3,4", "1,2", "-3,4", "-3", "4" },
                _calls.Select(call => string.Join(",", call)).ToArray());
            Assert.Equal(new[] { 1, 2, 4 }, _stored);
        }

        [Fact]
        public async Task Ex3_A_failure_that_is_not_about_the_data_is_not_split_and_not_swallowed()
        {
            var attempts = 0;
            var loader = new BulkLoader<int>(100, batch =>
            {
                attempts++;
                throw new TimeoutException("The server did not answer.");
            });

            await Assert.ThrowsAsync<TimeoutException>(() => loader.LoadAsync(Enumerable.Range(1, 250).ToList()));

            Assert.Equal(1, attempts);                                        // halving a batch does not bring a server back
        }
    }

    public class Ex4_PagingTests
    {
        private PagedReader<Product> Reader(FakeProductTable table, int pageSize)
        {
            return new PagedReader<Product>(table.GetPageAfterAsync, product => product.Id, pageSize);
        }

        private static Func<IReadOnlyList<Product>, Task> Collect(List<int> seen, Action<IReadOnlyList<Product>> also = null)
        {
            return page =>
            {
                seen.AddRange(page.Select(product => product.Id));
                if (also != null) also(page);
                return Task.FromResult(true);
            };
        }

        [Fact]
        public async Task Ex4_Every_row_is_handled_once_in_key_order()
        {
            var table = new FakeProductTable(Enumerable.Range(1, 25));
            var seen = new List<int>();

            var total = await Reader(table, 10).ForEachPageAsync(Collect(seen));

            Assert.Equal(25, total);
            Assert.Equal(Enumerable.Range(1, 25), seen);
        }

        [Fact]
        public async Task Ex4_Pages_have_the_requested_size_and_the_last_one_is_shorter()
        {
            var table = new FakeProductTable(Enumerable.Range(1, 25));
            var sizes = new List<int>();

            await Reader(table, 10).ForEachPageAsync(page =>
            {
                sizes.Add(page.Count);
                return Task.FromResult(true);
            });

            Assert.Equal(new[] { 10, 10, 5 }, sizes);
        }

        [Fact]
        public async Task Ex4_A_short_page_ends_the_reading_without_another_round_trip()
        {
            var table = new FakeProductTable(Enumerable.Range(1, 25));

            await Reader(table, 10).ForEachPageAsync(Collect(new List<int>()));

            Assert.Equal(3, table.RoundTrips);
        }

        [Fact]
        public async Task Ex4_When_the_last_page_is_full_one_more_question_is_needed()
        {
            var table = new FakeProductTable(Enumerable.Range(1, 20));
            var seen = new List<int>();

            var total = await Reader(table, 10).ForEachPageAsync(Collect(seen));

            Assert.Equal(20, total);
            Assert.Equal(3, table.RoundTrips);                                // 10, 10, and an empty page
        }

        [Fact]
        public async Task Ex4_An_empty_table_is_one_question_and_no_work()
        {
            var table = new FakeProductTable(new int[0]);
            var handled = 0;

            var total = await Reader(table, 10).ForEachPageAsync(page =>
            {
                handled++;
                return Task.FromResult(true);
            });

            Assert.Equal(0, total);
            Assert.Equal(0, handled);
            Assert.Equal(1, table.RoundTrips);
        }

        [Fact]
        public async Task Ex4_Keys_do_not_have_to_be_consecutive()
        {
            var ids = new[] { 3, 7, 8, 20, 21, 500, 1001 };
            var table = new FakeProductTable(ids);
            var seen = new List<int>();

            await Reader(table, 3).ForEachPageAsync(Collect(seen));

            Assert.Equal(ids, seen);
        }

        [Fact]
        public async Task Ex4_A_row_deleted_while_reading_does_not_make_another_row_disappear()
        {
            // With OFFSET paging, deleting a row that was already read shifts everything up by one,
            // and the first row of the next page is silently skipped.
            var table = new FakeProductTable(Enumerable.Range(1, 30));
            var seen = new List<int>();
            var deleted = false;

            await Reader(table, 10).ForEachPageAsync(Collect(seen, page =>
            {
                if (deleted) return;
                deleted = true;
                table.Delete(1);
            }));

            Assert.Equal(Enumerable.Range(1, 30), seen);
        }

        [Fact]
        public async Task Ex4_A_row_inserted_behind_the_reader_does_not_make_a_row_appear_twice()
        {
            var table = new FakeProductTable(Enumerable.Range(10, 30));       // ids 10..39
            var seen = new List<int>();
            var inserted = false;

            await Reader(table, 10).ForEachPageAsync(Collect(seen, page =>
            {
                if (inserted) return;
                inserted = true;
                table.Insert(5);                                              // lands BEFORE everything already read
            }));

            Assert.Equal(Enumerable.Range(10, 30), seen);
        }

        [Fact]
        public async Task Ex4_The_next_page_is_not_fetched_before_the_current_one_is_handled()
        {
            var table = new FakeProductTable(Enumerable.Range(1, 30));
            var roundTripsWhenHandling = new List<int>();

            await Reader(table, 10).ForEachPageAsync(page =>
            {
                roundTripsWhenHandling.Add(table.RoundTrips);
                return Task.FromResult(true);
            });

            Assert.Equal(new[] { 1, 2, 3 }, roundTripsWhenHandling);          // one page in memory at a time
        }

        [Fact]
        public async Task Ex4_An_error_in_the_handler_stops_the_reading()
        {
            var table = new FakeProductTable(Enumerable.Range(1, 30));

            await Assert.ThrowsAsync<InvalidOperationException>(() => Reader(table, 10).ForEachPageAsync(page =>
            {
                throw new InvalidOperationException("could not process this page");
            }));

            Assert.Equal(1, table.RoundTrips);
        }
    }

    public class Ex5_TtlCacheTests
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 5, 6, 0, 0, DateTimeKind.Utc);

        private readonly TtlCache<string, string> _cache = new TtlCache<string, string>(TimeSpan.FromMinutes(5));
        private int _loads;

        private string Load(string key)
        {
            _loads++;
            return key + " v" + _loads;
        }

        [Fact]
        public void Ex5_The_first_request_loads_the_value()
        {
            Assert.Equal("recipe-7 v1", _cache.GetOrAdd("recipe-7", Load, Now));
            Assert.Equal(1, _loads);
        }

        [Fact]
        public void Ex5_The_second_request_is_answered_from_the_cache()
        {
            _cache.GetOrAdd("recipe-7", Load, Now);

            Assert.Equal("recipe-7 v1", _cache.GetOrAdd("recipe-7", Load, Now.AddMinutes(4)));
            Assert.Equal(1, _loads);
        }

        [Fact]
        public void Ex5_Each_key_has_its_own_entry()
        {
            _cache.GetOrAdd("recipe-7", Load, Now);

            Assert.Equal("recipe-8 v2", _cache.GetOrAdd("recipe-8", Load, Now));
            Assert.Equal("recipe-7 v1", _cache.GetOrAdd("recipe-7", Load, Now));
        }

        [Fact]
        public void Ex5_After_the_time_to_live_the_value_is_loaded_again()
        {
            _cache.GetOrAdd("recipe-7", Load, Now);

            Assert.Equal("recipe-7 v2", _cache.GetOrAdd("recipe-7", Load, Now.AddMinutes(6)));
        }

        [Fact]
        public void Ex5_Exactly_at_the_expiry_time_the_value_counts_as_expired()
        {
            _cache.GetOrAdd("recipe-7", Load, Now);

            Assert.Equal("recipe-7 v1", _cache.GetOrAdd("recipe-7", Load, Now.AddMinutes(5).AddTicks(-1)));
            Assert.Equal("recipe-7 v2", _cache.GetOrAdd("recipe-7", Load, Now.AddMinutes(5)));
        }

        [Fact]
        public void Ex5_A_reloaded_value_gets_a_full_new_lifetime()
        {
            _cache.GetOrAdd("recipe-7", Load, Now);
            _cache.GetOrAdd("recipe-7", Load, Now.AddMinutes(6));             // reloaded here

            Assert.Equal("recipe-7 v2", _cache.GetOrAdd("recipe-7", Load, Now.AddMinutes(10)));
            Assert.Equal(2, _loads);
        }

        [Fact]
        public void Ex5_Reading_does_not_extend_the_lifetime()
        {
            _cache.GetOrAdd("recipe-7", Load, Now);
            _cache.GetOrAdd("recipe-7", Load, Now.AddMinutes(4));             // a hit, shortly before the end

            Assert.Equal("recipe-7 v2", _cache.GetOrAdd("recipe-7", Load, Now.AddMinutes(5)));
        }

        [Fact]
        public void Ex5_Invalidate_forces_a_reload()
        {
            _cache.GetOrAdd("recipe-7", Load, Now);

            _cache.Invalidate("recipe-7");

            Assert.Equal("recipe-7 v2", _cache.GetOrAdd("recipe-7", Load, Now.AddSeconds(1)));
        }

        [Fact]
        public void Ex5_Invalidate_touches_only_that_key_and_accepts_unknown_keys()
        {
            _cache.GetOrAdd("recipe-7", Load, Now);
            _cache.GetOrAdd("recipe-8", Load, Now);

            _cache.Invalidate("recipe-7");
            _cache.Invalidate("never-seen");

            Assert.Equal("recipe-8 v2", _cache.GetOrAdd("recipe-8", Load, Now));
        }

        [Fact]
        public void Ex5_Hits_and_misses_are_counted()
        {
            _cache.GetOrAdd("a", Load, Now);
            _cache.GetOrAdd("a", Load, Now);
            _cache.GetOrAdd("a", Load, Now);
            _cache.GetOrAdd("b", Load, Now);

            Assert.Equal(2, _cache.Hits);
            Assert.Equal(2, _cache.Misses);
        }

        [Fact]
        public void Ex5_A_failed_load_is_not_cached()
        {
            Assert.Throws<TimeoutException>(() => _cache.GetOrAdd("recipe-7", key => { throw new TimeoutException(); }, Now));

            Assert.Equal("recipe-7 v1", _cache.GetOrAdd("recipe-7", Load, Now));
            Assert.Equal(1, _cache.Misses);
        }

        [Fact]
        public void Ex5_A_null_value_is_cached_like_any_other()
        {
            var loads = 0;
            Func<string, string> notFound = key => { loads++; return null; };

            Assert.Null(_cache.GetOrAdd("unknown-recipe", notFound, Now));
            Assert.Null(_cache.GetOrAdd("unknown-recipe", notFound, Now));

            Assert.Equal(1, loads);                                           // "there is no such thing" is an answer worth remembering too
        }

        [Fact]
        public async Task Ex5_A_slow_load_for_one_key_does_not_block_another_key()
        {
            var slowStarted = new TaskCompletionSource<bool>();
            var release = new ManualResetEventSlim();

            var slow = Task.Run(() => _cache.GetOrAdd("slow", key =>
            {
                slowStarted.TrySetResult(true);
                release.Wait(TimeSpan.FromSeconds(10));
                return "slow value";
            }, Now));

            // If GetOrAdd fails at once, 'slow' ends before the loader ever starts: report that instead of waiting for ever.
            if (await Task.WhenAny(slowStarted.Task, slow) == slow) await slow;

            var fast = Task.Run(() => _cache.GetOrAdd("fast", key => "fast value", Now));
            var winner = await Task.WhenAny(fast, Task.Delay(TimeSpan.FromSeconds(5)));

            release.Set();

            Assert.True(winner == fast, "GetOrAdd for 'fast' waited for the load of 'slow'. Call load outside the lock.");
            Assert.Equal("slow value", await slow);
        }
    }

    public class Ex6_StaleOnErrorTests
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 5, 6, 0, 0, DateTimeKind.Utc);

        private readonly StaleOnErrorCache<string, string> _cache =
            new StaleOnErrorCache<string, string>(TimeSpan.FromMinutes(5), TimeSpan.FromHours(8));

        private int _loads;
        private bool _erpIsDown;

        private Task<string> Load(string key)
        {
            _loads++;
            if (_erpIsDown)
            {
                var source = new TaskCompletionSource<string>();
                source.SetException(new TimeoutException("The ERP did not answer."));
                return source.Task;
            }

            return Task.FromResult(key + " v" + _loads);
        }

        [Fact]
        public async Task Ex6_The_first_request_loads_and_says_so()
        {
            var result = await _cache.GetAsync("recipe-7", Load, Now);

            Assert.Equal("recipe-7 v1", result.Value);
            Assert.Equal(CacheSource.Loaded, result.Source);
            Assert.Equal(Now, result.LoadedAt);
        }

        [Fact]
        public async Task Ex6_A_fresh_value_comes_from_the_cache_without_a_load()
        {
            await _cache.GetAsync("recipe-7", Load, Now);

            var result = await _cache.GetAsync("recipe-7", Load, Now.AddMinutes(4));

            Assert.Equal("recipe-7 v1", result.Value);
            Assert.Equal(CacheSource.Cache, result.Source);
            Assert.Equal(Now, result.LoadedAt);                               // when it was read from the ERP, not when you asked
            Assert.Equal(1, _loads);
        }

        [Fact]
        public async Task Ex6_A_value_that_is_no_longer_fresh_is_loaded_again()
        {
            await _cache.GetAsync("recipe-7", Load, Now);

            var result = await _cache.GetAsync("recipe-7", Load, Now.AddMinutes(5));

            Assert.Equal("recipe-7 v2", result.Value);
            Assert.Equal(CacheSource.Loaded, result.Source);
            Assert.Equal(Now.AddMinutes(5), result.LoadedAt);
        }

        [Fact]
        public async Task Ex6_When_the_owner_is_down_the_last_known_value_is_served_and_marked_stale()
        {
            await _cache.GetAsync("recipe-7", Load, Now);
            _erpIsDown = true;

            var result = await _cache.GetAsync("recipe-7", Load, Now.AddHours(2));

            Assert.Equal("recipe-7 v1", result.Value);
            Assert.Equal(CacheSource.Stale, result.Source);
            Assert.Equal(Now, result.LoadedAt);                               // two hours old, and the caller can see that
        }

        [Fact]
        public async Task Ex6_While_the_owner_is_down_every_request_still_tries_it()
        {
            await _cache.GetAsync("recipe-7", Load, Now);
            _erpIsDown = true;

            await _cache.GetAsync("recipe-7", Load, Now.AddHours(1));
            await _cache.GetAsync("recipe-7", Load, Now.AddHours(2));

            Assert.Equal(3, _loads);                                          // a stale answer does not make the entry fresh again
        }

        [Fact]
        public async Task Ex6_When_the_owner_is_back_the_value_is_fresh_again()
        {
            await _cache.GetAsync("recipe-7", Load, Now);
            _erpIsDown = true;
            await _cache.GetAsync("recipe-7", Load, Now.AddHours(2));
            _erpIsDown = false;

            var result = await _cache.GetAsync("recipe-7", Load, Now.AddHours(3));

            Assert.Equal("recipe-7 v3", result.Value);
            Assert.Equal(CacheSource.Loaded, result.Source);

            var again = await _cache.GetAsync("recipe-7", Load, Now.AddHours(3).AddMinutes(1));
            Assert.Equal(CacheSource.Cache, again.Source);
        }

        [Fact]
        public async Task Ex6_A_value_that_is_too_old_is_not_served_even_in_an_outage()
        {
            await _cache.GetAsync("recipe-7", Load, Now);
            _erpIsDown = true;

            await Assert.ThrowsAsync<TimeoutException>(() => _cache.GetAsync("recipe-7", Load, Now.AddHours(8)));
        }

        [Fact]
        public async Task Ex6_Just_inside_the_limit_it_is_still_served()
        {
            await _cache.GetAsync("recipe-7", Load, Now);
            _erpIsDown = true;

            var result = await _cache.GetAsync("recipe-7", Load, Now.AddHours(8).AddTicks(-1));

            Assert.Equal(CacheSource.Stale, result.Source);
        }

        [Fact]
        public async Task Ex6_With_nothing_in_the_cache_an_outage_is_an_error()
        {
            _erpIsDown = true;

            var error = await Assert.ThrowsAsync<TimeoutException>(() => _cache.GetAsync("recipe-7", Load, Now));

            Assert.Equal("The ERP did not answer.", error.Message);
        }

        [Fact]
        public async Task Ex6_A_failed_load_stores_nothing()
        {
            _erpIsDown = true;
            await Assert.ThrowsAsync<TimeoutException>(() => _cache.GetAsync("recipe-7", Load, Now));
            _erpIsDown = false;

            var result = await _cache.GetAsync("recipe-7", Load, Now);

            Assert.Equal(CacheSource.Loaded, result.Source);
        }

        [Fact]
        public async Task Ex6_Keys_do_not_share_their_values()
        {
            await _cache.GetAsync("recipe-7", Load, Now);
            _erpIsDown = true;

            await Assert.ThrowsAsync<TimeoutException>(() => _cache.GetAsync("recipe-8", Load, Now.AddHours(1)));
        }
    }

    public class Ex7_BatchLoaderTests
    {
        private readonly FakeProductTable _table = new FakeProductTable(Enumerable.Range(1, 50));

        private BatchLoader<int, Product> Loader()
        {
            return new BatchLoader<int, Product>(_table.GetByIdsAsync);
        }

        // Awaits a task, but gives up after five seconds, so that a promise nobody keeps fails the test instead of hanging it.
        private static async Task<T> Soon<T>(Task<T> task)
        {
            if (await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(5))) != task)
            {
                throw new TimeoutException("This task was never completed. Does DispatchAsync complete every waiting task?");
            }

            return await task;
        }

        [Fact]
        public void Ex7_Asking_for_a_value_fetches_nothing_yet()
        {
            var loader = Loader();

            var task = loader.LoadAsync(7);

            Assert.False(task.IsCompleted);
            Assert.Equal(0, _table.RoundTrips);
        }

        [Fact]
        public async Task Ex7_Dispatch_fetches_everything_that_was_asked_for_in_one_round_trip()
        {
            var loader = Loader();
            var seven = loader.LoadAsync(7);
            var eight = loader.LoadAsync(8);
            var nine = loader.LoadAsync(9);

            await loader.DispatchAsync();

            Assert.Equal(1, _table.RoundTrips);
            Assert.Equal(new[] { 7, 8, 9 }, _table.BatchCalls[0].OrderBy(id => id).ToArray());
            Assert.Equal("product 7", (await Soon(seven)).Name);
            Assert.Equal("product 8", (await Soon(eight)).Name);
            Assert.Equal("product 9", (await Soon(nine)).Name);
        }

        [Fact]
        public async Task Ex7_The_same_key_asked_twice_is_fetched_once_and_shares_one_task()
        {
            var loader = Loader();

            var first = loader.LoadAsync(7);
            var second = loader.LoadAsync(7);
            await loader.DispatchAsync();

            Assert.Same(first, second);
            Assert.Equal(new[] { 7 }, _table.BatchCalls[0].ToArray());
        }

        [Fact]
        public async Task Ex7_It_turns_N_plus_one_queries_into_one()
        {
            // 40 order lines that refer to only 5 different products.
            var productIds = Enumerable.Range(0, 40).Select(line => 1 + line % 5).ToList();
            var loader = Loader();

            var tasks = productIds.Select(id => loader.LoadAsync(id)).ToList();
            await loader.DispatchAsync();
            var products = await Soon(Task.WhenAll(tasks));

            Assert.Equal(1, _table.RoundTrips);
            Assert.Equal(5, _table.BatchCalls[0].Count);
            Assert.Equal(productIds, products.Select(product => product.Id));
        }

        [Fact]
        public async Task Ex7_Dispatch_with_nothing_waiting_does_not_call_the_database()
        {
            await Loader().DispatchAsync();

            Assert.Equal(0, _table.RoundTrips);
        }

        [Fact]
        public async Task Ex7_A_second_dispatch_fetches_only_what_was_asked_since_the_first()
        {
            var loader = Loader();
            var first = loader.LoadAsync(7);
            await loader.DispatchAsync();

            var second = loader.LoadAsync(8);
            await loader.DispatchAsync();
            await loader.DispatchAsync();

            Assert.Equal(2, _table.RoundTrips);
            Assert.Equal(new[] { 8 }, _table.BatchCalls[1].ToArray());
            Assert.Equal(7, (await Soon(first)).Id);
            Assert.Equal(8, (await Soon(second)).Id);
        }

        [Fact]
        public async Task Ex7_A_key_that_does_not_exist_fails_only_its_own_task()
        {
            var loader = Loader();
            var known = loader.LoadAsync(7);
            var unknown = loader.LoadAsync(999);

            await loader.DispatchAsync();

            Assert.Equal("product 7", (await Soon(known)).Name);
            var error = await Assert.ThrowsAsync<KeyNotFoundException>(() => Soon(unknown));
            Assert.Contains("999", error.Message);
        }

        [Fact]
        public async Task Ex7_When_the_fetch_fails_every_waiting_task_gets_the_error()
        {
            _table.IsDown = true;
            var loader = Loader();
            var seven = loader.LoadAsync(7);
            var eight = loader.LoadAsync(8);

            await loader.DispatchAsync();                                     // must not throw by itself

            await Assert.ThrowsAsync<TimeoutException>(() => Soon(seven));
            await Assert.ThrowsAsync<TimeoutException>(() => Soon(eight));
        }

        [Fact]
        public async Task Ex7_After_a_failed_fetch_the_loader_can_be_used_again()
        {
            _table.IsDown = true;
            var loader = Loader();
            var failed = loader.LoadAsync(7);
            await loader.DispatchAsync();
            await Assert.ThrowsAsync<TimeoutException>(() => Soon(failed));

            _table.IsDown = false;
            var retried = loader.LoadAsync(7);
            await loader.DispatchAsync();

            Assert.NotSame(failed, retried);
            Assert.Equal("product 7", (await Soon(retried)).Name);
        }

        [Fact]
        public async Task Ex7_Keys_asked_for_while_a_fetch_is_running_wait_for_the_next_dispatch()
        {
            BatchLoader<int, Product> loader = null;
            Task<Product> late = null;
            loader = new BatchLoader<int, Product>(ids =>
            {
                if (late == null) late = loader.LoadAsync(9);                 // somebody asks while the first fetch is under way
                return _table.GetByIdsAsync(ids);
            });
            var seven = loader.LoadAsync(7);

            await loader.DispatchAsync();

            Assert.Equal("product 7", (await Soon(seven)).Name);
            Assert.False(late.IsCompleted);

            await loader.DispatchAsync();

            Assert.Equal("product 9", (await Soon(late)).Name);
            Assert.Equal(new[] { 9 }, _table.BatchCalls[1].ToArray());
        }
    }
}
