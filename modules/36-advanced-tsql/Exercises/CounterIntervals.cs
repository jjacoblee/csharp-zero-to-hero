using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using M36.AdvancedTsql.Support;
using Microsoft.Data.SqlClient;

namespace M36.AdvancedTsql.Exercises
{
    /// <summary>A PLC counter only ever says "1,250 parts since I started". How many per interval?</summary>
    public static class CounterIntervals
    {
        // EXERCISE 2: For one machine, one row per pair of neighbouring samples, oldest first:
        //   FromTime (the earlier sample), ToTime (the later one), Parts made in between, and
        //   RunningTotal, the sum of Parts up to and including this row.
        //   - LAG(column) OVER (ORDER BY SampledAt) reads the value of the PREVIOUS row.
        //   - The first sample has no previous one: it starts no interval.
        //   - A counter that went DOWN was reset (PLC restart, rollover). It counted from 0, so the
        //     parts in that interval are the new value itself.
        //   - SUM(...) OVER (ORDER BY ... ROWS UNBOUNDED PRECEDING) is a running total.
        public static async Task<List<CounterInterval>> GetAsync(string connectionString, int machineId)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
