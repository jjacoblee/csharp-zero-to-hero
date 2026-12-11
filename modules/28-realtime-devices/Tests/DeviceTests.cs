using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using M28.Devices.Support;
using Xunit;
#if USE_SOLUTIONS
using M28.Devices.Solutions;
#else
using M28.Devices.Exercises;
#endif

namespace M28.Devices.Tests
{
    public class Ex1_TopicFilterTests
    {
        [Theory]
        [InlineData("plant1/line3/press7/temperature", "plant1/line3/press7/temperature")]
        [InlineData("a", "a")]
        public void Ex1_A_filter_without_wildcards_matches_the_same_topic(string filter, string topic)
        {
            Assert.True(TopicFilter.Matches(filter, topic));
        }

        [Theory]
        [InlineData("plant1/line3", "plant1/line4")]
        [InlineData("plant1/line3", "plant1")]
        [InlineData("plant1", "plant1/line3")]
        [InlineData("plant1/line3", "plant1/line3/press7")]
        public void Ex1_A_filter_without_wildcards_matches_nothing_else(string filter, string topic)
        {
            Assert.False(TopicFilter.Matches(filter, topic));
        }

        [Fact]
        public void Ex1_Upper_and_lower_case_are_different()
        {
            Assert.False(TopicFilter.Matches("plant1/Line3", "plant1/line3"));
        }

        [Theory]
        [InlineData("plant1/+/press7/temperature", "plant1/line3/press7/temperature")]
        [InlineData("plant1/+/press7/temperature", "plant1/line9/press7/temperature")]
        [InlineData("+/+", "a/b")]
        [InlineData("plant1/line3/+", "plant1/line3/press7")]
        public void Ex1_Plus_matches_exactly_one_level(string filter, string topic)
        {
            Assert.True(TopicFilter.Matches(filter, topic));
        }

        [Theory]
        [InlineData("plant1/+/temperature", "plant1/line3/press7/temperature")]
        [InlineData("plant1/+", "plant1")]
        [InlineData("plant1/+", "plant1/line3/press7")]
        [InlineData("+", "a/b")]
        public void Ex1_Plus_does_not_match_two_levels_or_none(string filter, string topic)
        {
            Assert.False(TopicFilter.Matches(filter, topic));
        }

        [Theory]
        [InlineData("plant1/#", "plant1/line3")]
        [InlineData("plant1/#", "plant1/line3/press7/temperature")]
        [InlineData("#", "anything/at/all")]
        [InlineData("plant1/+/press7/#", "plant1/line3/press7/alarms/high")]
        public void Ex1_Hash_matches_everything_below(string filter, string topic)
        {
            Assert.True(TopicFilter.Matches(filter, topic));
        }

        [Fact]
        public void Ex1_Hash_also_matches_the_level_above_it()
        {
            Assert.True(TopicFilter.Matches("plant1/#", "plant1"));
        }

        [Fact]
        public void Ex1_Hash_does_not_rescue_a_level_that_differs_before_it()
        {
            Assert.False(TopicFilter.Matches("plant1/#", "plant2/line3"));
        }

        [Fact]
        public void Ex1_Hash_is_only_valid_as_the_last_level()
        {
            Assert.False(TopicFilter.Matches("plant1/#/temperature", "plant1/line3/temperature"));
        }

        [Theory]
        [InlineData("#", "$SYS/broker/uptime")]
        [InlineData("+/broker/uptime", "$SYS/broker/uptime")]
        public void Ex1_Wildcards_at_the_start_do_not_match_the_brokers_own_topics(string filter, string topic)
        {
            Assert.False(TopicFilter.Matches(filter, topic));
        }

        [Fact]
        public void Ex1_The_brokers_own_topics_can_be_asked_for_by_name()
        {
            Assert.True(TopicFilter.Matches("$SYS/#", "$SYS/broker/uptime"));
        }
    }

    public class Ex2_ModbusRtuTests
    {
        [Fact]
        public void Ex2_The_checksum_of_a_known_request()
        {
            // The request "device 1, read 1 register from address 0" ends in the bytes 84 0A on the wire.
            var crc = ModbusRtu.Crc16(new byte[] { 0x01, 0x03, 0x00, 0x00, 0x00, 0x01 }, 6);

            Assert.Equal((ushort)0x0A84, crc);
        }

