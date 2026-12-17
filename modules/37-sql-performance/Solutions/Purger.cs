using System;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;

namespace M37.SqlPerformance.Solutions
{
    /// <summary>A year of old events must go. The line keeps writing new ones while it happens.</summary>
    public static class Purger
    {
        // EXERCISE 7: Delete every row of dbo.OldEvents with At < 'cutoff', in batches of at most
        //   'batchSize' rows, each batch its own short transaction. Return how many were deleted.
        //   - First check 'batchSize': 1 to 4,000, else ArgumentOutOfRangeException. Above about
        //     5,000 locks SQL Server may escalate to a lock on the WHOLE table, and the line's
        //     inserts wait until the batch is done.
        //   - DELETE TOP (@batchSize) FROM dbo.OldEvents WHERE At < @cutoff; in a loop. Each
        //     statement on its own commits by itself. ExecuteAsync returns the rows deleted.
        //   - Call onBatch(n) after every batch that deleted rows. Stop when a batch deleted fewer
        //     than batchSize rows: there are no more.
        public static async Task<int> PurgeAsync(string connectionString, DateTime cutoff, int batchSize, Action<int> onBatch)
        {
            if (batchSize < 1 || batchSize > 4000)
            {
                throw new ArgumentOutOfRangeException(nameof(batchSize), batchSize, "Use 1 to 4,000 rows per batch.");
            }

            const string sql = "DELETE TOP (@batchSize) FROM dbo.OldEvents WHERE At < @cutoff;";
            var total = 0;
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync().ConfigureAwait(false);
                while (true)
                {
                    var deleted = await connection.ExecuteAsync(sql, new { batchSize, cutoff }).ConfigureAwait(false);
                    if (deleted > 0)
                    {
                        total += deleted;
                        if (onBatch != null) onBatch(deleted);
                    }

                    if (deleted < batchSize) break;
                }
            }

            return total;
        }
    }
}
