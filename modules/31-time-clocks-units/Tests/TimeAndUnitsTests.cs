using System;
using System.Linq;
using M31.TimeAndUnits.Support;
using Xunit;
#if USE_SOLUTIONS
using M31.TimeAndUnits.Solutions;
#else
using M31.TimeAndUnits.Exercises;
#endif

namespace M31.TimeAndUnits.Tests
{
    internal static class At
    {
        public static DateTimeOffset Utc(int year, int month, int day, int hour, int minute = 0)
        {
            return new DateTimeOffset(year, month, day, hour, minute, 0, TimeSpan.Zero);
        }
    }

    public class Ex1_ShiftCalendarTests
    {
        private static readonly ShiftPattern[] ThreeShifts =
        {
            new ShiftPattern("Day", TimeSpan.FromHours(6)),
            new ShiftPattern("Late", TimeSpan.FromHours(14)),
            new ShiftPattern("Night", TimeSpan.FromHours(22)),
        };

        private static ShiftCalendar Chicago()
        {
            return new ShiftCalendar(PlantZones.Central(), ThreeShifts);
        }

        [Fact]
        public void Ex1_A_local_time_in_summer_is_five_hours_behind_UTC_in_Chicago()
        {
            Assert.Equal(At.Utc(2026, 6, 10, 11), Chicago().ToUtc(new DateTime(2026, 6, 10), TimeSpan.FromHours(6)));
        }

        [Fact]
        public void Ex1_A_local_time_in_winter_is_six_hours_behind_UTC_in_Chicago()
        {
            Assert.Equal(At.Utc(2026, 1, 15, 12), Chicago().ToUtc(new DateTime(2026, 1, 15), TimeSpan.FromHours(6)));
        }

        [Fact]
        public void Ex1_A_local_time_that_does_not_exist_moves_to_the_first_one_that_does()
        {
            // 8 March 2026: at 02:00 the clocks jump to 03:00. 02:30 never happens.
            Assert.Equal(At.Utc(2026, 3, 8, 8, 30), Chicago().ToUtc(new DateTime(2026, 3, 8), new TimeSpan(2, 30, 0)));
        }

        [Fact]
        public void Ex1_The_result_is_in_UTC()
        {
            Assert.Equal(TimeSpan.Zero, Chicago().ToUtc(new DateTime(2026, 6, 10), TimeSpan.FromHours(6)).Offset);
        }

        [Fact]
        public void Ex1_An_ordinary_day_shift()
        {
            var shift = Chicago().ShiftAt(At.Utc(2026, 6, 10, 15));      // 10:00 in Chicago

            Assert.Equal("Day", shift.Name);
            Assert.Equal(new DateTime(2026, 6, 10), shift.ProductionDay);
            Assert.Equal(At.Utc(2026, 6, 10, 11), shift.StartUtc);
            Assert.Equal(At.Utc(2026, 6, 10, 19), shift.EndUtc);
            Assert.Equal(TimeSpan.FromHours(8), shift.Length);
        }

        [Fact]
        public void Ex1_A_night_shift_belongs_to_the_day_it_started_on()
        {
            var shift = Chicago().ShiftAt(At.Utc(2026, 6, 11, 8));       // 03:00 on 11 June, local

            Assert.Equal("Night", shift.Name);
            Assert.Equal(new DateTime(2026, 6, 10), shift.ProductionDay);
            Assert.Equal(At.Utc(2026, 6, 11, 3), shift.StartUtc);
            Assert.Equal(At.Utc(2026, 6, 11, 11), shift.EndUtc);
        }

        [Fact]
        public void Ex1_The_night_the_clocks_go_back_is_nine_hours_long()
        {
            // 1 November 2026: at 02:00 the clocks go back to 01:00.
            var shift = Chicago().ShiftAt(At.Utc(2026, 11, 1, 10));

            Assert.Equal("Night", shift.Name);
            Assert.Equal(new DateTime(2026, 10, 31), shift.ProductionDay);
            Assert.Equal(At.Utc(2026, 11, 1, 3), shift.StartUtc);
            Assert.Equal(At.Utc(2026, 11, 1, 12), shift.EndUtc);
            Assert.Equal(TimeSpan.FromHours(9), shift.Length);
        }

