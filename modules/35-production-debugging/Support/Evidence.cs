using System;
using System.Collections.Generic;

// The evidence a production problem leaves behind, as plain data: metric samples, request timings,
// a thread dump, heap snapshots, a change log and log lines from several servers. In real life the
// tools in the README collect these; here they are small classes you can build in a test.

namespace M35.ProductionDebugging.Support
{
    // ---- Alerts (exercise 1) --------------------------------------------------------------------------

    public enum AlertChange
    {
        None,
        Fired,
        Cleared,
    }

    // ---- Requests (exercise 2) --------------------------------------------------------------------------

    public sealed class RequestRecord
    {
        public RequestRecord(string endpoint, string lineId, double milliseconds)
        {
            Endpoint = endpoint;
            LineId = lineId;
            Milliseconds = milliseconds;
        }

        public string Endpoint { get; }

        public string LineId { get; }

        public double Milliseconds { get; }
    }

    public sealed class LatencyRow
    {
        public LatencyRow(string key, int count, double p50, double p99)
        {
            Key = key;
            Count = count;
            P50 = p50;
            P99 = p99;
        }

        public string Key { get; }

        public int Count { get; }

        public double P50 { get; }

        public double P99 { get; }

        public override string ToString()
        {
            return Key + ": " + Count + " requests, p50 " + P50 + " ms, p99 " + P99 + " ms";
        }
    }

    // ---- A thread dump (exercise 3) ---------------------------------------------------------------------

    /// <summary>
    /// One thread in a dump: the locks it holds, and the lock it is waiting for (null when it is not
    /// waiting for a lock: running, sleeping, or stuck in a call that never returns).
    /// dotnet-dump's "syncblk" and "clrstack" commands, or a SQL Server blocking report, give you this.
    /// </summary>
    public sealed class ThreadState
    {
        public ThreadState(string thread, string waitsFor, params string[] holds)
        {
            Thread = thread;
            WaitsFor = waitsFor;
            Holds = holds;
        }

        public string Thread { get; }

        public IReadOnlyList<string> Holds { get; }

        public string WaitsFor { get; }

        /// <summary>What the thread is doing when it is not waiting for a lock, e.g. "in SqlCommand.ExecuteReader".</summary>
        public string Doing { get; set; }
    }

    // ---- Heap snapshots (exercise 4) ---------------------------------------------------------------------

    /// <summary>Bytes in use per type at one moment, as dotnet-gcdump or a memory profiler reports it.</summary>
    public sealed class HeapSnapshot
    {
        public HeapSnapshot(DateTime takenAt, IDictionary<string, long> bytesByType)
        {
            TakenAt = takenAt;
            BytesByType = new Dictionary<string, long>(bytesByType);
        }

        public DateTime TakenAt { get; }

        public IReadOnlyDictionary<string, long> BytesByType { get; }
    }

    public sealed class LeakSuspect
    {
        public LeakSuspect(string type, long firstBytes, long lastBytes, double bytesPerHour)
        {
            Type = type;
            FirstBytes = firstBytes;
            LastBytes = lastBytes;
            BytesPerHour = bytesPerHour;
        }

        public string Type { get; }

        public long FirstBytes { get; }

        public long LastBytes { get; }

        public double BytesPerHour { get; }

        public override string ToString()
        {
            return Type + ": " + FirstBytes + " -> " + LastBytes + " bytes (+" + Math.Round(BytesPerHour) + " per hour)";
        }
    }

    // ---- Changes (exercise 5) ---------------------------------------------------------------------------

    /// <summary>
    /// Anything that changed: a release, a config edit, a Windows update, a PLC firmware, a new
    /// line coming online. Production problems start with a change far more often than not.
    /// </summary>
    public sealed class ChangeRecord
    {
        public ChangeRecord(DateTime at, string what, string who)
        {
            At = at;
            What = what;
            Who = who;
        }

        public DateTime At { get; }

        public string What { get; }

        public string Who { get; }

        public override string ToString()
        {
            return At.ToString("yyyy-MM-dd HH:mm") + " " + What + " (" + Who + ")";
        }
    }

    // ---- Logs (exercise 6) ---------------------------------------------------------------------------------

    /// <summary>One log line as the server wrote it, with the server's own clock.</summary>
    public sealed class LogLine
    {
        public LogLine(string server, DateTime serverTime, string correlationId, string text)
        {
            Server = server;
            ServerTime = serverTime;
            CorrelationId = correlationId;
            Text = text;
        }

        public string Server { get; }

        public DateTime ServerTime { get; }

        public string CorrelationId { get; }

        public string Text { get; }
    }

    public sealed class TimelineEntry
    {
        public TimelineEntry(DateTime at, string server, string text)
        {
            At = at;
            Server = server;
            Text = text;
        }

        /// <summary>Corrected to the reference clock.</summary>
        public DateTime At { get; }

        public string Server { get; }

        public string Text { get; }
    }

    // ---- Sample evidence ------------------------------------------------------------------------------------

    public static class Samples
    {
        /// <summary>The thread dump of the MES integration service at 02:14, before anyone restarted it.</summary>
        public static IReadOnlyList<ThreadState> HungService()
        {
            return new[]
            {
                new ThreadState("T1 (order poller)", "LineCache", "OrderQueue"),
                new ThreadState("T5 (line sync)", "OrderQueue", "LineCache"),
                new ThreadState("T9 (HTTP request)", "OrderQueue"),
                new ThreadState("T12 (HTTP request)", "LineCache"),
                new ThreadState("T14 (heartbeat)", null) { Doing = "Thread.Sleep" },
            };
        }

        /// <summary>Four heap snapshots of the service, an hour apart.</summary>
        public static IReadOnlyList<HeapSnapshot> FourHours()
        {
            var start = new DateTime(2026, 3, 14, 8, 0, 0);
            return new[]
            {
                Heap(start, 2100000, 410000, 9800000, 120000),
                Heap(start.AddHours(1), 4300000, 395000, 9900000, 180000),
                Heap(start.AddHours(2), 6400000, 420000, 9700000, 175000),
                Heap(start.AddHours(3), 8600000, 405000, 9850000, 240000),
            };
        }

        private static HeapSnapshot Heap(DateTime at, long handlers, long strings, long buffers, long cache)
        {
            return new HeapSnapshot(at, new Dictionary<string, long>
            {
                { "TagChangedHandler", handlers },
                { "System.String", strings },
                { "System.Byte[]", buffers },
                { "LineCacheEntry", cache },
            });
        }
    }
}
