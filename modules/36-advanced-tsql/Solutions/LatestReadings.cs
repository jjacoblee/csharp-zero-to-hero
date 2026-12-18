using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using M36.AdvancedTsql.Support;
using Microsoft.Data.SqlClient;

namespace M36.AdvancedTsql.Solutions
{
    /// <summary>The dashboard question: what is every machine's temperature right now?</summary>
    public static class LatestReadings
    {
        // EXERCISE 1: One row per MACHINE (Equipment rows with Level = 'Machine'), ordered by Id,
        //   with its newest reading. A machine without readings is in the list with nulls.
        //   - Number each machine's readings, newest first: ROW_NUMBER() OVER (PARTITION BY ... ORDER BY ...).
        //     Two readings can have the same time; the one with the higher Id is the newer one.
        //   - A window function cannot go in WHERE, so number the rows in a CTE (WITH ... AS) first.
        //   - LEFT JOIN the machines to the rows numbered 1. One query, one round trip.
        public static async Task<List<LatestReading>> GetAsync(string connectionString)
        {
            const string sql = @"
WITH ranked AS
(
    SELECT MachineId, ReadAt, Temperature,
           ROW_NUMBER() OVER (PARTITION BY MachineId ORDER BY ReadAt DESC, Id DESC) AS Rn
    FROM dbo.Readings
)
SELECT e.Id AS MachineId, e.Name AS MachineName, r.ReadAt, r.Temperature
FROM dbo.Equipment AS e
LEFT JOIN ranked AS r ON r.MachineId = e.Id AND r.Rn = 1
WHERE e.Level = N'Machine'
ORDER BY e.Id;";

            using (var connection = new SqlConnection(connectionString))
            {
                var rows = await connection.QueryAsync<LatestReading>(sql).ConfigureAwait(false);
                return rows.ToList();
            }
        }
    }
}