        [Fact]
        public void Ex1_The_night_the_clocks_go_forward_is_seven_hours_long()
        {
            var shift = Chicago().ShiftAt(At.Utc(2026, 3, 8, 9));

            Assert.Equal("Night", shift.Name);
            Assert.Equal(new DateTime(2026, 3, 7), shift.ProductionDay);
            Assert.Equal(TimeSpan.FromHours(7), shift.Length);
        }

        [Fact]
        public void Ex1_The_day_after_the_change_is_eight_hours_again()
        {
            var shift = Chicago().ShiftAt(At.Utc(2026, 11, 1, 15));
            Assert.Equal("Day", shift.Name);
            Assert.Equal(TimeSpan.FromHours(8), shift.Length);
            Assert.Equal(At.Utc(2026, 11, 1, 12), shift.StartUtc);
        }

        [Fact]
        public void Ex1_The_exact_start_of_a_shift_belongs_to_the_new_shift()
        {
            var shift = Chicago().ShiftAt(At.Utc(2026, 6, 10, 19));
            Assert.Equal("Late", shift.Name);
        }

        [Fact]
        public void Ex1_The_order_in_which_the_pattern_is_given_does_not_matter()
        {
            var calendar = new ShiftCalendar(PlantZones.Central(), ThreeShifts.Reverse());
            Assert.Equal("Day", calendar.ShiftAt(At.Utc(2026, 6, 10, 15)).Name);
        }

        [Fact]
        public void Ex1_A_European_plant_changes_its_clocks_on_a_different_weekend()
        {
            var berlin = new ShiftCalendar(PlantZones.Europe(), ThreeShifts);

            Assert.Equal(TimeSpan.FromHours(9), berlin.ShiftAt(At.Utc(2026, 10, 25, 3)).Length);   // last Sunday of October
            Assert.Equal(TimeSpan.FromHours(8), berlin.ShiftAt(At.Utc(2026, 11, 1, 3)).Length);    // Chicago's weekend: an ordinary night
        }
    }

    public class Ex2_DowntimeRecorderTests
    {
        private static readonly DateTimeOffset Start = At.Utc(2026, 6, 10, 14);

        [Fact]
        public void Ex2_An_ordinary_stop_starts_on_the_wall_clock_and_lasts_as_long_as_it_did()
        {
            var clocks = new FakeClocks(Start);
            var recorder = new DowntimeRecorder(clocks, clocks);

            recorder.Start("jam at the infeed");
            Assert.True(recorder.IsDown);
            clocks.Pass(TimeSpan.FromMinutes(12));
            var stop = recorder.Stop();

            Assert.False(recorder.IsDown);
            Assert.Equal("jam at the infeed", stop.Reason);
            Assert.Equal(Start, stop.StartedUtc);
            Assert.Equal(TimeSpan.FromMinutes(12), stop.Duration);
            Assert.Equal(Start.AddMinutes(12), stop.EndedUtc);
            Assert.False(stop.ClockAdjusted);
        }

        [Fact]
        public void Ex2_A_clock_set_back_during_the_stop_does_not_make_it_shorter_or_negative()
        {
            var clocks = new FakeClocks(Start);
            var recorder = new DowntimeRecorder(clocks, clocks);

            recorder.Start("changeover");
            clocks.Pass(TimeSpan.FromMinutes(5));
            clocks.SetWall(Start.AddMinutes(-3));          // time synchronization: the server was 8 minutes fast
            clocks.Pass(TimeSpan.FromMinutes(5));
            var stop = recorder.Stop();

            Assert.Equal(TimeSpan.FromMinutes(10), stop.Duration);
            Assert.True(stop.ClockAdjusted);
        }

        [Fact]
        public void Ex2_A_clock_set_forward_during_the_stop_does_not_make_it_longer()
        {
            var clocks = new FakeClocks(Start);
            var recorder = new DowntimeRecorder(clocks, clocks);

            recorder.Start("no material");
            clocks.Pass(TimeSpan.FromMinutes(2));
            clocks.SetWall(clocks.UtcNow.AddHours(1));
            var stop = recorder.Stop();

            Assert.Equal(TimeSpan.FromMinutes(2), stop.Duration);
            Assert.True(stop.ClockAdjusted);
        }

