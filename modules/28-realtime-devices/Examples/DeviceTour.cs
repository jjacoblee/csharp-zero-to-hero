using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using M28.Devices.Solutions;
using M28.Devices.Support;
using Xunit;

// Run with:  make examples M=28     (Windows: .\course examples 28)
// The examples use the finished classes from the Solutions folder, so they always run.

namespace M28.Devices.Examples
{
    public class DeviceTour
    {
        private static readonly DateTime Start = new DateTime(2026, 3, 2, 6, 0, 0, DateTimeKind.Utc);

        private readonly ITestOutputHelper _output;

        public DeviceTour(ITestOutputHelper output)
        {
            _output = output;
        }

        [Fact]
        public void Bytes_on_the_wire_have_an_order_and_it_is_not_your_computers()
        {
            // The number 4660 is 0x1234. As two bytes it is either 12 34 or 34 12.
            ushort value = 0x1234;

            var asThisComputerStoresIt = BitConverter.GetBytes(value);       // 34 12 on every PC: "little-endian"
            var asModbusSendsIt = new[] { (byte)(value >> 8), (byte)(value & 0xFF) };   // 12 34: "big-endian"

            _output.WriteLine("this computer: " + BitConverter.ToString(asThisComputerStoresIt));
            _output.WriteLine("Modbus:        " + BitConverter.ToString(asModbusSendsIt));

            Assert.True(BitConverter.IsLittleEndian);
            Assert.Equal(new byte[] { 0x34, 0x12 }, asThisComputerStoresIt);
            Assert.Equal(new byte[] { 0x12, 0x34 }, asModbusSendsIt);

            // Which is why protocol code shifts and masks by hand instead of calling BitConverter on raw input.
            var readBack = (ushort)((asModbusSendsIt[0] << 8) | asModbusSendsIt[1]);
            Assert.Equal(value, readBack);
        }

        [Fact]
        public void A_whole_Modbus_conversation_request_and_answer()
        {
            // Ask device 1 for the two registers at address 100 that together hold a temperature.
            var request = ModbusRtu.BuildReadHoldingRegisters(1, 100, 2);
            _output.WriteLine("request: " + BitConverter.ToString(request));

            // What a device would answer on a serial line: unit, PDU, CRC.
            var answer = new byte[] { 0x01, 0x03, 0x04, 0x42, 0xA3, 0x00, 0x00, 0x00, 0x00 };
            var crc = ModbusRtu.Crc16(answer, 7);
            answer[7] = (byte)(crc & 0xFF);
            answer[8] = (byte)(crc >> 8);

            // The receiver checks the CRC first, then takes the PDU out of the middle.
            Assert.Equal((ushort)0, ModbusRtu.Crc16(answer, answer.Length));
            var pdu = answer.Skip(1).Take(answer.Length - 3).ToArray();

            var registers = ModbusResponse.ParseRegisters(pdu, 2);
            var temperature = ModbusResponse.ToSingle(registers[0], registers[1], WordOrder.HighWordFirst);

            _output.WriteLine("registers: " + registers[0] + ", " + registers[1] + "  ->  " + temperature + " degrees");
            Assert.Equal(81.5f, temperature);
        }

        [Fact]
        public void One_MQTT_topic_tree_many_subscribers_each_with_their_own_filter()
        {
            var published = new[]
            {
                "plant1/line3/press7/temperature",
                "plant1/line3/press7/alarms/overheat",
                "plant1/line3/oven2/temperature",
                "plant1/line4/press1/temperature",
            };

            var dashboardOfLine3 = published.Where(topic => TopicFilter.Matches("plant1/line3/#", topic)).ToList();
            var allTemperatures = published.Where(topic => TopicFilter.Matches("plant1/+/+/temperature", topic)).ToList();
            var alarmPager = published.Where(topic => TopicFilter.Matches("plant1/+/+/alarms/#", topic)).ToList();

            _output.WriteLine("line 3 dashboard: " + dashboardOfLine3.Count + ", temperatures: " + allTemperatures.Count + ", pager: " + alarmPager.Count);
            Assert.Equal(3, dashboardOfLine3.Count);
            Assert.Equal(3, allTemperatures.Count);
            Assert.Single(alarmPager);

            // The publisher knows none of them. That is the whole point of a broker.
        }

