using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;

namespace M37.SqlPerformance.Exercises
{
    /// <summary>The dashboard query (KnownQueries.Dashboard) scans 200,000 rows every 5 seconds.</summary>
    public static class IndexDesign
    {
        // EXERCISE 3a: Create ONE index, named IX_Readings_Dashboard, that lets this query
        //     SELECT ReadAt, Temperature FROM dbo.Readings
        //     WHERE MachineId = @machineId AND ReadAt >= @from ORDER BY ReadAt
        //   seek straight to its rows, already in order (no Sort), without going back to the table
        //   for each row (no Key Lookup).
        //   - Key columns: first the one compared with =, then the one with the range and the order.
        //   - INCLUDE (...) the other column the query returns: it is stored in the index, but not
        //     sorted by.
        public static async Task CreateIndexAsync(string connectionString)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 3b: Every index costs time on every INSERT and UPDATE. Find the ones that are
        //   paying that cost for nothing: the nonclustered indexes of dbo.Readings that no query has
        //   used (no seeks, scans or lookups) since SQL Server started. Names, sorted.
        //   - sys.indexes lists the indexes (type = 2 is nonclustered).
        //   - sys.dm_db_index_usage_stats counts their use. An index that was never used has NO
        //     row there, so LEFT JOIN it, match on object_id, index_id and database_id = DB_ID(),
        //     and treat a missing row as 0.
        public static async Task<List<string>> UnusedIndexesAsync(string connectionString)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
