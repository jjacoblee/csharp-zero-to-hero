using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;

namespace M37.SqlPerformance.Support
{
    /// <summary>What running one command cost.</summary>
    public sealed class Cost<T>
    {
        public T Result { get; set; }
        /// <summary>8 KB pages read from memory, over all tables. The number to compare.</summary>
        public long LogicalReads { get; set; }
        public TimeSpan Elapsed { get; set; }

        public override string ToString() => Result + " (" + LogicalReads + " logical reads, " + Elapsed.TotalMilliseconds.ToString("0") + " ms)";
    }

    /// <summary>
    /// The tests' own way to measure a command. It does what exercise 1 asks you to build, so that
    /// the tests of the other exercises do not depend on your exercise 1.
    /// </summary>
    public static class Measure
    {
        private static readonly Regex Reads = new Regex(@"Table '([^']+)'\. Scan count \d+, logical reads (\d+)");

        /// <summary>Runs a command that returns one value, with SET STATISTICS IO ON.</summary>
        public static async Task<Cost<T>> ScalarAsync<T>(string connectionString, CommandDefinition command)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                long reads = 0;
                connection.InfoMessage += (sender, e) =>
                {
                    foreach (Match m in Reads.Matches(e.Message)) reads += long.Parse(m.Groups[2].Value);
                };
                await connection.OpenAsync();
                await connection.ExecuteAsync("SET STATISTICS IO ON;");
                var watch = Stopwatch.StartNew();
                var result = await connection.ExecuteScalarAsync<T>(command);
                watch.Stop();
                return new Cost<T> { Result = result, LogicalReads = reads, Elapsed = watch.Elapsed };
            }
        }

        /// <summary>
        /// Runs a query and returns the ACTUAL execution plan as XML (SET STATISTICS XML ON): what
        /// SQL Server really did, with the real row counts.
        /// </summary>
        public static async Task<string> ActualPlanAsync(string connectionString, CommandDefinition command)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();
                await connection.ExecuteAsync("SET STATISTICS XML ON;");
                using (var grid = await connection.QueryMultipleAsync(command))
                {
                    await grid.ReadAsync();                        // the query's own rows
                    return await grid.ReadSingleAsync<string>();   // then one row with the plan
                }
            }
        }

        /// <summary>The physical operators in a plan, e.g. "Index Seek", "Key Lookup", "Sort".</summary>
        public static List<string> Operators(string planXml)
        {
            return Regex.Matches(planXml, "PhysicalOp=\"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).ToList();
        }
    }
}
