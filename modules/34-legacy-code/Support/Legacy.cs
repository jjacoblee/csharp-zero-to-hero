using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// The "legacy" code of this module, and the small types around it. You read this code; you do not
// change it. That is the point: in real life it is 4,000 lines, nobody fully understands it, and
// shipping depends on it every day.

namespace M34.LegacyCode.Support
{
    // ---- Orders ------------------------------------------------------------------------------------

    public sealed class Order
    {
        public Order(long orderId, string customer, string country, decimal weightKg, bool express)
        {
            OrderId = orderId;
            Customer = customer;
            Country = country;
            WeightKg = weightKg;
            Express = express;
        }

        public long OrderId { get; }

        public string Customer { get; }

        public string Country { get; }

        public decimal WeightKg { get; }

        public bool Express { get; }

        public override string ToString()
        {
            return "#" + OrderId + " " + Customer + " " + Country + " "
                + WeightKg.ToString(CultureInfo.InvariantCulture) + "kg" + (Express ? " express" : "");
        }
    }

    // ---- Golden master snapshots (exercise 1) ---------------------------------------------------------

    /// <summary>One input's part of a snapshot: its heading and the output lines under it.</summary>
    public sealed class SnapshotBlock
    {
        public SnapshotBlock(string heading)
        {
            Heading = heading;
            Lines = new List<string>();
        }

        public string Heading { get; }

        public List<string> Lines { get; }
    }

    // ---- The 2009 label printer ----------------------------------------------------------------------

    /// <summary>
    /// The shipping-label printer every plant uses. Written in 2009, changed by six people since.
    /// It is deterministic (same order, same label), which is what makes a golden master possible.
    /// Some of what it does is a bug. Some "bugs" are things a customer now depends on. You cannot
    /// tell which from the code, so the first job is to record exactly what it does.
    /// </summary>
    public class LegacyLabelPrinter
    {
        private readonly Func<Order, string> _acmeBarcode;

        // The one change made for the Acme project (exercise 4): an optional barcode, passed in.
        // With no barcode the printer behaves exactly as it did before, byte for byte.
        public LegacyLabelPrinter(Func<Order, string> acmeBarcode = null)
        {
            _acmeBarcode = acmeBarcode;
        }

        public string Print(Order o)
        {
            var sb = new StringBuilder();
            string c = o.Country;
            // 2011 RK: UK labels rejected by the carrier, they want GB
            if (c == "UK") c = "GB";
            string svc;
            if (o.WeightKg > 30) svc = "FREIGHT";
            else if (o.Express) svc = "EXPRESS 24H";
            else if (c != "DE") svc = "INTL";
            else svc = "STANDARD";
            sb.Append(o.Express && svc != "FREIGHT" ? "EXPRESS " : "");
            sb.Append("ORDER " + o.OrderId.ToString("D8"));
            sb.Append("\n");
            string cust = o.Customer == null ? "" : o.Customer.Trim().ToUpper();
            if (cust == "ACME") cust = "ACME CORP"; // 2014: their scanners look for CORP
            if (cust.Length > 20) cust = cust.Substring(0, 20);
            sb.Append("TO: " + cust + " / " + c + "\n");
            decimal w = o.WeightKg;
            string ws;
            if (w < 0.5m) ws = "<0.5";
            else
            {
                w = Math.Ceiling(w * 10) / 10;
                ws = w.ToString(CultureInfo.InvariantCulture);
                // 2016 MW: show "2.0" not "2" (the forklift app parses the decimal point)
                if (ws.IndexOf('.') < 0 && w < 10) ws = ws + ".0";
            }
            sb.Append("W: " + ws + " KG");
            if (svc == "FREIGHT") sb.Append(" HEAVY");
            sb.Append("\n");
            sb.Append("SVC: " + svc);
            if (_acmeBarcode != null && cust == "ACME CORP")
            {
                sb.Append("\n");
                sb.Append("SSCC: " + _acmeBarcode(o));
            }
            return sb.ToString();
        }
    }

    // ---- The shift report, with its hidden dependencies ---------------------------------------------------

    public sealed class CountRow
    {
        public CountRow(DateTime at, long good, long scrap)
        {
            At = at;
            Good = good;
            Scrap = scrap;
        }

        public DateTime At { get; }

        public long Good { get; }

        public long Scrap { get; }
    }