        [Fact]
        public void Ex2_The_checksum_of_the_textbook_request()
        {
            var crc = ModbusRtu.Crc16(new byte[] { 0x11, 0x03, 0x00, 0x6B, 0x00, 0x03 }, 6);

            Assert.Equal((ushort)0x8776, crc);
        }

        [Fact]
        public void Ex2_The_checksum_only_covers_the_first_count_bytes()
        {
            var longer = new byte[] { 0x01, 0x03, 0x00, 0x00, 0x00, 0x01, 0xEE, 0xEE };

            Assert.Equal((ushort)0x0A84, ModbusRtu.Crc16(longer, 6));
        }

        [Fact]
        public void Ex2_The_checksum_of_nothing_is_the_start_value()
        {
            Assert.Equal((ushort)0xFFFF, ModbusRtu.Crc16(new byte[0], 0));
        }

        [Fact]
        public void Ex2_One_changed_bit_changes_the_checksum()
        {
            var good = ModbusRtu.Crc16(new byte[] { 0x01, 0x03, 0x00, 0x00, 0x00, 0x01 }, 6);
            var flipped = ModbusRtu.Crc16(new byte[] { 0x01, 0x03, 0x00, 0x00, 0x00, 0x03 }, 6);

            Assert.NotEqual(good, flipped);
        }

        [Fact]
        public void Ex2_A_request_for_one_register()
        {
            var frame = ModbusRtu.BuildReadHoldingRegisters(1, 0, 1);

            Assert.Equal(new byte[] { 0x01, 0x03, 0x00, 0x00, 0x00, 0x01, 0x84, 0x0A }, frame);
        }

        [Fact]
        public void Ex2_A_request_for_ten_registers()
        {
            var frame = ModbusRtu.BuildReadHoldingRegisters(1, 0, 10);

            Assert.Equal(new byte[] { 0x01, 0x03, 0x00, 0x00, 0x00, 0x0A, 0xC5, 0xCD }, frame);
        }

        [Fact]
        public void Ex2_The_textbook_request()
        {
            var frame = ModbusRtu.BuildReadHoldingRegisters(0x11, 0x006B, 3);

            Assert.Equal(new byte[] { 0x11, 0x03, 0x00, 0x6B, 0x00, 0x03, 0x76, 0x87 }, frame);
        }

        [Fact]
        public void Ex2_Addresses_above_255_put_the_high_byte_first()
        {
            var frame = ModbusRtu.BuildReadHoldingRegisters(7, 0x1234, 2);

            Assert.Equal(8, frame.Length);
            Assert.Equal(0x12, frame[2]);
            Assert.Equal(0x34, frame[3]);
        }

