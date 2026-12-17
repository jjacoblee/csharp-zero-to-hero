using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using M36.AdvancedTsql.Support;
using Microsoft.Data.SqlClient;

namespace M36.AdvancedTsql.Exercises
{
    /// <summary>The shift report: how long was each machine not running between two times?</summary>
    public static class DowntimeReport
    {
        // EXERCISE 3: For the window [from, to), one row per machine that was down at all inside it:
        //   DownSeconds (total time in any state other than 'Running') and Stops (how many such
        //   periods touched the window). Most downtime first, then by MachineId.
        //   - A state lasts from its ChangedAt until the NEXT change of the same machine:
        //     LEAD(ChangedAt, 1, @to) OVER (PARTITION BY MachineId ORDER BY ChangedAt).
        //     No next change yet? Then it lasts until the end of the window: the default, @to.
        //   - A machine can already be stopped when the window starts. Keep every period that
        //     ENDS after @from, and cut (clip) both ends to the window before measuring.
        //   - DATEDIFF(SECOND, start, end), then SUM and COUNT per machine.
        public static async Task<List<Downtime>> GetAsync(string connectionString, DateTime from, DateTime to)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
