using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Dapper;
using M37.SqlPerformance.Support;
using Microsoft.Data.SqlClient;

namespace M37.SqlPerformance.Solutions
{
    /// <summary>"The report is slow." Before changing anything: how much work does each query do?</summary>
    public static class QueryMeter
    {
        private static readonly Regex TableLine = new Regex(@"Table '([^']+)'\. Scan count \d+, logical reads (\d+)");

        // EXERCISE 1a: SQL Server reports STATISTICS IO as text messages like
        //     Table 'Readings'. Scan count 1, logical reads 1712, physical reads 0, ...
        //   One message can hold several lines. Return the logical reads per table name, adding up
        //   when a table appears more than once. Lines about anything else are ignored.
        public static Dictionary<string, long> ParseLogicalReads(string message)
        {
            var reads = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (Match match in TableLine.Matches(message))
            {
                var table = match.Groups[1].Value;
                long count;
                reads.TryGetValue(table, out count);
                reads[table] = count + long.Parse(match.Groups[2].Value);
            }

            return reads;
        }

        // EXERCISE 1b: Run 'sql' (with Dapper and 'parameters') and measure it:
        //   - Subscribe to connection.InfoMessage BEFORE opening; that is where the messages arrive.
        //     Add what ParseLogicalReads finds in e.Message to a running total per table.
        //   - Open, then send "SET STATISTICS IO ON;" on the same connection.
        //   - Time the query with a Stopwatch, count the rows it returned.
        public static async Task<Measurement> MeasureAsync(string connectionString, string sql, object parameters = null)
        {
            var result = new Measurement();
            using (var connection = new SqlConnection(connectionString))
            {
                connection.InfoMessage += (sender, e) =>
                {
                    foreach (var pair in ParseLogicalReads(e.Message))
                    {
                        long count;
                        result.ReadsPerTable.TryGetValue(pair.Key, out count);
                        result.ReadsPerTable[pair.Key] = count + pair.Value;
                    }
                };

                await connection.OpenAsync().ConfigureAwait(false);
                await connection.ExecuteAsync("SET STATISTICS IO ON;").ConfigureAwait(false);

                var watch = Stopwatch.StartNew();
                var rows = await connection.QueryAsync(sql, parameters).ConfigureAwait(false);
                watch.Stop();

                result.Rows = rows.Count();
                result.Elapsed = watch.Elapsed;
            }

            result.LogicalReads = result.ReadsPerTable.Values.Sum();
            return result;
        }
    }
}