        [Fact]
        public void Ex2_Half_a_second_of_clock_noise_is_not_an_adjustment()
        {
            var clocks = new FakeClocks(Start);
            var recorder = new DowntimeRecorder(clocks, clocks);

            recorder.Start("noise");
            clocks.Pass(TimeSpan.FromMinutes(2));
            clocks.SetWall(clocks.UtcNow.AddMilliseconds(500));
            Assert.False(recorder.Stop().ClockAdjusted);
        }

        [Fact]
        public void Ex2_Starting_twice_or_stopping_without_a_start_is_refused()
        {
            var clocks = new FakeClocks(Start);
            var recorder = new DowntimeRecorder(clocks, clocks);

            Assert.Throws<InvalidOperationException>(() => recorder.Stop());
            recorder.Start("a");
            Assert.Throws<InvalidOperationException>(() => recorder.Start("b"));
        }

        [Fact]
        public void Ex2_After_a_stop_the_next_downtime_can_be_recorded()
        {
            var clocks = new FakeClocks(Start);
            var recorder = new DowntimeRecorder(clocks, clocks);

            recorder.Start("first");
            clocks.Pass(TimeSpan.FromMinutes(1));
            recorder.Stop();
            clocks.Pass(TimeSpan.FromMinutes(30));
            recorder.Start("second");
            clocks.Pass(TimeSpan.FromMinutes(4));
            var second = recorder.Stop();

            Assert.Equal("second", second.Reason);
            Assert.Equal(Start.AddMinutes(31), second.StartedUtc);
            Assert.Equal(TimeSpan.FromMinutes(4), second.Duration);
        }
    }

    public class Ex3_ClockSkewEstimatorTests
    {
        private static readonly DateTimeOffset Noon = At.Utc(2026, 6, 10, 12);

        [Fact]
        public void Ex3_The_fastest_message_gives_the_best_estimate()
        {
            // The PLC's clock is 5 minutes behind. Messages take 120, 40 and 300 ms to arrive.
            var skew = new ClockSkewEstimator(10);
            var behind = TimeSpan.FromMinutes(5);
            foreach (var travel in new[] { 120, 40, 300 })
            {
                var sentAt = Noon.AddSeconds(travel);
                skew.Observe(sentAt - behind, sentAt.AddMilliseconds(travel));
            }

            Assert.Equal(behind + TimeSpan.FromMilliseconds(40), skew.Offset);
        }

        [Fact]
        public void Ex3_A_device_time_is_moved_onto_the_server_clock()
        {
            var skew = new ClockSkewEstimator(10);
            skew.Observe(Noon.AddMinutes(-5), Noon);

            Assert.Equal(At.Utc(2026, 6, 10, 9, 5), skew.ToServerTime(At.Utc(2026, 6, 10, 9)));
        }

        [Fact]
        public void Ex3_A_device_clock_that_runs_ahead_gives_a_negative_offset()
        {
            var skew = new ClockSkewEstimator(10);
            skew.Observe(Noon.AddSeconds(90), Noon.AddMilliseconds(30));

            Assert.True(skew.Offset < TimeSpan.Zero);
            Assert.Equal(TimeSpan.FromSeconds(-90) + TimeSpan.FromMilliseconds(30), skew.Offset);
        }

        [Fact]
        public void Ex3_Only_the_most_recent_messages_count()
        {
            // A technician corrects the PLC clock. The old, fast samples must be forgotten.
            var skew = new ClockSkewEstimator(3);
            for (var i = 0; i < 3; i++) skew.Observe(Noon.AddMinutes(i - 10), Noon.AddMinutes(i).AddMilliseconds(20));
            Assert.Equal(TimeSpan.FromMinutes(10) + TimeSpan.FromMilliseconds(20), skew.Offset);

            for (var i = 0; i < 3; i++) skew.Observe(Noon.AddMinutes(i + 5), Noon.AddMinutes(i + 5).AddMilliseconds(50));

            Assert.Equal(3, skew.Samples);
            Assert.Equal(TimeSpan.FromMilliseconds(50), skew.Offset);
        }

        [Fact]
        public void Ex3_Without_any_message_there_is_no_estimate()
        {
            var skew = new ClockSkewEstimator(5);
            Assert.Throws<InvalidOperationException>(() => skew.Offset);
            Assert.Throws<InvalidOperationException>(() => skew.ToServerTime(Noon));
        }
    }

    public class Ex4_LinearScaleTests
    {
        // A Siemens S7 analog input: 4 to 20 mA arrives as 0 to 27648; 27649 to 32511 is overrange.
        private static LinearScale Pressure()
        {
            return new LinearScale(0, 27648, 0, 10, 17.6);
        }