        [Fact]
        public void Ex2_A_frame_checks_out_when_the_checksum_runs_over_all_of_it()
        {
            // A property of this checksum: computed over the frame INCLUDING its own CRC, the result is 0.
            var frame = ModbusRtu.BuildReadHoldingRegisters(9, 4000, 125);

            Assert.Equal((ushort)0, ModbusRtu.Crc16(frame, 8));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(126)]
        [InlineData(2000)]
        public void Ex2_A_count_outside_1_to_125_is_refused(int count)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ModbusRtu.BuildReadHoldingRegisters(1, 0, (ushort)count));
        }
    }

    public class Ex3_ModbusResponseTests
    {
        [Fact]
        public void Ex3_Two_registers_are_read_high_byte_first()
        {
            var registers = ModbusResponse.ParseRegisters(new byte[] { 0x03, 0x04, 0x00, 0x0A, 0x01, 0x02 }, 2);

            Assert.Equal(new ushort[] { 10, 258 }, registers);
        }

        [Fact]
        public void Ex3_A_register_can_use_all_sixteen_bits()
        {
            var registers = ModbusResponse.ParseRegisters(new byte[] { 0x03, 0x02, 0xFF, 0xFE }, 1);

            Assert.Equal(new ushort[] { 65534 }, registers);
        }

        [Fact]
        public void Ex3_An_exception_answer_becomes_a_ModbusException_with_its_code()
        {
            var error = Assert.Throws<ModbusException>(() => ModbusResponse.ParseRegisters(new byte[] { 0x83, 0x02 }, 2));

            Assert.Equal(2, error.Code);
        }

        [Fact]
        public void Ex3_No_answer_at_all_is_a_frame_error()
        {
            Assert.Throws<ModbusFrameException>(() => ModbusResponse.ParseRegisters(null, 1));
        }

        [Theory]
        [InlineData(new byte[0])]
        [InlineData(new byte[] { 0x03 })]
        public void Ex3_Fewer_than_two_bytes_is_a_frame_error(byte[] pdu)
        {
            Assert.Throws<ModbusFrameException>(() => ModbusResponse.ParseRegisters(pdu, 1));
        }

        [Fact]
        public void Ex3_An_answer_to_another_function_is_a_frame_error()
        {
            Assert.Throws<ModbusFrameException>(() => ModbusResponse.ParseRegisters(new byte[] { 0x04, 0x02, 0x00, 0x01 }, 1));
        }

        [Fact]
        public void Ex3_Fewer_registers_than_asked_for_is_a_frame_error()
        {
            Assert.Throws<ModbusFrameException>(() => ModbusResponse.ParseRegisters(new byte[] { 0x03, 0x02, 0x00, 0x01 }, 2));
        }

        [Fact]
        public void Ex3_A_byte_count_that_does_not_fit_the_length_is_a_frame_error()
        {
            // Says 4 data bytes, carries 3: the end was cut off on the wire.
            Assert.Throws<ModbusFrameException>(() => ModbusResponse.ParseRegisters(new byte[] { 0x03, 0x04, 0x00, 0x0A, 0x01 }, 2));
        }

        [Fact]
        public void Ex3_Extra_bytes_at_the_end_are_a_frame_error()
        {
            Assert.Throws<ModbusFrameException>(() => ModbusResponse.ParseRegisters(new byte[] { 0x03, 0x02, 0x00, 0x0A, 0x99 }, 1));
        }

        [Fact]
        public void Ex3_Two_registers_make_a_float_high_word_first()
        {
            Assert.Equal(25.0f, ModbusResponse.ToSingle(0x41C8, 0x0000, WordOrder.HighWordFirst));
            Assert.Equal(-1.5f, ModbusResponse.ToSingle(0xBFC0, 0x0000, WordOrder.HighWordFirst));
        }

        [Fact]
        public void Ex3_Two_registers_make_a_float_low_word_first()
        {
            Assert.Equal(25.0f, ModbusResponse.ToSingle(0x0000, 0x41C8, WordOrder.LowWordFirst));
        }

        [Fact]
        public void Ex3_Both_words_take_part_in_the_value()
        {
            Assert.Equal(123.456f, ModbusResponse.ToSingle(0x42F6, 0xE979, WordOrder.HighWordFirst));
            Assert.Equal(123.456f, ModbusResponse.ToSingle(0xE979, 0x42F6, WordOrder.LowWordFirst));
        }

        [Fact]
        public void Ex3_The_wrong_word_order_gives_a_wrong_number_not_an_error()
        {
            var wrong = ModbusResponse.ToSingle(0x42F6, 0xE979, WordOrder.LowWordFirst);

            Assert.NotEqual(123.456f, wrong);
        }
    }

    public class Ex4_ReportByExceptionTests
    {
        private static readonly DateTime Start = new DateTime(2026, 3, 2, 6, 0, 0, DateTimeKind.Utc);

        private static ReportByException NewFilter()
        {
            return new ReportByException(0.5, TimeSpan.FromSeconds(60));
        }

        [Fact]
        public void Ex4_The_first_value_is_always_reported()
        {
            Assert.True(NewFilter().ShouldReport(20.0, Start));
        }

        [Fact]
        public void Ex4_The_same_value_again_is_not_reported()
        {
            var filter = NewFilter();
            filter.ShouldReport(20.0, Start);

            Assert.False(filter.ShouldReport(20.0, Start.AddSeconds(1)));
        }

        [Fact]
        public void Ex4_A_change_smaller_than_the_deadband_is_not_reported()
        {
            var filter = NewFilter();
            filter.ShouldReport(20.0, Start);

            Assert.False(filter.ShouldReport(20.4, Start.AddSeconds(1)));
            Assert.False(filter.ShouldReport(19.7, Start.AddSeconds(2)));
        }

        [Fact]
        public void Ex4_A_change_of_exactly_the_deadband_is_reported()
        {
            var filter = NewFilter();
            filter.ShouldReport(20.0, Start);

            Assert.True(filter.ShouldReport(20.5, Start.AddSeconds(1)));
        }

        [Fact]
        public void Ex4_A_fall_counts_as_much_as_a_rise()
        {
            var filter = NewFilter();
            filter.ShouldReport(20.0, Start);

            Assert.True(filter.ShouldReport(19.0, Start.AddSeconds(1)));
        }

        [Fact]
        public void Ex4_Slow_drift_is_caught_because_it_is_measured_from_the_last_report()
        {
            // Each step is only 0.2, below the deadband. Compared with the previous READING nothing
            // would ever be reported. Compared with the last REPORT the third step is 0.6 away.
            var filter = NewFilter();
            filter.ShouldReport(20.0, Start);

            Assert.False(filter.ShouldReport(20.2, Start.AddSeconds(1)));
            Assert.False(filter.ShouldReport(20.4, Start.AddSeconds(2)));
            Assert.True(filter.ShouldReport(20.6, Start.AddSeconds(3)));
        }

        [Fact]
        public void Ex4_After_a_report_the_new_value_is_the_reference()
        {
            var filter = NewFilter();
            filter.ShouldReport(20.0, Start);
            filter.ShouldReport(21.0, Start.AddSeconds(1));

            Assert.False(filter.ShouldReport(21.3, Start.AddSeconds(2)));
            Assert.True(filter.ShouldReport(20.4, Start.AddSeconds(3)));
        }

        [Fact]
        public void Ex4_An_unchanged_value_is_reported_again_after_the_maximum_silence()
        {
            var filter = NewFilter();
            filter.ShouldReport(20.0, Start);

            Assert.False(filter.ShouldReport(20.0, Start.AddSeconds(59)));
            Assert.True(filter.ShouldReport(20.0, Start.AddSeconds(60)));
        }

        [Fact]
        public void Ex4_The_silence_is_measured_from_the_last_report()
        {
            var filter = NewFilter();
            filter.ShouldReport(20.0, Start);
            filter.ShouldReport(25.0, Start.AddSeconds(50));

            Assert.False(filter.ShouldReport(25.0, Start.AddSeconds(70)));
            Assert.True(filter.ShouldReport(25.0, Start.AddSeconds(110)));
        }

        [Fact]
        public void Ex4_A_steady_signal_read_ten_times_a_second_becomes_a_few_reports()
        {
            var filter = NewFilter();
            var reports = 0;

            for (var tick = 0; tick < 3000; tick++)
            {
                var value = 20.0 + (tick % 2) * 0.1;                         // noise of 0.1, far below the deadband
                if (filter.ShouldReport(value, Start.AddMilliseconds(100 * tick))) reports++;
            }

            Assert.Equal(5, reports);                                        // 300 seconds: at 0, 60, 120, 180 and 240
        }
    }

    public class Ex5_StoreAndForwardTests
    {
        private static readonly DateTime Start = new DateTime(2026, 3, 2, 6, 0, 0, DateTimeKind.Utc);

        private static Sample S(int n)
        {
            return new Sample("press7/temperature", n, Start.AddSeconds(n));
        }

        private static void RecordMany(StoreAndForward buffer, int from, int to)
        {
            for (var n = from; n <= to; n++) buffer.Record(S(n));
        }

        private static double[] Values(IEnumerable<Sample> samples)
        {
            return samples.Select(sample => sample.Value).ToArray();
        }

        [Fact]
        public void Ex5_Recording_puts_the_sample_in_the_store()
        {
            var store = new FakeBufferStore();
            var buffer = new StoreAndForward(store, 100);

            RecordMany(buffer, 1, 3);

            Assert.Equal(new double[] { 1, 2, 3 }, Values(store.Peek(10)));
            Assert.Equal(0, buffer.Dropped);
        }

        [Fact]
        public void Ex5_A_full_store_drops_the_oldest_sample_and_counts_it()
        {
            var store = new FakeBufferStore();
            var buffer = new StoreAndForward(store, 3);

            RecordMany(buffer, 1, 5);

            Assert.Equal(new double[] { 3, 4, 5 }, Values(store.Peek(10)));
            Assert.Equal(2, buffer.Dropped);
        }

        [Fact]
        public async Task Ex5_Flushing_sends_everything_in_batches_oldest_first()
        {
            var store = new FakeBufferStore();
            var uplink = new FakeUplink();
            var buffer = new StoreAndForward(store, 100);
            RecordMany(buffer, 1, 7);

            var delivered = await buffer.FlushAsync(uplink.SendAsync, 3);

            Assert.Equal(7, delivered);
            Assert.Equal(new[] { 3, 3, 1 }, uplink.Batches.Select(batch => batch.Count).ToArray());
            Assert.Equal(new double[] { 1, 2, 3, 4, 5, 6, 7 }, Values(uplink.Received));
            Assert.Equal(0, store.Count);
        }

        [Fact]
        public async Task Ex5_Flushing_an_empty_store_sends_nothing()
        {
            var uplink = new FakeUplink();
            var buffer = new StoreAndForward(new FakeBufferStore(), 100);

            var delivered = await buffer.FlushAsync(uplink.SendAsync, 3);

            Assert.Equal(0, delivered);
            Assert.Equal(0, uplink.Attempts);
        }

        [Fact]
        public async Task Ex5_While_the_link_is_down_nothing_is_lost_and_nothing_throws()
        {
            var store = new FakeBufferStore();
            var uplink = new FakeUplink { IsDown = true };
            var buffer = new StoreAndForward(store, 100);
            RecordMany(buffer, 1, 5);

            var delivered = await buffer.FlushAsync(uplink.SendAsync, 2);

            Assert.Equal(0, delivered);
            Assert.Equal(5, store.Count);
            Assert.Equal(1, uplink.Attempts);                                // one try, then stop. No hammering.
        }

        [Fact]
        public async Task Ex5_Recording_goes_on_while_the_link_is_down()
        {
            var store = new FakeBufferStore();
            var uplink = new FakeUplink { IsDown = true };
            var buffer = new StoreAndForward(store, 100);

            RecordMany(buffer, 1, 3);
            await buffer.FlushAsync(uplink.SendAsync, 10);
            RecordMany(buffer, 4, 6);

            Assert.Equal(6, store.Count);
        }

        [Fact]
        public async Task Ex5_When_the_link_comes_back_everything_arrives_in_order()
        {
            var store = new FakeBufferStore();
            var uplink = new FakeUplink { IsDown = true };
            var buffer = new StoreAndForward(store, 100);
            RecordMany(buffer, 1, 4);
            await buffer.FlushAsync(uplink.SendAsync, 3);
            RecordMany(buffer, 5, 8);

            uplink.IsDown = false;
            var delivered = await buffer.FlushAsync(uplink.SendAsync, 3);

            Assert.Equal(8, delivered);
            Assert.Equal(new double[] { 1, 2, 3, 4, 5, 6, 7, 8 }, Values(uplink.Received));
            Assert.Equal(0, store.Count);
        }

        [Fact]
        public async Task Ex5_A_link_that_breaks_half_way_keeps_the_rest_for_next_time()
        {
            var store = new FakeBufferStore();
            var uplink = new FakeUplink { BreaksAfter = 2 };
            var buffer = new StoreAndForward(store, 100);
            RecordMany(buffer, 1, 10);

            var first = await buffer.FlushAsync(uplink.SendAsync, 3);

            Assert.Equal(6, first);
            Assert.Equal(new double[] { 7, 8, 9, 10 }, Values(store.Peek(10)));

            uplink.IsDown = false;
            uplink.BreaksAfter = null;
            var second = await buffer.FlushAsync(uplink.SendAsync, 3);

            Assert.Equal(4, second);
            Assert.Equal(new double[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, Values(uplink.Received));
        }

        [Fact]
        public async Task Ex5_A_batch_is_removed_only_after_the_send_has_returned()
        {
            var store = new FakeBufferStore();
            var buffer = new StoreAndForward(store, 100);
            RecordMany(buffer, 1, 4);
            var countsDuringSend = new List<int>();

            await buffer.FlushAsync(batch =>
            {
                if (countsDuringSend.Count > 100) throw new InvalidOperationException("The loop does not come to an end.");
                countsDuringSend.Add(store.Count);                           // a power cut HERE must lose nothing
                return Task.FromResult(true);
            }, 2);

            Assert.Equal(new[] { 4, 2 }, countsDuringSend.ToArray());
        }

        [Fact]
        public async Task Ex5_Other_errors_are_not_swallowed()
        {
            var buffer = new StoreAndForward(new FakeBufferStore(), 100);
            RecordMany(buffer, 1, 2);

            await Assert.ThrowsAsync<InvalidOperationException>(() => buffer.FlushAsync(batch =>
            {
                throw new InvalidOperationException("A bug, not a broken link.");
            }, 10));
        }
    }

    public class Ex6_LineHubTests
    {
        private static async Task<T> Soon<T>(Task<T> task)
        {
            var first = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(5)));
            Assert.True(first == task, "The call did not finish within 5 seconds.");
            return await task;
        }

        [Fact]
        public void Ex6_Joining_puts_a_connection_in_a_group()
        {
            var hub = new LineHub();

            hub.Join(new FakeClient("c1"), "line-3");
            hub.Join(new FakeClient("c2"), "line-3");
            hub.Join(new FakeClient("c3"), "line-4");

            Assert.Equal(2, hub.CountIn("line-3"));
            Assert.Equal(1, hub.CountIn("line-4"));
            Assert.Equal(0, hub.CountIn("line-5"));
        }

        [Fact]
        public void Ex6_Joining_the_same_group_twice_counts_once()
        {
            var hub = new LineHub();
            var client = new FakeClient("c1");

            hub.Join(client, "line-3");
            hub.Join(client, "line-3");

            Assert.Equal(1, hub.CountIn("line-3"));
        }

        [Fact]
        public void Ex6_Disconnecting_removes_the_connection_from_every_group()
        {
            var hub = new LineHub();
            var client = new FakeClient("c1");
            hub.Join(client, "line-3");
            hub.Join(client, "line-4");
            hub.Join(new FakeClient("c2"), "line-3");

            hub.Disconnect("c1");

            Assert.Equal(1, hub.CountIn("line-3"));
            Assert.Equal(0, hub.CountIn("line-4"));
        }

        [Fact]
        public void Ex6_Disconnecting_an_unknown_connection_is_harmless()
        {
            var hub = new LineHub();
            hub.Join(new FakeClient("c1"), "line-3");

            hub.Disconnect("nobody");

            Assert.Equal(1, hub.CountIn("line-3"));
        }

        [Fact]
        public async Task Ex6_Publishing_reaches_everyone_in_the_group_and_nobody_else()
        {
            var hub = new LineHub();
            var a = new FakeClient("a");
            var b = new FakeClient("b");
            var other = new FakeClient("other");
            hub.Join(a, "line-3");
            hub.Join(b, "line-3");
            hub.Join(other, "line-4");

            var delivered = await Soon(hub.PublishAsync("line-3", "press7 temperature 81.5"));

            Assert.Equal(2, delivered);
            Assert.Equal(new[] { "press7 temperature 81.5" }, a.Received.ToArray());
            Assert.Equal(new[] { "press7 temperature 81.5" }, b.Received.ToArray());
            Assert.Empty(other.Received);
        }

        [Fact]
        public async Task Ex6_Publishing_to_a_group_nobody_joined_delivers_to_nobody()
        {
            var hub = new LineHub();

            Assert.Equal(0, await Soon(hub.PublishAsync("line-9", "hello")));
        }

        [Fact]
        public async Task Ex6_A_dead_connection_does_not_stop_the_others()
        {
            var hub = new LineHub();
            var alive = new FakeClient("alive");
            var gone = new FakeClient("gone") { IsGone = true };
            hub.Join(gone, "line-3");
            hub.Join(alive, "line-3");

            var delivered = await Soon(hub.PublishAsync("line-3", "alarm"));

            Assert.Equal(1, delivered);
            Assert.Equal(new[] { "alarm" }, alive.Received.ToArray());
        }

        [Fact]
        public async Task Ex6_A_dead_connection_is_removed_from_all_its_groups()
        {
            var hub = new LineHub();
            var gone = new FakeClient("gone") { IsGone = true };
            hub.Join(gone, "line-3");
            hub.Join(gone, "line-4");
            hub.Join(new FakeClient("alive"), "line-3");

            await Soon(hub.PublishAsync("line-3", "alarm"));

            Assert.Equal(1, hub.CountIn("line-3"));
            Assert.Equal(0, hub.CountIn("line-4"));
        }

        [Fact]
        public async Task Ex6_A_slow_connection_does_not_hold_up_the_fast_ones()
        {
            var hub = new LineHub();
            var slow = new FakeClient("slow") { IsSlow = true };
            var fast = new FakeClient("fast");
            hub.Join(slow, "line-3");
            hub.Join(fast, "line-3");

            var publish = hub.PublishAsync("line-3", "tick");

            try
            {
                Assert.Equal(new[] { "tick" }, fast.Received.ToArray());    // already there, while 'slow' is still waiting
                Assert.False(publish.IsCompleted);
            }
            finally
            {
                slow.Release();
            }

            Assert.Equal(2, await Soon(publish));
        }

        [Fact]
        public async Task Ex6_Joining_is_possible_while_a_publish_is_waiting_for_a_slow_connection()
        {
            // If the lock were held across the await, this Join would have to wait for the slow client.
            var hub = new LineHub();
            var slow = new FakeClient("slow") { IsSlow = true };
            hub.Join(slow, "line-3");

            var publish = hub.PublishAsync("line-3", "tick");
            var join = Task.Run(() => hub.Join(new FakeClient("late"), "line-3"));
            var first = await Task.WhenAny(join, Task.Delay(TimeSpan.FromSeconds(5)));
            slow.Release();

            Assert.True(first == join, "Join was blocked while a publish was in progress.");
            await join;
            await Soon(publish);
            Assert.Equal(2, hub.CountIn("line-3"));
        }
    }

    public class Ex7_DeviceMonitorTests
    {
        private static readonly DateTime Start = new DateTime(2026, 3, 2, 6, 0, 0, DateTimeKind.Utc);

        private static DeviceMonitor NewMonitor()
        {
            return new DeviceMonitor(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(120));
        }

        [Fact]
        public void Ex7_A_device_that_was_never_heard_from_is_unknown()
        {
            Assert.Equal(DeviceStatus.Unknown, NewMonitor().StatusOf("press7", Start));
        }

        [Fact]
        public void Ex7_A_device_that_was_just_heard_from_is_online()
        {
            var monitor = NewMonitor();
            monitor.Seen("press7", Start);

            Assert.Equal(DeviceStatus.Online, monitor.StatusOf("press7", Start));
            Assert.Equal(DeviceStatus.Online, monitor.StatusOf("press7", Start.AddSeconds(29)));
        }

        [Fact]
        public void Ex7_After_the_stale_time_it_is_stale()
        {
            var monitor = NewMonitor();
            monitor.Seen("press7", Start);

            Assert.Equal(DeviceStatus.Stale, monitor.StatusOf("press7", Start.AddSeconds(30)));
            Assert.Equal(DeviceStatus.Stale, monitor.StatusOf("press7", Start.AddSeconds(119)));
        }

        [Fact]
        public void Ex7_After_the_offline_time_it_is_offline()
        {
            var monitor = NewMonitor();
            monitor.Seen("press7", Start);

            Assert.Equal(DeviceStatus.Offline, monitor.StatusOf("press7", Start.AddSeconds(120)));
            Assert.Equal(DeviceStatus.Offline, monitor.StatusOf("press7", Start.AddHours(8)));
        }

        [Fact]
        public void Ex7_Hearing_from_it_again_makes_it_online_again()
        {
            var monitor = NewMonitor();
            monitor.Seen("press7", Start);
            monitor.Seen("press7", Start.AddSeconds(200));

            Assert.Equal(DeviceStatus.Online, monitor.StatusOf("press7", Start.AddSeconds(210)));
        }

        [Fact]
        public void Ex7_Each_device_has_its_own_clock()
        {
            var monitor = NewMonitor();
            monitor.Seen("press7", Start);
            monitor.Seen("oven2", Start.AddSeconds(100));

            Assert.Equal(DeviceStatus.Stale, monitor.StatusOf("press7", Start.AddSeconds(110)));
            Assert.Equal(DeviceStatus.Online, monitor.StatusOf("oven2", Start.AddSeconds(110)));
        }

        [Fact]
        public void Ex7_The_first_message_is_announced_as_a_change_from_unknown_to_online()
        {
            var monitor = NewMonitor();
            monitor.Seen("press7", Start);

            var changes = monitor.TakeChanges(Start);

            var change = Assert.Single(changes);
            Assert.Equal("press7", change.DeviceId);
            Assert.Equal(DeviceStatus.Unknown, change.From);
            Assert.Equal(DeviceStatus.Online, change.To);
        }

        [Fact]
        public void Ex7_A_change_is_announced_once()
        {
            var monitor = NewMonitor();
            monitor.Seen("press7", Start);
            monitor.TakeChanges(Start);

            Assert.Empty(monitor.TakeChanges(Start));
            Assert.Empty(monitor.TakeChanges(Start.AddSeconds(10)));
        }

        [Fact]
        public void Ex7_Going_quiet_is_announced_step_by_step()
        {
            var monitor = NewMonitor();
            monitor.Seen("press7", Start);
            monitor.TakeChanges(Start);

            var stale = Assert.Single(monitor.TakeChanges(Start.AddSeconds(45)));
            Assert.Equal(DeviceStatus.Online, stale.From);
            Assert.Equal(DeviceStatus.Stale, stale.To);

            Assert.Empty(monitor.TakeChanges(Start.AddSeconds(60)));

            var offline = Assert.Single(monitor.TakeChanges(Start.AddSeconds(130)));
            Assert.Equal(DeviceStatus.Stale, offline.From);
            Assert.Equal(DeviceStatus.Offline, offline.To);
        }

        [Fact]
        public void Ex7_Coming_back_is_announced_too()
        {
            var monitor = NewMonitor();
            monitor.Seen("press7", Start);
            monitor.TakeChanges(Start);
            monitor.TakeChanges(Start.AddSeconds(500));

            monitor.Seen("press7", Start.AddSeconds(600));
            var back = Assert.Single(monitor.TakeChanges(Start.AddSeconds(601)));

            Assert.Equal(DeviceStatus.Offline, back.From);
            Assert.Equal(DeviceStatus.Online, back.To);
        }

        [Fact]
        public void Ex7_A_timer_that_slept_through_a_step_reports_where_it_was_and_where_it_is()
        {
            var monitor = NewMonitor();
            monitor.Seen("press7", Start);
            monitor.TakeChanges(Start);

            var change = Assert.Single(monitor.TakeChanges(Start.AddSeconds(300)));

            Assert.Equal(DeviceStatus.Online, change.From);
            Assert.Equal(DeviceStatus.Offline, change.To);
        }

        [Fact]
        public void Ex7_Only_the_devices_that_changed_are_listed_in_the_order_of_their_ids()
        {
            var monitor = NewMonitor();
            monitor.Seen("press7", Start);
            monitor.Seen("oven2", Start);
            monitor.Seen("mixer1", Start);
            monitor.TakeChanges(Start);

            monitor.Seen("oven2", Start.AddSeconds(40));                     // oven2 keeps talking
            var changes = monitor.TakeChanges(Start.AddSeconds(45));

            Assert.Equal(new[] { "mixer1", "press7" }, changes.Select(change => change.DeviceId).ToArray());
            Assert.All(changes, change => Assert.Equal(DeviceStatus.Stale, change.To));
        }
    }
}
