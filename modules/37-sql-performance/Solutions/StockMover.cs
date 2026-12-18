using System;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;

namespace M37.SqlPerformance.Solutions
{
    /// <summary>Move stock between two bins. Many moves run at the same time, in both directions.</summary>
    public static class StockMover
    {
        // EXERCISE 6a: Move 'qty' from bin 'fromBin' to bin 'toBin' in one transaction. Return
        //   true, or false (and change nothing) when 'fromBin' does not have enough: the CHECK
        //   constraint on Qty raises error 547.
        //   - Update the two rows in a FIXED order, lowest Id first, whichever is the source.
        //     Two moves in opposite directions then ask for the locks in the same order, and one
        //     simply waits for the other. In opposite orders, each holds what the other needs: a
        //     deadlock.
        //   - SET XACT_ABORT ON so that the failed check rolls everything back.
        public static async Task<bool> MoveAsync(string connectionString, int fromBin, int toBin, int qty)
        {
            const string sql = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
UPDATE dbo.Bins SET Qty = Qty + CASE WHEN Id = @fromBin THEN -@qty ELSE @qty END WHERE Id = @first;
UPDATE dbo.Bins SET Qty = Qty + CASE WHEN Id = @fromBin THEN -@qty ELSE @qty END WHERE Id = @second;
COMMIT TRANSACTION;";

            var first = Math.Min(fromBin, toBin);
            var second = Math.Max(fromBin, toBin);
            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.ExecuteAsync(sql, new { fromBin, qty, first, second }).ConfigureAwait(false);
                }

                return true;
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                return false;
            }
        }
    }

    /// <summary>Deadlocks can be made rare, not impossible. The victim must be able to try again.</summary>
    public static class DeadlockRetry
    {
        // EXERCISE 6b: Run 'work' and return the number of the attempt that succeeded (1 = first).
        //   - A SqlException with Number 1205 means "you were chosen as the deadlock victim": your
        //     transaction was rolled back, nothing of it happened, and trying again is safe.
        //     Wait a little (50 ms times the attempt number), then run 'work' again.
        //   - At most 'maxAttempts' attempts. The last failure is thrown to the caller.
        //   - Every other exception is thrown at once: retrying a bug does not fix it.
        //   'work' must be the WHOLE transaction, not one statement of it.
        public static async Task<int> RunAsync(Func<Task> work, int maxAttempts)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await work().ConfigureAwait(false);
                    return attempt;
                }
                catch (SqlException ex) when (ex.Number == 1205 && attempt < maxAttempts)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(50 * attempt)).ConfigureAwait(false);
                }
            }
        }
    }
}
