using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace M29.Operations.Support
{
    /// <summary>A setting is missing or cannot be used. The message names the setting.</summary>
    public sealed class ConfigurationException : Exception
    {
        public ConfigurationException(string message)
            : base(message)
        {
        }
    }

    /// <summary>A setting points at a secret that the secret store does not have.</summary>
    public sealed class SecretNotFoundException : Exception
    {
        public SecretNotFoundException(string name)
            : base("The secret '" + name + "' was not found in the secret store.")
        {
            Name = name;
        }

        public string Name { get; }
    }

    /// <summary>
    /// Where secrets really live: on Windows a DPAPI-protected file, the Credential Manager,
    /// a vault product. Never the configuration file itself.
    /// </summary>
    public interface ISecretStore
    {
        bool TryGet(string name, out string value);
    }

    public sealed class FakeSecretStore : ISecretStore
    {
        private readonly Dictionary<string, string> _secrets = new Dictionary<string, string>(StringComparer.Ordinal);

        public int Lookups { get; private set; }

        public FakeSecretStore With(string name, string value)
        {
            _secrets[name] = value;
            return this;
        }

        public bool TryGet(string name, out string value)
        {
            Lookups++;
            return _secrets.TryGetValue(name, out value);
        }
    }

    /// <summary>A log that keeps its lines in memory, so tests can look at them.</summary>
    public sealed class FakeLog
    {
        private readonly object _gate = new object();
        private readonly List<string> _lines = new List<string>();

        public IReadOnlyList<string> Lines
        {
            get
            {
                lock (_gate) return _lines.ToArray();
            }
        }

        public void Write(string line)
        {
            lock (_gate) _lines.Add(line);
        }
    }

    /// <summary>
    /// Stands in for Task.Delay in tests: it notes how long the caller wanted to wait and
    /// returns almost at once, so an hour of polling runs in a millisecond.
    /// </summary>
    public sealed class FakeDelay
    {
        private readonly List<TimeSpan> _requested = new List<TimeSpan>();

        public IReadOnlyList<TimeSpan> Requested
        {
            get { return _requested.ToArray(); }
        }

        public async Task Wait(TimeSpan time, CancellationToken stop)
        {
            _requested.Add(time);
            if (_requested.Count > 10000) throw new InvalidOperationException("10,000 waits: the loop does not come to an end.");

            await Task.Yield();
            stop.ThrowIfCancellationRequested();
        }
    }

    public enum HealthStatus
    {
        Healthy = 0,
        Degraded = 1,
        Unhealthy = 2,
    }

    public sealed class HealthResult
    {
        private HealthResult(HealthStatus status, string description)
        {
            Status = status;
            Description = description;
        }

        public HealthStatus Status { get; }

        public string Description { get; }

        public static HealthResult Healthy()
        {
            return new HealthResult(HealthStatus.Healthy, "ok");
        }

        public static HealthResult Degraded(string description)
        {
            return new HealthResult(HealthStatus.Degraded, description);
        }

        public static HealthResult Unhealthy(string description)
        {
            return new HealthResult(HealthStatus.Unhealthy, description);
        }
    }

    /// <summary>One thing the service depends on, and a way to ask whether it is all right.</summary>
    public sealed class HealthCheck
    {
        public HealthCheck(string name, Func<Task<HealthResult>> check)
        {
            Name = name;
            Check = check;
        }

        public string Name { get; }

        public Func<Task<HealthResult>> Check { get; }
    }

    public sealed class HealthEntry
    {
        public HealthEntry(string name, HealthStatus status, string description)
        {
            Name = name;
            Status = status;
            Description = description;
        }

        public string Name { get; }

        public HealthStatus Status { get; }

        public string Description { get; }

        public override string ToString()
        {
            return Name + ": " + Status + " (" + Description + ")";
        }
    }

    public sealed class HealthReport
    {
        public HealthReport(HealthStatus status, IReadOnlyList<HealthEntry> entries)
        {
            Status = status;
            Entries = entries;
        }

        /// <summary>The worst status of all entries.</summary>
        public HealthStatus Status { get; }

        public IReadOnlyList<HealthEntry> Entries { get; }
    }
}