        [Fact]
        public void Ex4_Raw_counts_become_bar_on_a_straight_line()
        {
            Assert.Equal(new Measurement(0, Quality.Good), Pressure().Convert(0));
            Assert.Equal(new Measurement(5, Quality.Good), Pressure().Convert(13824));
            Assert.Equal(new Measurement(10, Quality.Good), Pressure().Convert(27648));
        }

        [Fact]
        public void Ex4_A_little_over_the_range_is_still_a_reading_but_uncertain_and_not_clamped()
        {
            var m = Pressure().Convert(30000);
            Assert.Equal(Quality.Uncertain, m.Quality);
            Assert.Equal(30000 * 10.0 / 27648, m.Value, 9);
        }

        [Fact]
        public void Ex4_Far_outside_the_range_is_bad_and_not_a_number()
        {
            foreach (var raw in new[] { 32767.0, -6000 })
            {
                var m = Pressure().Convert(raw);
                Assert.Equal(Quality.Bad, m.Quality);
                Assert.True(double.IsNaN(m.Value), raw + " gave " + m.Value + ", expected NaN");
            }
        }

        [Fact]
        public void Ex4_Milliamps_to_percent()
        {
            var level = new LinearScale(4, 20, 0, 100, 10);
            Assert.Equal(50.0, level.Convert(12).Value, 9);
            Assert.Equal(Quality.Uncertain, level.Convert(3.8).Quality);
            Assert.Equal(Quality.Bad, level.Convert(0).Quality);        // 0 mA on a 4-20 mA loop: a broken wire
        }

        [Fact]
        public void Ex4_A_reversed_engineering_range_works()
        {
            // a valve position transmitter wired so that full current means closed
            var open = new LinearScale(0, 27648, 100, 0, 10);
            Assert.Equal(75.0, open.Convert(6912).Value, 9);
        }

        [Fact]
        public void Ex4_The_edges_of_the_margin_are_uncertain_not_bad()
        {
            var level = new LinearScale(0, 100, 0, 1, 10);
            Assert.Equal(Quality.Uncertain, level.Convert(110).Quality);
            Assert.Equal(Quality.Uncertain, level.Convert(-10).Quality);
            Assert.Equal(Quality.Bad, level.Convert(110.01).Quality);
        }
    }

    public class Ex5_CounterTrackerTests
    {
        [Fact]
        public void Ex5_The_first_reading_counts_nothing()
        {
            var counter = new CounterTracker(65535, 5000);
            Assert.Equal(new CounterStep(0, CounterChange.First), counter.Next(41000));
        }

        [Fact]
        public void Ex5_A_counter_going_up_counts_the_difference()
        {
            var counter = new CounterTracker(65535, 5000);
            counter.Next(100);
            Assert.Equal(new CounterStep(37, CounterChange.Counted), counter.Next(137));
            Assert.Equal(new CounterStep(0, CounterChange.Counted), counter.Next(137));
        }

        [Fact]
        public void Ex5_After_65535_comes_0_and_the_parts_in_between_are_counted()
        {
            var counter = new CounterTracker(65535, 5000);
            counter.Next(65530);
            // 65531, 65532, 65533, 65534, 65535, 0, 1, 2, 3, 4 = 10 parts
            Assert.Equal(new CounterStep(10, CounterChange.RolledOver), counter.Next(4));
        }

        [Fact]
        public void Ex5_A_drop_that_would_mean_too_many_parts_is_a_PLC_reset()
        {
            var counter = new CounterTracker(65535, 5000);
            counter.Next(40000);
            Assert.Equal(new CounterStep(12, CounterChange.Reset), counter.Next(12));
        }

        [Fact]
        public void Ex5_Counting_continues_after_a_reset()
        {
            var counter = new CounterTracker(65535, 5000);
            counter.Next(40000);
            counter.Next(12);
            Assert.Equal(new CounterStep(8, CounterChange.Counted), counter.Next(20));
        }

        [Fact]
        public void Ex5_A_32_bit_counter_rolls_over_at_its_own_maximum()
        {
            var counter = new CounterTracker(uint.MaxValue, 100000);
            counter.Next(uint.MaxValue - 1);
            Assert.Equal(new CounterStep(3, CounterChange.RolledOver), counter.Next(1));
        }

