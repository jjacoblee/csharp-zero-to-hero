using System;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;

namespace M37.SqlPerformance.Exercises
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
            throw new NotImplementedException("TODO");
        }
    }
}
