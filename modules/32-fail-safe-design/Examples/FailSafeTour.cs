using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using M32.FailSafe.Solutions;
using M32.FailSafe.Support;
using Xunit;

// Run with:  make examples M=32     (Windows: .\course examples 32)
// The examples use the finished classes from the Solutions folder, so they always run.
// Read the output: each example prints what it shows.

namespace M32.FailSafe.Examples
{
    public class FailSafeTour
    {
        private readonly ITestOutputHelper _output;

        public FailSafeTour(ITestOutputHelper output)
        {
            _output = output;
        }

        [Fact]
        public void How_150_comma_0_becomes_1500()
        {
            // The web HMI runs on a server set to English. The operator in Germany types 150,0.
            var naive = double.Parse("150,0", CultureInfo.GetCultureInfo("en-US"));
            _output.WriteLine("double.Parse(\"150,0\") on an English server: " + naive);

            var guard = new SetpointGuard(new SetpointLimits("Oven temperature", 20, 250, 30));
            _output.WriteLine("with the guard, English culture: " + guard.Check("150,0", CultureInfo.GetCultureInfo("en-US"), 140));
            _output.WriteLine("with the guard, German culture:  " + guard.Check("150,0", CultureInfo.GetCultureInfo("de-DE"), 140));

            Assert.Equal(1500, naive);
        }

        [Fact]
        public void The_decimal_separator_depends_on_the_country()
        {
            foreach (var name in new[] { "en-US", "de-DE", "fr-FR", "sv-SE", "de-CH" })
            {
                var c = CultureInfo.GetCultureInfo(name);
                _output.WriteLine(name + ":  decimal '" + c.NumberFormat.NumberDecimalSeparator + "'  thousands '" + c.NumberFormat.NumberGroupSeparator + "'  1234.5 shows as " + 1234.5.ToString("N1", c));
            }

            // Between machines (files, messages, the database): always the invariant culture.
            var wire = 72.5.ToString(CultureInfo.InvariantCulture);
            _output.WriteLine("on the wire: " + wire);
            Assert.Equal("72.5", wire);
        }

        [Fact]
        public void A_misclick_cannot_start_a_conveyor()
        {
            var clock = new FakeClocks();
            var gear = new FakeSwitchgear();
            var sbo = new SelectBeforeOperate(gear, clock);

            // Anna selects conveyor 3. The screen now highlights it, and asks "Start conveyor 3?".
            var token = sbo.Select("conveyor-3", "anna");
            // Her mouse slips to the row below before she clicks Start.
            _output.WriteLine("start, clicked on conveyor 4: " + sbo.Operate(token, "conveyor-4", "anna", "start"));
            // She goes for coffee; the selection runs out.
            clock.PassSeconds(45);
            _output.WriteLine("start, 45 s later:            " + sbo.Operate(token, "conveyor-3", "anna", "start"));
            _output.WriteLine("operations performed: " + gear.Operations.Count);

            Assert.Empty(gear.Operations);
        }

        [Fact]
        public void Commands_that_waited_out_an_outage()
        {
            var created = new DateTimeOffset(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);
            var clock = new FakeClocks(created);
            var gate = new CommandGate(clock);
            var ttl = TimeSpan.FromMinutes(2);

            var queued = new[]
            {
                new Command("c1", "conveyor-3", 1, "start", created, ttl),
                new Command("c2", "conveyor-3", 2, "stop", created.AddSeconds(30), ttl),
            };

            // The network to the line was down for 40 minutes. Now the queue delivers.
            clock.Pass(TimeSpan.FromMinutes(40));
            foreach (var c in queued) _output.WriteLine(c + ": " + gate.Decide(c));

            // The operator starts it again, by hand, now. The queue also redelivers c2.
            var fresh = new Command("c3", "conveyor-3", 3, "start", clock.UtcNow, ttl);
            _output.WriteLine(fresh + ": " + gate.Decide(fresh));
            _output.WriteLine(queued[1] + " (again): " + gate.Decide(queued[1]));

            Assert.Equal(CommandVerdict.Expired, gate.Decide(new Command("c4", "conveyor-3", 4, "stop", created, ttl)));
        }

        [Fact]
        public async Task Acknowledged_is_not_the_same_as_written()
        {
            var device = new FakeTagDevice { LocalMode = true };
            device.Set("Press1.Setpoint", 70);

            // The usual code: write, no exception, log "setpoint changed".
            await device.WriteAsync("Press1.Setpoint", 80, CancellationToken.None);
            _output.WriteLine("write returned without an error; the PLC holds " + device.Peek("Press1.Setpoint"));

            var result = await new VerifiedWriter(device, 2, 0.01).WriteAsync("Press1.Setpoint", 80, CancellationToken.None);
            _output.WriteLine("verified write: " + result);
            Assert.Equal(WriteOutcome.Mismatch, result.Outcome);
        }

        [Fact]
        public void A_frozen_PLC_still_answers_but_its_counter_stops()
        {
            var clock = new FakeClocks();
            var log = new List<string>();
            var dog = new HeartbeatWatchdog(clock, TimeSpan.FromSeconds(3), 3,
                () => log.Add(clock.Elapsed.TotalSeconds + " s: LOST, setpoints stopped, values shown as stale"),
                () => log.Add(clock.Elapsed.TotalSeconds + " s: restored"));

            long counter = 0;
            for (var second = 0; second < 20; second++)
            {
                var plcRunning = second < 5 || second >= 12;     // the PLC program stops for 7 seconds
                if (plcRunning) counter++;
                dog.Beat(counter);                              // its communication card still answers
                dog.Check();
                clock.PassSeconds(1);
            }

            foreach (var line in log) _output.WriteLine(line);
            Assert.Equal(2, log.Count);
        }

        [Fact]
        public void Someone_edits_the_audit_table_by_hand()
        {
            var clock = new FakeClocks();
            var store = new InMemoryAuditStore();
            var trail = new AuditTrail(store, clock);

            trail.Append("anna", "Oven.Setpoint", "150", "160", "recipe B");
            clock.PassSeconds(600);
            trail.Append("ben", "Oven.Setpoint", "160", "240", "speed up the batch");
            clock.PassSeconds(600);
            trail.Append("anna", "Oven.Setpoint", "240", "160", "back to recipe B");

            foreach (var e in store.All()) _output.WriteLine(e + "  " + e.Hash.Substring(0, 12) + "...");
            _output.WriteLine("verify: " + trail.Verify());

            // After the batch is scrapped, somebody makes the 240 look like 170.
            store.Tamper(1, "170");
            _output.WriteLine("after the edit, the first bad entry is index " + trail.Verify());
            Assert.Equal(1, trail.Verify());
        }

        private enum ValveCommand
        {
            Close = 0,       // the default value of an enum is 0: make 0 the safe one
            Open = 1,
        }

        [Fact]
        public void A_missing_value_should_mean_the_safe_thing()
        {
            // A message arrives without the field. Deserializers leave it at its default.
            var missing = default(ValveCommand);
            var enabledByDefault = default(bool);

            _output.WriteLine("default ValveCommand: " + missing + "   default bool: " + enabledByDefault);
            Assert.Equal(ValveCommand.Close, missing);
            // Name flags so that false is safe: 'MotorEnabled', not 'MotorInhibited'.
        }
    }
}