        [Fact]
        public void Ex5_A_reading_the_counter_cannot_hold_is_refused()
        {
            var counter = new CounterTracker(65535, 5000);
            Assert.Throws<ArgumentOutOfRangeException>(() => counter.Next(70000));
            Assert.Throws<ArgumentOutOfRangeException>(() => counter.Next(-1));
        }

        [Fact]
        public void Ex5_A_whole_shift_of_readings_adds_up()
        {
            var counter = new CounterTracker(65535, 5000);
            var readings = new long[] { 64000, 65000, 65535, 1000, 3000, 3100, 200, 900 };
            var steps = readings.Select(counter.Next).ToList();

            // 1000 + 535 + 1001 + 2000 + 100 (counted, rolled over, ...) then a reset to 200, then 700
            Assert.Equal(CounterChange.Reset, steps[6].Change);
            Assert.Equal(1000 + 535 + 1001 + 2000 + 100 + 200 + 700, steps.Sum(s => s.Delta));
        }
    }

    public class Ex6_QuantityTests
    {
        [Fact]
        public void Ex6_A_pound_in_kilograms()
        {
            var kg = new Quantity(1, Unit.Pound).To(Unit.Kilogram);
            Assert.Equal(0.45359237, kg.Value, 12);
            Assert.Same(Unit.Kilogram, kg.Unit);
        }

        [Fact]
        public void Ex6_Temperatures_convert_with_their_offset()
        {
            Assert.Equal(212.0, new Quantity(100, Unit.Celsius).To(Unit.Fahrenheit).Value, 9);
            Assert.Equal(0.0, new Quantity(32, Unit.Fahrenheit).To(Unit.Celsius).Value, 9);
            Assert.Equal(273.15, new Quantity(0, Unit.Celsius).To(Unit.Kelvin).Value, 9);
        }

        [Fact]
        public void Ex6_Millimetres_to_inches()
        {
            Assert.Equal(1.0, new Quantity(25.4, Unit.Millimetre).To(Unit.Inch).Value, 12);
        }

        [Fact]
        public void Ex6_Converting_to_a_different_dimension_is_refused()
        {
            Assert.Throws<UnitMismatchException>(() => new Quantity(5, Unit.Kilogram).To(Unit.Millimetre));
        }

        [Fact]
        public void Ex6_Kilograms_plus_pounds_is_in_kilograms()
        {
            var total = new Quantity(10, Unit.Kilogram).Plus(new Quantity(2.2046226218, Unit.Pound));
            Assert.Same(Unit.Kilogram, total.Unit);
            Assert.Equal(11.0, total.Value, 9);
        }

        [Fact]
        public void Ex6_Kilograms_plus_millimetres_is_refused()
        {
            Assert.Throws<UnitMismatchException>(() => new Quantity(5, Unit.Kilogram).Plus(new Quantity(5, Unit.Millimetre)));
        }

        [Fact]
        public void Ex6_Adding_two_temperatures_is_refused()
        {
            Assert.Throws<InvalidOperationException>(() => new Quantity(20, Unit.Celsius).Plus(new Quantity(20, Unit.Celsius)));
        }

        [Fact]
        public void Ex6_Close_enough_instead_of_equal()
        {
            var sum = new Quantity(0.1, Unit.Kilogram).Plus(new Quantity(0.2, Unit.Kilogram));
            Assert.NotEqual(0.3, sum.Value);                              // the classic: 0.30000000000000004
            Assert.True(sum.IsCloseTo(new Quantity(0.3, Unit.Kilogram), 1e-9));
            Assert.True(new Quantity(1, Unit.Kilogram).IsCloseTo(new Quantity(2.2046, Unit.Pound), 0.001));
            Assert.False(new Quantity(1, Unit.Kilogram).IsCloseTo(new Quantity(1.01, Unit.Kilogram), 0.001));
            Assert.True(new Quantity(0, Unit.Kilogram).IsCloseTo(new Quantity(0, Unit.Gram), 0.001));
        }

        [Fact]
        public void Ex6_Close_to_a_different_dimension_is_refused()
        {
            Assert.Throws<UnitMismatchException>(() => new Quantity(1, Unit.Kilogram).IsCloseTo(new Quantity(1, Unit.Metre), 0.1));
        }
    }
}
