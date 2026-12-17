using System;
using System.Collections.Generic;
using M34.LegacyCode.Support;

namespace M34.LegacyCode.Solutions
{
    /// <summary>
    /// The legacy shift report, with its two seams filled in by the test: a fixed time instead of the
    /// server's clock, and rows from memory instead of the plant database. Build() itself is the old,
    /// unchanged code, so a test of this class is a test of the real report logic.
    /// </summary>
    public sealed class TestableShiftReport : LegacyShiftReport
    {
        private readonly DateTime _now;
        private readonly IList<CountRow> _rows;

        public TestableShiftReport(DateTime now, IList<CountRow> rows)
        {
            _now = now;
            _rows = rows;
        }

        /// <summary>The window the report asked the "database" for, so a test can check it.</summary>
        public DateTime AskedFrom { get; private set; }

        public DateTime AskedTo { get; private set; }

        public string AskedLine { get; private set; }

        // EXERCISE 3a: The report's clock: the fixed time from the constructor.
        protected override DateTime Now()
        {
            return _now;
        }

        // EXERCISE 3b: The report's database: remember what was asked (line, from, to), then
        //   return only the rows with from <= At < to. (The real query has that WHERE clause, so a
        //   test double that ignores it would hide a wrong window.)
        protected override IList<CountRow> LoadCounts(string lineId, DateTime from, DateTime to)
        {
            AskedLine = lineId;
            AskedFrom = from;
            AskedTo = to;

            var inWindow = new List<CountRow>();
            foreach (var row in _rows)
            {
                if (row.At >= from && row.At < to) inWindow.Add(row);
            }

            return inWindow;
        }
    }
}