    /// <summary>
    /// Builds the text of the shift report for one line. Originally it called DateTime.Now and the
    /// plant database directly, in the middle of the method, so it could not run anywhere but on the
    /// plant server. The only change made so far is the smallest safe one: those two calls were
    /// moved into protected virtual methods (an "extract and override" seam). Nothing else changed.
    /// </summary>
    public class LegacyShiftReport
    {
        public string Build(string lineId)
        {
            var now = Now();
            DateTime start;
            string shift;
            // shifts: A 06-14, B 14-22, C 22-06 (C belongs to the day it STARTED on)
            if (now.Hour >= 6 && now.Hour < 14) { shift = "A"; start = now.Date.AddHours(6); }
            else if (now.Hour >= 14 && now.Hour < 22) { shift = "B"; start = now.Date.AddHours(14); }
            else if (now.Hour >= 22) { shift = "C"; start = now.Date.AddHours(22); }
            else { shift = "C"; start = now.Date.AddDays(-1).AddHours(22); }
            var rows = LoadCounts(lineId, start, start.AddHours(8));
            long good = 0, scrap = 0;
            foreach (var r in rows) { good += r.Good; scrap += r.Scrap; }
            var total = good + scrap;
            var pct = total == 0 ? 0 : Math.Round(scrap * 100.0 / total, 1);
            return "Line " + lineId + " · shift " + shift + " · " + start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                + "\n good " + good + " scrap " + scrap + " (" + pct.ToString("0.0", CultureInfo.InvariantCulture) + " %)";
        }

        // Seam 1: was "DateTime.Now" in the middle of Build.
        protected virtual DateTime Now()
        {
            return DateTime.Now;
        }

        // Seam 2: was a SqlConnection to PLANT-SQL-01 in the middle of Build. Here it fails the way the
        // real one fails on a developer's PC or a build server: there is no plant database there.
        protected virtual IList<CountRow> LoadCounts(string lineId, DateTime from, DateTime to)
        {
            throw new InvalidOperationException("Cannot reach PLANT-SQL-01 (the plant database is not available here).");
        }
    }

    // ---- Label services for the strangler (exercise 5) ------------------------------------------------------

    public interface ILabelHandler
    {
        string Handle(string operation, Order order);
    }

    /// <summary>A label service that answers "<name>:<operation>:<order id>" and counts its calls.</summary>
    public sealed class FakeLabelHandler : ILabelHandler
    {
        private readonly string _name;
        private readonly Dictionary<string, int> _calls = new Dictionary<string, int>();

        public FakeLabelHandler(string name)
        {
            _name = name;
        }

        public int Calls { get; private set; }

        public int CallsFor(string operation)
        {
            int n;
            return _calls.TryGetValue(operation, out n) ? n : 0;
        }

        public string Handle(string operation, Order order)
        {
            Calls++;
            int n;
            _calls.TryGetValue(operation, out n);
            _calls[operation] = n + 1;
            return _name + ":" + operation + ":" + order.OrderId;
        }
    }

    // ---- Parallel run (exercise 6) --------------------------------------------------------------------------

    /// <summary>One input where the old and the new code disagreed.</summary>
    public sealed class Mismatch<TIn>
    {
        public Mismatch(TIn input, string legacy, string candidate)
        {
            Input = input;
            Legacy = legacy;
            Candidate = candidate;
        }

        public TIn Input { get; }

        /// <summary>What the old code did: its value, or "threw ExceptionType".</summary>
        public string Legacy { get; }

        /// <summary>What the new code did: its value, or "threw ExceptionType".</summary>
        public string Candidate { get; }

        public override string ToString()
        {
            return Input + ": legacy " + Legacy + " | new " + Candidate;
        }
    }

    // ---- Sample orders ------------------------------------------------------------------------------------------

    public static class SampleOrders
    {
        /// <summary>A small, varied set of orders, as they come from the order system.</summary>
        public static IReadOnlyList<Order> Mixed()
        {
            return new[]
            {
                new Order(1001, "Bosch", "DE", 1.25m, false),
                new Order(1002, "acme", "US", 12m, true),
                new Order(1003, "Tata Steel Europe Limited", "UK", 31.5m, false),
                new Order(1004, "Siemens", "DE", 0.3m, true),
                new Order(1005, "  Acme ", "uk", 2m, false),
                new Order(1006, "Volvo", "SE", 9.96m, false),
            };
        }
    }
}
