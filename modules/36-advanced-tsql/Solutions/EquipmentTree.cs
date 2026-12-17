using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using M36.AdvancedTsql.Support;
using Microsoft.Data.SqlClient;

namespace M36.AdvancedTsql.Solutions
{
    /// <summary>"Everything under Packaging": a tree of unknown depth, in one query.</summary>
    public static class EquipmentTree
    {
        // EXERCISE 4: The node 'rootId' and everything below it, at any depth, ordered by Path.
        //   Depth is 0 for the root, 1 for its children, and so on. Path is the names from the
        //   root down, joined with " / ": "Packaging / Line 1 / Filler 1".
        //   - A recursive CTE: an anchor SELECT (the root), UNION ALL, and a SELECT that joins
        //     dbo.Equipment to the CTE itself (the children of the rows found so far).
        //   - Both halves must produce the same column types: CAST the Path to nvarchar(400) in both.
        //   - Bad data can make a loop (a machine that is its own grandparent). End the statement
        //     with OPTION (MAXRECURSION 32), so a loop fails fast instead of running on.
        //   An unknown rootId gives an empty list.
        public static async Task<List<EquipmentNode>> GetSubtreeAsync(string connectionString, int rootId)
        {
            const string sql = @"
WITH tree AS
(
    SELECT Id, Name, Level, 0 AS Depth, CAST(Name AS nvarchar(400)) AS Path
    FROM dbo.Equipment
    WHERE Id = @rootId

    UNION ALL

    SELECT child.Id, child.Name, child.Level, parent.Depth + 1,
           CAST(parent.Path + N' / ' + child.Name AS nvarchar(400))
    FROM dbo.Equipment AS child
    JOIN tree AS parent ON child.ParentId = parent.Id
)
SELECT Id, Name, Level, Depth, Path
FROM tree
ORDER BY Path
OPTION (MAXRECURSION 32);";

            using (var connection = new SqlConnection(connectionString))
            {
                var rows = await connection.QueryAsync<EquipmentNode>(sql, new { rootId }).ConfigureAwait(false);
                return rows.ToList();
            }
        }
    }
}
