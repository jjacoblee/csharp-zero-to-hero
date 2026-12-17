using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using M38.AcrossDatabases.Support;
using Microsoft.Data.SqlClient;

namespace M38.AcrossDatabases.Exercises
{
    /// <summary>
    /// The MES and the ERP each record production. They should agree. They do not, always:
    /// a message was lost, a posting was corrected by hand, an interface ran twice. The month-end
    /// question is "where do they differ?". Pulling millions of rows from both sides to compare
    /// them one by one is slow; comparing a few numbers per day is fast, and then only the days
    /// that differ need a closer look.
    /// </summary>
    public static class Reconciler
    {
        // Public, so that Dapper can fill them on every runtime.
        public sealed class DayTotal
        {
            public DateTime Day { get; set; }
            public int Rows { get; set; }
            public int Qty { get; set; }
        }

        public sealed class Row
        {
            public int Id { get; set; }
            public int Qty { get; set; }
        }

        // EXERCISE 4a: For every day in [from, to), compare the number of production records and
        //   the sum of their Qty: dbo.Production in the MES against dbo.Postings in the ERP. Return
        //   only the days where they differ, sorted by day.
        //   - Let each database do its own counting: GROUP BY CAST(ProducedAt AS date), with
        //     COUNT(*) and SUM(Qty), filtered by ProducedAt >= @from AND ProducedAt < @to.
        //     A handful of rows comes back instead of every record.
        //   - The two databases may be on different servers: two connections, two queries, and the
        //     comparison in C#.
        //   - A day that exists on one side only counts as 0 rows and 0 parts on the other.
        public static async Task<List<DayDifference>> CompareDaysAsync(string mesConnectionString, string erpConnectionString, DateTime from, DateTime to)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 4b: For ONE day, list the production records that differ: missing in the ERP,
        //   missing in the MES, or with another Qty. Sorted by production id. Records that agree
        //   are not listed.
        //   - Read Id and Qty of that day from both sides (MES dbo.Production: Id; ERP dbo.Postings:
        //     ProductionId AS Id), into a dictionary per side.
        //   - Go through the ids of BOTH dictionaries (a full outer join, in C#).
        public static async Task<List<RowDifference>> FindDifferencesAsync(string mesConnectionString, string erpConnectionString, DateTime day)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
