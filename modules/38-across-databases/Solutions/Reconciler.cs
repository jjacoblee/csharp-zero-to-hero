using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using M38.AcrossDatabases.Support;
using Microsoft.Data.SqlClient;

namespace M38.AcrossDatabases.Solutions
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
            const string perDay = @"
SELECT CAST(ProducedAt AS date) AS Day, COUNT(*) AS Rows, SUM(Qty) AS Qty
FROM {0}
WHERE ProducedAt >= @from AND ProducedAt < @to
GROUP BY CAST(ProducedAt AS date);";

            Dictionary<DateTime, DayTotal> mes, erp;
            using (var connection = new SqlConnection(mesConnectionString))
            {
                mes = (await connection.QueryAsync<DayTotal>(string.Format(perDay, "dbo.Production"), new { from, to }).ConfigureAwait(false))
                    .ToDictionary(d => d.Day);
            }

            using (var connection = new SqlConnection(erpConnectionString))
            {
                erp = (await connection.QueryAsync<DayTotal>(string.Format(perDay, "dbo.Postings"), new { from, to }).ConfigureAwait(false))
                    .ToDictionary(d => d.Day);
            }

            var none = new DayTotal();
            var differences = new List<DayDifference>();
            foreach (var day in mes.Keys.Union(erp.Keys).OrderBy(d => d))
            {
                DayTotal m, e;
                if (!mes.TryGetValue(day, out m)) m = none;
                if (!erp.TryGetValue(day, out e)) e = none;
                if (m.Rows != e.Rows || m.Qty != e.Qty)
                {
                    differences.Add(new DayDifference { Day = day, MesCount = m.Rows, MesQty = m.Qty, ErpCount = e.Rows, ErpQty = e.Qty });
                }
            }

            return differences;
        }

        // EXERCISE 4b: For ONE day, list the production records that differ: missing in the ERP,
        //   missing in the MES, or with another Qty. Sorted by production id. Records that agree
        //   are not listed.
        //   - Read Id and Qty of that day from both sides (MES dbo.Production: Id; ERP dbo.Postings:
        //     ProductionId AS Id), into a dictionary per side.
        //   - Go through the ids of BOTH dictionaries (a full outer join, in C#).
        public static async Task<List<RowDifference>> FindDifferencesAsync(string mesConnectionString, string erpConnectionString, DateTime day)
        {
            var from = day.Date;
            var to = from.AddDays(1);

            Dictionary<int, int> mes, erp;
            using (var connection = new SqlConnection(mesConnectionString))
            {
                mes = (await connection.QueryAsync<Row>(
                        "SELECT Id, Qty FROM dbo.Production WHERE ProducedAt >= @from AND ProducedAt < @to;", new { from, to }).ConfigureAwait(false))
                    .ToDictionary(r => r.Id, r => r.Qty);
            }

            using (var connection = new SqlConnection(erpConnectionString))
            {
                erp = (await connection.QueryAsync<Row>(
                        "SELECT ProductionId AS Id, Qty FROM dbo.Postings WHERE ProducedAt >= @from AND ProducedAt < @to;", new { from, to }).ConfigureAwait(false))
                    .ToDictionary(r => r.Id, r => r.Qty);
            }

            var differences = new List<RowDifference>();
            foreach (var id in mes.Keys.Union(erp.Keys).OrderBy(i => i))
            {
                int m, e;
                var inMes = mes.TryGetValue(id, out m);
                var inErp = erp.TryGetValue(id, out e);
                if (inMes && inErp && m == e) continue;

                differences.Add(new RowDifference
                {
                    ProductionId = id,
                    MesQty = inMes ? m : (int?)null,
                    ErpQty = inErp ? e : (int?)null,
                });
            }

            return differences;
        }
    }
}
