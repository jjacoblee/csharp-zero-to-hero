using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Dapper;
using M37.SqlPerformance.Support;
using Microsoft.Data.SqlClient;

namespace M37.SqlPerformance.Exercises
{
    /// <summary>"The report is slow." Before changing anything: how much work does each query do?</summary>
    public static class QueryMeter
    {
        // EXERCISE 1a: SQL Server reports STATISTICS IO as text messages like
        //     Table 'Readings'. Scan count 1, logical reads 1712, physical reads 0, ...
        //   One message can hold several lines. Return the logical reads per table name, adding up
        //   when a table appears more than once. Lines about anything else are ignored.
        public static Dictionary<string, long> ParseLogicalReads(string message)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 1b: Run 'sql' (with Dapper and 'parameters') and measure it:
        //   - Subscribe to connection.InfoMessage BEFORE opening; that is where the messages arrive.
        //     Add what ParseLogicalReads finds in e.Message to a running total per table.
        //   - Open, then send "SET STATISTICS IO ON;" on the same connection.
        //   - Time the query with a Stopwatch, count the rows it returned.
        public static async Task<Measurement> MeasureAsync(string connectionString, string sql, object parameters = null)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