        [Fact]
        public void A_deadband_turns_a_flood_of_readings_into_the_few_that_matter()
        {
            // One hour of a temperature read once a second: steady with a little noise, one real step at minute 20.
            var filter = new ReportByException(0.5, TimeSpan.FromMinutes(5));
            var random = new Random(7);
            var reported = new List<Sample>();

            for (var second = 0; second < 3600; second++)
            {
                var level = second < 1200 ? 80.0 : 84.0;
                var value = level + (random.NextDouble() - 0.5) * 0.2;
                var at = Start.AddSeconds(second);

                if (filter.ShouldReport(value, at)) reported.Add(new Sample("press7/temperature", value, at));
            }

            _output.WriteLine("3600 readings became " + reported.Count + " reports");
            Assert.InRange(reported.Count, 10, 20);
            Assert.Contains(reported, sample => sample.At == Start.AddSeconds(1200));   // the step is reported the second it happens
        }

        [Fact]
        public async Task A_night_without_network_and_nothing_is_missing_in_the_morning()
        {
            var store = new FakeBufferStore();
            var uplink = new FakeUplink();
            var buffer = new StoreAndForward(store, 10000);

            for (var minute = 0; minute < 600; minute++)
            {
                uplink.IsDown = minute >= 60 && minute < 540;                // the switch in hall 2 is unplugged for 8 hours
                buffer.Record(new Sample("press7/count", minute, Start.AddMinutes(minute)));
                await buffer.FlushAsync(uplink.SendAsync, 50);
            }

            var values = uplink.Received.Select(sample => (int)sample.Value).ToList();
            _output.WriteLine("received " + values.Count + " samples, dropped " + buffer.Dropped + ", biggest batch " + uplink.Batches.Max(batch => batch.Count));

            Assert.Equal(Enumerable.Range(0, 600), values);                  // complete and in order
            Assert.Equal(50, uplink.Batches.Max(batch => batch.Count));      // the backlog went out in batches of 50
            Assert.Equal(0, buffer.Dropped);
        }

        [Fact]
        public async Task At_least_once_delivery_means_the_server_must_expect_duplicates()
        {
            // The server stored the batch, but the confirmation was lost on the way back.
            var store = new FakeBufferStore();
            var buffer = new StoreAndForward(store, 100);
            var serverRows = new List<Sample>();
            var loseNextConfirmation = true;

            Func<IReadOnlyList<Sample>, Task> send = batch =>
            {
                serverRows.AddRange(batch);
                if (loseNextConfirmation)
                {
                    loseNextConfirmation = false;
                    throw new IOException("Timed out waiting for the confirmation.");
                }

                return Task.FromResult(true);
            };

            buffer.Record(new Sample("press7/count", 1, Start));
            buffer.Record(new Sample("press7/count", 2, Start.AddSeconds(1)));

            await buffer.FlushAsync(send, 10);                               // "failed", so the samples stay
            await buffer.FlushAsync(send, 10);                               // sent again

            _output.WriteLine("the server has " + serverRows.Count + " rows for 2 samples");
            Assert.Equal(4, serverRows.Count);

            // The cure is module 24's: a key that makes the second insert a no-op. For samples the
            // natural key is (tag, time).
            var distinct = serverRows.GroupBy(sample => sample.Tag + "|" + sample.At.Ticks).Count();
            Assert.Equal(2, distinct);
        }

        [Fact]
        public async Task From_device_to_screen_the_whole_path_in_one_test()
        {
            var hub = new LineHub();
            var monitor = new DeviceMonitor(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(120));
            var screen = new FakeClient("screen-1");
            hub.Join(screen, "plant1/line3");

            // A message arrives from the broker.
            var topic = "plant1/line3/press7/temperature";
            if (TopicFilter.Matches("plant1/line3/#", topic))
            {
                monitor.Seen("press7", Start);
                await hub.PublishAsync("plant1/line3", "press7 temperature 81.5");
            }

            // A timer asks the monitor what changed, and pushes that too.
            foreach (var change in monitor.TakeChanges(Start))
            {
                await hub.PublishAsync("plant1/line3", change.ToString());
            }

            // Two minutes of silence later the screen is told, without asking.
            foreach (var change in monitor.TakeChanges(Start.AddSeconds(130)))
            {
                await hub.PublishAsync("plant1/line3", change.ToString());
            }

            foreach (var line in screen.Received) _output.WriteLine(line);
            Assert.Equal(
                new[] { "press7 temperature 81.5", "press7: Unknown -> Online", "press7: Online -> Offline" },
                screen.Received.ToArray());
        }
    }
}
