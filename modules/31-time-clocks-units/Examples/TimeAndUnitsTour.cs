using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using M31.TimeAndUnits.Solutions;
using M31.TimeAndUnits.Support;
using Xunit;

// Run with:  make examples M=31     (Windows: .\course examples 31)
// The examples use the finished classes from the Solutions folder, so they always run.
// Read the output: each example prints what it shows.

namespace M31.TimeAndUnits.Examples
{
    public class TimeAndUnitsTour
    {
        private static readonly ShiftPattern[] ThreeShifts =
        {
            new ShiftPattern("Day", TimeSpan.FromHours(6)),
            new ShiftPattern("Late", TimeSpan.FromHours(14)),
            new ShiftPattern("Night", TimeSpan.FromHours(22)),
        };

        private readonly ITestOutputHelper _output;

        public TimeAndUnitsTour(ITestOutputHelper output)
        {
            _output = output;
        }

        [Fact]
        public void The_same_moment_written_three_ways()
        {
            // DateTime.Now depends on the PC it runs on. UtcNow does not. DateTimeOffset carries
            // its offset with it, so nobody has to guess which zone a stored value was in.
            var moment = new DateTimeOffset(2026, 7, 1, 14, 30, 0, TimeSpan.Zero);
            var chicago = TimeZoneInfo.ConvertTime(moment, PlantZones.Central());
            var berlin = TimeZoneInfo.ConvertTime(moment, PlantZones.Europe());

            _output.WriteLine("UTC:     " + moment.ToString("o", CultureInfo.InvariantCulture));
            _output.WriteLine("Chicago: " + chicago.ToString("o", CultureInfo.InvariantCulture));
            _output.WriteLine("Berlin:  " + berlin.ToString("o", CultureInfo.InvariantCulture));

            // Three different clock readings, one instant. Comparing them compares the instants.
            Assert.True(chicago == berlin);
            Assert.Equal(moment.UtcDateTime, chicago.UtcDateTime);
        }

        [Fact]
        public void The_night_the_clocks_go_back_has_a_nine_hour_night_shift()
        {
            var calendar = new ShiftCalendar(PlantZones.Central(), ThreeShifts);

            // 1 November 2026 in Chicago: at 02:00 the clocks go back to 01:00.
            var night = calendar.ShiftAt(new DateTimeOffset(2026, 11, 1, 8, 0, 0, TimeSpan.Zero));
            var spring = calendar.ShiftAt(new DateTimeOffset(2026, 3, 8, 8, 0, 0, TimeSpan.Zero));
            var ordinary = calendar.ShiftAt(new DateTimeOffset(2026, 6, 10, 8, 0, 0, TimeSpan.Zero));

            _output.WriteLine("ordinary night: " + ordinary);
            _output.WriteLine("autumn night:   " + night);
            _output.WriteLine("spring night:   " + spring);

            Assert.Equal(TimeSpan.FromHours(8), ordinary.Length);
            Assert.Equal(TimeSpan.FromHours(9), night.Length);
            Assert.Equal(TimeSpan.FromHours(7), spring.Length);
            // "parts per hour = parts / 8" is wrong on two nights a year. Divide by Length.
        }

        [Fact]
        public void A_time_sync_during_a_stop_makes_the_wall_clock_lie()
        {
            var clocks = new FakeClocks(new DateTimeOffset(2026, 5, 4, 9, 0, 0, TimeSpan.Zero));
            var recorder = new DowntimeRecorder(clocks, clocks);

            recorder.Start("jam at station 4");
            clocks.Pass(TimeSpan.FromMinutes(3));
            // The server's clock was 5 minutes fast. Time synchronization pulls it back.
            clocks.SetWall(clocks.UtcNow - TimeSpan.FromMinutes(5));
            clocks.Pass(TimeSpan.FromMinutes(1));
            var stop = recorder.Stop();

            var wallDifference = clocks.UtcNow - stop.StartedUtc;
            _output.WriteLine("end minus start on the wall clock: " + wallDifference.TotalMinutes + " min");
            _output.WriteLine("measured on the monotonic clock:   " + stop.Duration.TotalMinutes + " min, adjusted: " + stop.ClockAdjusted);

            Assert.Equal(TimeSpan.FromMinutes(-1), wallDifference);
            Assert.Equal(TimeSpan.FromMinutes(4), stop.Duration);
        }

