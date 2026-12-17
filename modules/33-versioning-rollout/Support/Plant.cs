using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace M33.RunningPlant.Support
{
    // ---- exercises 1, 2 and 6: messages that change over the years --------------------------------

    /// <summary>
    /// A shift's production count, as the current code (message version 3) understands it.
    /// Fields that this version does not know are kept in <see cref="Unknown"/>, so that a message
    /// can be passed on without losing what a newer sender put in it.
    /// </summary>
    public sealed class ProductionReport
    {
        public ProductionReport(string lineId, long good, long scrap, string shift, IDictionary<string, JToken> unknown)
        {
            LineId = lineId;
            Good = good;
            Scrap = scrap;
            Shift = shift;
            Unknown = unknown ?? new Dictionary<string, JToken>();
        }

        public string LineId { get; }

        public long Good { get; }

        public long Scrap { get; }

        public string Shift { get; }

        public IDictionary<string, JToken> Unknown { get; }

        public override string ToString()
        {
            return LineId + ": " + Good + " good, " + Scrap + " scrap, shift " + Shift + (Unknown.Count > 0 ? " (+" + string.Join(", ", Unknown.Keys) + ")" : "");
        }
    }

    /// <summary>What reading a message gave: a report, or every problem found (not only the first).</summary>
    public sealed class ReadResult
    {
        public ReadResult(ProductionReport report, IReadOnlyList<string> errors)
        {
            Report = report;
            Errors = errors;
        }

        public bool Ok
        {
            get { return Errors.Count == 0; }
        }

        /// <summary>null when there are errors.</summary>
        public ProductionReport Report { get; }

        public IReadOnlyList<string> Errors { get; }
    }

    /// <summary>A message from a newer sender than this program understands. It is parked, not guessed at.</summary>
    public sealed class NewerVersionException : Exception
    {
        public NewerVersionException(int version, int newestKnown)
            : base("Message version " + version + " is newer than " + newestKnown + ", the newest this program knows.")
        {
            Version = version;
        }

        public int Version { get; }
    }

    /// <summary>A message kept from production, with what it is known to mean. The raw material of compatibility tests.</summary>
    public sealed class SavedPayload
    {
        public SavedPayload(string name, string json, string lineId, long good, long scrap)
        {
            Name = name;
            Json = json;
            LineId = lineId;
            Good = good;
            Scrap = scrap;
        }

        public string Name { get; }

        public string Json { get; }

        public string LineId { get; }

        public long Good { get; }

        public long Scrap { get; }
    }

    /// <summary>
    /// Real messages, one or more per version, as they were sent by the plants over the years.
    /// In a real code base these are files in a folder (tests/payloads/v1/press-2019.json ...), and a
    /// new one is added whenever a sender changes.
    /// </summary>
    public static class SavedPayloads
    {
        public static IReadOnlyList<SavedPayload> All()
        {
            return new[]
            {
                new SavedPayload("v1 from the 2019 collector", "{\"line\":\"L1\",\"count\":124,\"rejects\":4}", "L1", 120, 4),
                new SavedPayload("v1 with no rejects field", "{\"line\":\"L2\",\"count\":50}", "L2", 50, 0),
                new SavedPayload("v2 from plant B", "{\"version\":2,\"lineId\":\"L3\",\"good\":300,\"scrap\":12}", "L3", 300, 12),
                new SavedPayload("v2 with an extra field from a newer collector", "{\"version\":2,\"lineId\":\"L4\",\"good\":80,\"scrap\":1,\"oee\":0.83}", "L4", 80, 1),
                new SavedPayload("v3 from the current collector", "{\"version\":3,\"lineId\":\"L5\",\"good\":410,\"scrap\":9,\"shift\":\"Night\"}", "L5", 410, 9),
                new SavedPayload("v3 with counts written as 410.0", "{\"version\":3,\"lineId\":\"L6\",\"good\":410.0,\"scrap\":0.0,\"shift\":\"Day\"}", "L6", 410, 0),
            };
        }
    }

    // ---- exercise 3: expand, migrate, contract -------------------------------------------------

    /// <summary>
    /// A database table, small enough to see: rows by id, columns by name, values or null.
    /// Adding a column fills it with null for every row, as ALTER TABLE ... ADD ... NULL does.
    /// </summary>
    public sealed class FakeTable
    {
        private readonly List<string> _columns = new List<string>();
        private readonly SortedDictionary<int, Dictionary<string, object>> _rows = new SortedDictionary<int, Dictionary<string, object>>();

        public FakeTable(params string[] columns)
        {
            _columns.AddRange(columns);
        }

        public IReadOnlyList<string> Columns
        {
            get { return _columns.ToList(); }
        }

        public IReadOnlyList<int> Ids
        {
            get { return _rows.Keys.ToList(); }
        }

        /// <summary>How many single-row writes were made. Backfills are judged by how gently they write.</summary>
        public int Writes { get; private set; }

        public bool Has(string column)
        {
            return _columns.Contains(column);
        }

        public void AddColumn(string column)
        {
            if (Has(column)) throw new InvalidOperationException("Column " + column + " already exists.");
            _columns.Add(column);
            foreach (var row in _rows.Values) row[column] = null;
        }

        public void DropColumn(string column)
        {
            if (!Has(column)) throw new InvalidOperationException("Column " + column + " does not exist.");
            _columns.Remove(column);
            foreach (var row in _rows.Values) row.Remove(column);
        }

        public object Get(int id, string column)
        {
            Check(column);
            Dictionary<string, object> row;
            if (!_rows.TryGetValue(id, out row)) throw new KeyNotFoundException("No row " + id + ".");
            return row[column];
        }

        /// <summary>Insert the row if it is new; then set the given column.</summary>
        public void Set(int id, string column, object value)
        {
            Check(column);
            Dictionary<string, object> row;
            if (!_rows.TryGetValue(id, out row))
            {
                row = _columns.ToDictionary(c => c, c => (object)null);
                _rows[id] = row;
            }

            row[column] = value;
            Writes++;
        }

        private void Check(string column)
        {
            if (!Has(column)) throw new InvalidOperationException("Invalid column name '" + column + "'.");
        }
    }

    /// <summary>Which code is running against the table. The contract step must wait for the old one to be gone everywhere.</summary>
    public enum AppVersion
    {
        /// <summary>v1: reads and writes Count only.</summary>
        OldColumnOnly = 1,

        /// <summary>v2: writes both columns, reads GoodCount and falls back to Count.</summary>
        Transition = 2,

        /// <summary>v3: GoodCount only.</summary>
        NewColumnOnly = 3,
    }

    // ---- exercise 4: feature flags ---------------------------------------------------------------

    /// <summary>How one feature is switched: a global default, overrides per plant and per line, and a kill switch.</summary>
    public sealed class FlagRule
    {
        private readonly Dictionary<string, bool> _plants = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, bool> _lines = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        public FlagRule(bool globalDefault)
        {
            GlobalDefault = globalDefault;
        }

        public bool GlobalDefault { get; }

        public bool Killed { get; private set; }

        public FlagRule ForPlant(string plant, bool on)
        {
            _plants[plant] = on;
            return this;
        }

        public FlagRule ForLine(string plant, string line, bool on)
        {
            _lines[plant + "/" + line] = on;
            return this;
        }

        /// <summary>The kill switch: off everywhere, whatever else says, at once.</summary>
        public FlagRule Kill()
        {
            Killed = true;
            return this;
        }

        public bool TryGetPlant(string plant, out bool on)
        {
            return _plants.TryGetValue(plant, out on);
        }

        public bool TryGetLine(string plant, string line, out bool on)
        {
            return _lines.TryGetValue(plant + "/" + line, out on);
        }
    }

    public enum FlagReason
    {
        UnknownFeature = 0,
        KillSwitch = 1,
        LineOverride = 2,
        PlantOverride = 3,
        GlobalDefault = 4,
    }

    public struct FlagDecision
    {
        public FlagDecision(bool on, FlagReason because)
        {
            On = on;
            Because = because;
        }

        public bool On { get; }

        public FlagReason Because { get; }

        public override string ToString()
        {
            return (On ? "on" : "off") + " (" + Because + ")";
        }
    }

    // ---- exercise 5: blue and green ---------------------------------------------------------------

    /// <summary>
    /// Two installation folders ("blue" and "green") on one server, and a router (a load balancer, an
    /// IIS binding, a service name) that decides which one gets the traffic.
    /// </summary>
    public interface ISlotHost
    {
        string ActiveSlot { get; }

        /// <summary>The version installed in a slot, or null if it is empty.</summary>
        string VersionIn(string slot);

        void Install(string slot, string version);

        void Start(string slot);

        void Stop(string slot);

        /// <summary>Send all traffic to this slot. One step: the other slot stops getting new work at once.</summary>
        void RouteTo(string slot);

        /// <summary>The slot's health endpoint (module 29): is it ready for work?</summary>
        bool IsHealthy(string slot);

        /// <summary>The share of failed requests or messages in the last minute, 0 to 1.</summary>
        double ErrorRate(string slot);
    }

    /// <summary>
    /// Slots for tests. What a version does is scripted: a queue of health answers and a queue of
    /// error rates per version. When a queue runs out, its last answer repeats (healthy and 0 if none was given).
    /// </summary>
    public sealed class FakeSlotHost : ISlotHost
    {
        private readonly Dictionary<string, string> _versions = new Dictionary<string, string> { { "blue", null }, { "green", null } };
        private readonly HashSet<string> _running = new HashSet<string>();
        private readonly Dictionary<string, Script<bool>> _health = new Dictionary<string, Script<bool>>();
        private readonly Dictionary<string, Script<double>> _errors = new Dictionary<string, Script<double>>();
        private readonly List<string> _log = new List<string>();

        public FakeSlotHost(string activeSlot, string version)
        {
            _versions[activeSlot] = version;
            _running.Add(activeSlot);
            ActiveSlot = activeSlot;
        }

        public string ActiveSlot { get; private set; }

        public IReadOnlyList<string> Log
        {
            get { return _log; }
        }

        public bool IsRunning(string slot)
        {
            return _running.Contains(slot);
        }

        public void ScriptHealth(string version, params bool[] answers)
        {
            _health[version] = new Script<bool>(answers, true);
        }

        public void ScriptErrors(string version, params double[] rates)
        {
            _errors[version] = new Script<double>(rates, 0);
        }

        public string VersionIn(string slot)
        {
            return _versions[slot];
        }

        public void Install(string slot, string version)
        {
            if (slot == ActiveSlot) throw new InvalidOperationException("Never install over the slot that has the traffic.");
            _versions[slot] = version;
            _log.Add("install " + version + " in " + slot);
        }

        public void Start(string slot)
        {
            _running.Add(slot);
            _log.Add("start " + slot);
        }

        public void Stop(string slot)
        {
            if (slot == ActiveSlot) throw new InvalidOperationException("Never stop the slot that has the traffic.");
            _running.Remove(slot);
            _log.Add("stop " + slot);
        }

        public void RouteTo(string slot)
        {
            if (!_running.Contains(slot)) throw new InvalidOperationException("Cannot route traffic to " + slot + ": it is not running.");
            ActiveSlot = slot;
            _log.Add("route to " + slot);
        }

        public bool IsHealthy(string slot)
        {
            if (!_running.Contains(slot)) return false;
            Script<bool> script;
            return !_health.TryGetValue(_versions[slot] ?? "", out script) || script.Next();
        }

        public double ErrorRate(string slot)
        {
            Script<double> script;
            return _errors.TryGetValue(_versions[slot] ?? "", out script) ? script.Next() : 0;
        }

        private sealed class Script<T>
        {
            private readonly Queue<T> _answers;
            private T _last;

            public Script(IEnumerable<T> answers, T fallback)
            {
                _answers = new Queue<T>(answers);
                _last = fallback;
            }

            public T Next()
            {
                if (_answers.Count > 0) _last = _answers.Dequeue();
                return _last;
            }
        }
    }

    public enum ReleaseOutcome
    {
        Completed = 0,
        NeverHealthy = 1,
        RolledBack = 2,
    }

    public sealed class ReleaseResult
    {
        public ReleaseResult(ReleaseOutcome outcome, string activeSlot, string activeVersion)
        {
            Outcome = outcome;
            ActiveSlot = activeSlot;
            ActiveVersion = activeVersion;
        }

        public ReleaseOutcome Outcome { get; }

        public string ActiveSlot { get; }

        public string ActiveVersion { get; }

        public override string ToString()
        {
            return Outcome + ": " + ActiveVersion + " in " + ActiveSlot;
        }
    }
}
