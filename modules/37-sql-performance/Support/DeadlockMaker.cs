using System;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace M37.SqlPerformance.Support
{
    /// <summary>
    /// Makes a REAL deadlock on dbo.Bins, on purpose, and returns the error the victim got.
    /// Two transactions each lock one bin, then each asks for the other's bin. SQL Server notices
    /// within about five seconds, rolls one back, and raises error 1205 in it. DEADLOCK_PRIORITY
    /// decides which one: here always the first, so the error can be handed to the caller.
    /// </summary>
    public static class DeadlockMaker
    {
        public static async Task<SqlException> MakeAsync(string connectionString)
        {
            using (var victim = new SqlConnection(connectionString))
            using (var survivor = new SqlConnection(connectionString))
            {
                await victim.OpenAsync();
                await survivor.OpenAsync();
                await RunAsync(victim, null, "SET DEADLOCK_PRIORITY LOW;");
                await RunAsync(survivor, null, "SET DEADLOCK_PRIORITY HIGH;");

                using (var victimTx = victim.BeginTransaction())
                using (var survivorTx = survivor.BeginTransaction())
                {
                    await RunAsync(victim, victimTx, "UPDATE dbo.Bins SET Qty = Qty + 1 WHERE Id = 1;");
                    await RunAsync(survivor, survivorTx, "UPDATE dbo.Bins SET Qty = Qty + 1 WHERE Id = 2;");

                    var victimWaits = RunAsync(victim, victimTx, "UPDATE dbo.Bins SET Qty = Qty + 1 WHERE Id = 2;");
                    await Task.Delay(200);
                    var survivorWaits = RunAsync(survivor, survivorTx, "UPDATE dbo.Bins SET Qty = Qty + 1 WHERE Id = 1;");

                    SqlException error = null;
                    try
                    {
                        await victimWaits;
                    }
                    catch (SqlException ex)
                    {
                        error = ex;
                    }

                    await survivorWaits;
                    survivorTx.Rollback();   // leave the bins as they were
                    if (error == null) throw new InvalidOperationException("Expected a deadlock, and none happened.");
                    return error;
                }
            }
        }

        private static async Task RunAsync(SqlConnection connection, SqlTransaction transaction, string sql)
        {
            using (var command = new SqlCommand(sql, connection, transaction) { CommandTimeout = 30 })
            {
                await command.ExecuteNonQueryAsync();
            }
        }
    }
}