        [Fact]
        public void Stopwatch_is_the_monotonic_clock_of_dotnet()
        {
            // Stopwatch counts ticks of a hardware counter. Nothing adjusts it.
            _output.WriteLine("Stopwatch.IsHighResolution: " + Stopwatch.IsHighResolution);
            _output.WriteLine("ticks per second: " + Stopwatch.Frequency.ToString("N0", CultureInfo.InvariantCulture));

            var watch = Stopwatch.StartNew();
            var before = DateTime.UtcNow;
            System.Threading.Thread.Sleep(50);
            _output.WriteLine("Stopwatch: " + watch.Elapsed.TotalMilliseconds.ToString("F2", CultureInfo.InvariantCulture) + " ms   UtcNow difference: " + (DateTime.UtcNow - before).TotalMilliseconds.ToString("F2", CultureInfo.InvariantCulture) + " ms");

            Assert.True(watch.Elapsed >= TimeSpan.FromMilliseconds(40));
        }

        [Fact]
        public void The_fastest_message_tells_the_clock_difference()
        {
            // A PLC clock is 2 minutes 13 seconds slow. Messages take 5 to 400 ms to arrive.
            var skew = TimeSpan.FromSeconds(133);
            var random = new Random(31);
            var estimator = new ClockSkewEstimator(50);
            var server = new DateTimeOffset(2026, 5, 4, 9, 0, 0, TimeSpan.Zero);

            for (var i = 0; i < 50; i++)
            {
                server += TimeSpan.FromSeconds(1);
                var device = server - skew;
                var travel = TimeSpan.FromMilliseconds(5 + random.Next(395));
                estimator.Observe(device, server + travel);
            }

            _output.WriteLine("true difference:      " + skew.TotalMilliseconds + " ms");
            _output.WriteLine("estimated difference: " + estimator.Offset.TotalMilliseconds + " ms (the fastest message's travel time is the error)");
            Assert.InRange((estimator.Offset - skew).TotalMilliseconds, 0, 50);
        }

        [Fact]
        public void Raw_counts_become_bar_and_a_broken_wire_becomes_Bad()
        {
            // Siemens S7 analog input: 0..27648 counts for 4..20 mA, transmitter range 0..10 bar.
            // The card reports up to 32511 as overrange and 32767 when the wire is broken.
            var scale = new LinearScale(0, 27648, 0, 10, 17.6);

            foreach (var raw in new double[] { 0, 13824, 27648, 29000, 32767, -4864 })
            {
                _output.WriteLine(raw.ToString(CultureInfo.InvariantCulture).PadLeft(6) + " counts -> " + scale.Convert(raw));
            }

            Assert.Equal(Quality.Bad, scale.Convert(32767).Quality);
            Assert.Equal(5.0, scale.Convert(13824).Value, 6);
        }

        [Fact]
        public void A_16_bit_counter_rolls_over_and_a_restart_resets_it()
        {
            var tracker = new CounterTracker(65535, 1000);
            var readings = new long[] { 65200, 65400, 65530, 120, 300, 12, 40 };
            var total = 0L;

            foreach (var reading in readings)
            {
                var step = tracker.Next(reading);
                total += step.Delta;
                _output.WriteLine(reading.ToString(CultureInfo.InvariantCulture).PadLeft(6) + "  " + step);
            }

            // Naively, "now minus before" for 65530 -> 120 is -65410 parts. Abs() of it is 65,410 phantom parts.
            _output.WriteLine("parts made: " + total);
            Assert.Equal(200 + 130 + 126 + 180 + 12 + 28, total);
        }

        [Fact]
        public void Doubles_are_close_not_equal()
        {
            var tenth = 0.0;
            for (var i = 0; i < 10; i++) tenth += 0.1;
            _output.WriteLine("0.1 added ten times as double:  " + tenth.ToString("R", CultureInfo.InvariantCulture));

            var money = 0.0m;
            for (var i = 0; i < 10; i++) money += 0.1m;
            _output.WriteLine("0.1 added ten times as decimal: " + money.ToString(CultureInfo.InvariantCulture));

            Assert.False(tenth == 1.0);
            Assert.True(money == 1.0m);
            Assert.True(new Quantity(tenth, Unit.Kilogram).IsCloseTo(new Quantity(1, Unit.Kilogram), 1e-9));
            // Measurements: double and a tolerance. Money and counted things: decimal or long.
        }

        [Fact]
        public void A_unit_travels_with_the_value()
        {
            var coil = new Quantity(2204.62, Unit.Pound);
            var oven = new Quantity(180, Unit.Celsius);

            _output.WriteLine(coil + " = " + coil.To(Unit.Kilogram));
            _output.WriteLine(oven + " = " + oven.To(Unit.Fahrenheit) + " = " + oven.To(Unit.Kelvin));
            _output.WriteLine("12 mm + 1 in = " + new Quantity(12, Unit.Millimetre).Plus(new Quantity(1, Unit.Inch)));

            Assert.Throws<UnitMismatchException>(() => coil.Plus(new Quantity(5, Unit.Metre)));
            Assert.True(coil.IsCloseTo(new Quantity(1000, Unit.Kilogram), 0.0001));
        }
    }
}
