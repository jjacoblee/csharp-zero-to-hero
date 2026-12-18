using System.Data;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;

namespace M37.SqlPerformance.Solutions
{
    /// <summary>The line display reads the good-parts total every second, while controllers write it.</summary>
    public static class TotalsReader
    {
        // EXERCISE 5: Read LineTotals.Good for one line, WITHOUT waiting for a writer that holds a
        //   lock on that row, and WITHOUT seeing a value that the writer has not committed.
        //   - Under the default isolation level (READ COMMITTED) a reader waits for the writer.
        //   - WITH (NOLOCK) does not wait, and reads the uncommitted value, which may be rolled back.
        //   - SNAPSHOT isolation reads the last COMMITTED version of the row, from tempdb, without
        //     waiting. It is switched on for this database (ALLOW_SNAPSHOT_ISOLATION ON).
        //   Open the connection, BeginTransaction(IsolationLevel.Snapshot), read inside it (pass the
        //   transaction to Dapper), commit.
        public static async Task<int> ReadGoodAsync(string connectionString, int lineId)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync().ConfigureAwait(false);
                using (var transaction = connection.BeginTransaction(IsolationLevel.Snapshot))
                {
                    var good = await connection.QuerySingleAsync<int>(
                        "SELECT Good FROM dbo.LineTotals WHERE LineId = @lineId;", new { lineId }, transaction).ConfigureAwait(false);
                    transaction.Commit();
                    return good;
                }
            }
        }
    }
}
