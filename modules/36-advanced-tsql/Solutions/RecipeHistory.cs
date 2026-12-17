using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using M36.AdvancedTsql.Support;
using Microsoft.Data.SqlClient;

namespace M36.AdvancedTsql.Solutions
{
    /// <summary>"The bad batch ran at 02:00. What was the recipe at that moment?"</summary>
    public static class RecipeHistory
    {
        // EXERCISE 6a: The version of recipe 'id' that was current at 'atUtc', or null if the
        //   recipe did not exist then. dbo.Recipes is a temporal table: SQL Server keeps every old
        //   version, and FROM dbo.Recipes FOR SYSTEM_TIME AS OF @at reads the table as it was.
        //   - The server's times are UTC. So is 'atUtc'.
        //   - Dapper sends a DateTime as the old 'datetime' type, which is rounded to 1/300 of a
        //     second. Send it as DbType.DateTime2 (DynamicParameters.Add(name, value, DbType.DateTime2)).
        public static async Task<RecipeVersion> GetAsOfAsync(string connectionString, int id, DateTime atUtc)
        {
            const string sql = @"
SELECT Id, Name, TargetTemp, MixSeconds, ChangedBy, ValidFrom, ValidTo
FROM   dbo.Recipes FOR SYSTEM_TIME AS OF @at
WHERE  Id = @id;";

            var parameters = new DynamicParameters();
            parameters.Add("id", id);
            parameters.Add("at", atUtc, DbType.DateTime2);

            using (var connection = new SqlConnection(connectionString))
            {
                return await connection.QuerySingleOrDefaultAsync<RecipeVersion>(sql, parameters).ConfigureAwait(false);
            }
        }

        // EXERCISE 6b: Every version of recipe 'id', oldest first: FOR SYSTEM_TIME ALL.
        public static async Task<List<RecipeVersion>> GetHistoryAsync(string connectionString, int id)
        {
            const string sql = @"
SELECT Id, Name, TargetTemp, MixSeconds, ChangedBy, ValidFrom, ValidTo
FROM   dbo.Recipes FOR SYSTEM_TIME ALL
WHERE  Id = @id
ORDER BY ValidFrom;";

            using (var connection = new SqlConnection(connectionString))
            {
                var rows = await connection.QueryAsync<RecipeVersion>(sql, new { id }).ConfigureAwait(false);
                return rows.ToList();
            }
        }
    }
}
