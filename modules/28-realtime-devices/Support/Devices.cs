using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace M28.Devices.Support
{
    /// <summary>One measured value: which signal, what value, and when it was measured (UTC).</summary>
    public sealed class Sample
    {
        public Sample(string tag, double value, DateTime at)
        {
            Tag = tag;
            Value = value;
            At = at;
        }

        public string Tag { get; }

        public double Value { get; }

        public DateTime At { get; }

        public override string ToString()
        {
            return Tag + "=" + Value;
        }
    }

    /// <summary>A Modbus device answered, and the answer is "no": it sent an exception code.</summary>
    public sealed class ModbusException : Exception
    {
        public ModbusException(byte code)
            : base("The device answered with Modbus exception code " + code + ".")
        {
            Code = code;
        }

        /// <summary>1 = illegal function, 2 = illegal data address, 3 = illegal data value, 4 = device failure ...</summary>
        public byte Code { get; }
    }

    /// <summary>The bytes that came back are not a valid answer to what was asked.</summary>
    public sealed class ModbusFrameException : Exception
    {
        public ModbusFrameException(string message)
            : base(message)
        {
        }
    }

    /// <summary>Which of the two 16-bit registers of a 32-bit value comes first. Devices disagree.</summary>
    public enum WordOrder
    {
        HighWordFirst,
        LowWordFirst,
    }

    /// <summary>
    /// Where the edge device keeps samples until the server has confirmed them. In production
    /// this is a file, SQLite or a local SQL Server table, so that it survives a power cut.
    /// </summary>
    public sealed class FakeBufferStore
    {
        private readonly List<Sample> _items = new List<Sample>();

        public int Count
        {
            get { return _items.Count; }
        }

        /// <summary>Adds a sample at the end.</summary>
        public void Append(Sample sample)
        {
            _items.Add(sample);
        }

        /// <summary>The oldest samples, up to max, WITHOUT removing them.</summary>
        public IReadOnlyList<Sample> Peek(int max)
        {
            return _items.Take(max).ToList();
        }

        /// <summary>Removes the oldest 'count' samples.</summary>
        public void RemoveOldest(int count)
        {
            _items.RemoveRange(0, Math.Min(count, _items.Count));
        }
    }

    /// <summary>The connection from the edge device to the server. It can be down.</summary>
    public sealed class FakeUplink
    {
        public FakeUplink()
        {
            Batches = new List<IReadOnlyList<Sample>>();
        }

        public bool IsDown { get; set; }

        /// <summary>Test hook: the link breaks after this many more successful sends.</summary>
        public int? BreaksAfter { get; set; }

        /// <summary>Every batch the server received and confirmed, in order.</summary>
        public List<IReadOnlyList<Sample>> Batches { get; }

        public int Attempts { get; private set; }

        public IEnumerable<Sample> Received
        {
            get { return Batches.SelectMany(batch => batch); }
        }

        public Task SendAsync(IReadOnlyList<Sample> batch)
        {
            Attempts++;
            if (Attempts > 10000) throw new InvalidOperationException("10,000 send attempts: a loop does not come to an end.");

            if (BreaksAfter == 0) IsDown = true;
            if (IsDown)
            {
                var source = new TaskCompletionSource<bool>();
                source.SetException(new IOException("The link to the server is down."));
                return source.Task;
            }

            if (BreaksAfter > 0) BreaksAfter--;
            Batches.Add(batch.ToList());
            return Task.FromResult(true);
        }
    }

    /// <summary>One connected screen or program, as a hub sees it.</summary>
    public interface IClientConnection
    {
        string Id { get; }

        Task SendAsync(string message);
    }

    public sealed class FakeClient : IClientConnection
    {
        private readonly TaskCompletionSource<bool> _gate = new TaskCompletionSource<bool>();

        public FakeClient(string id)
        {
            Id = id;
            Received = new List<string>();
        }

        public string Id { get; }

        public List<string> Received { get; }

        /// <summary>The browser tab was closed: every send throws.</summary>
        public bool IsGone { get; set; }

        /// <summary>A slow network: a send does not finish until Release() is called.</summary>
        public bool IsSlow { get; set; }

        public void Release()
        {
            _gate.TrySetResult(true);
        }

        public async Task SendAsync(string message)
        {
            if (IsGone) throw new IOException("The connection " + Id + " is closed.");
            if (IsSlow) await _gate.Task.ConfigureAwait(false);
            Received.Add(message);
        }
    }

    public enum DeviceStatus
    {
        /// <summary>Never heard from.</summary>
        Unknown,

        /// <summary>Heard from recently.</summary>
        Online,

        /// <summary>Quiet for longer than expected. Its last values may be out of date.</summary>
        Stale,

        /// <summary>Quiet for so long that it is considered gone.</summary>
        Offline,
    }

    public sealed class StatusChange
    {
        public StatusChange(string deviceId, DeviceStatus from, DeviceStatus to)
        {
            DeviceId = deviceId;
            From = from;
            To = to;
        }

        public string DeviceId { get; }

        public DeviceStatus From { get; }

        public DeviceStatus To { get; }

        public override string ToString()
        {
            return DeviceId + ": " + From + " -> " + To;
        }
    }
}
