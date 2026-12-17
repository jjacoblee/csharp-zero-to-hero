using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using M38.AcrossDatabases.Support;
using Microsoft.Data.SqlClient;

namespace M38.AcrossDatabases.Solutions
{
    /// <summary>
    /// The ERP keeps a copy of the MES orders (dbo.OrderCopy). Copying the whole table every
    /// minute does not scale, and "changed since the last time" by a LastModified column misses
    /// deletes and rows written in the same second. SQL Server's change tracking answers exactly
    /// "which rows changed since version N", including deletes.
    /// </summary>
    public static class ChangeSync
    {
        public const string SyncName = "Orders";

        // EXERCISE 3: Bring dbo.OrderCopy (ERP) up to date with dbo.Orders (MES). Return the
        //   number of changes applied (0 when nothing changed).
        //   1. In the ERP, read how far the copy got: dbo.SyncState.LastVersion for Name 'Orders'
        //      (no row: never synced).
        //   2. In the MES, in ONE snapshot transaction (BeginTransaction(IsolationLevel.Snapshot))
        //      so that everything read belongs to the same moment:
        //      - current = CHANGE_TRACKING_CURRENT_VERSION()
        //      - min = CHANGE_TRACKING_MIN_VALID_VERSION(OBJECT_ID(N'dbo.Orders')): older history
        //        has been cleaned up.
        //      - Never synced, or LastVersion < min: a FULL copy. Every order, as operation 'I'.
        //      - Else only the changes:
        //          SELECT ct.SYS_CHANGE_OPERATION AS Operation, ct.Id, o.Product, o.Qty, o.Status
        //          FROM CHANGETABLE(CHANGES dbo.Orders, @last) AS ct
        //          LEFT JOIN dbo.Orders AS o ON o.Id = ct.Id;
        //        (LEFT JOIN: a deleted order has no row any more.)
        //   3. In the ERP, in ONE transaction: on a full copy first delete every row of OrderCopy;
        //      delete the 'D' rows; upsert the others (UPDATE, and INSERT when it updated nothing);
        //      and store 'current' in SyncState (update or insert). The copy and the version it
        //      has reached are committed together, or neither is.
        public static async Task<int> SyncAsync(string mesConnectionString, string erpConnectionString)
        {
            long? last;
            using (var erp = new SqlConnection(erpConnectionString))
            {
                last = await erp.QuerySingleOrDefaultAsync<long?>(
                    "SELECT LastVersion FROM dbo.SyncState WHERE Name = @SyncName;", new { SyncName }).ConfigureAwait(false);
            }

            long current;
            bool full;
            List<OrderChange> changes;
            using (var mes = new SqlConnection(mesConnectionString))
            {
                await mes.OpenAsync().ConfigureAwait(false);
                using (var transaction = mes.BeginTransaction(IsolationLevel.Snapshot))
                {
                    current = await mes.QuerySingleAsync<long>(
                        "SELECT CHANGE_TRACKING_CURRENT_VERSION();", transaction: transaction).ConfigureAwait(false);
                    var min = await mes.QuerySingleAsync<long>(
                        "SELECT CHANGE_TRACKING_MIN_VALID_VERSION(OBJECT_ID(N'dbo.Orders'));", transaction: transaction).ConfigureAwait(false);

                    full = last == null || last.Value < min;
                    var rows = full
                        ? await mes.QueryAsync<OrderChange>(
                            "SELECT 'I' AS Operation, Id, Product, Qty, Status FROM dbo.Orders;",
                            transaction: transaction).ConfigureAwait(false)
                        : await mes.QueryAsync<OrderChange>(@"
SELECT ct.SYS_CHANGE_OPERATION AS Operation, ct.Id, o.Product, o.Qty, o.Status
FROM CHANGETABLE(CHANGES dbo.Orders, @last) AS ct
LEFT JOIN dbo.Orders AS o ON o.Id = ct.Id;", new { last }, transaction).ConfigureAwait(false);
                    changes = rows.ToList();
                    transaction.Commit();
                }
            }

            using (var erp = new SqlConnection(erpConnectionString))
            {
                await erp.OpenAsync().ConfigureAwait(false);
                using (var transaction = erp.BeginTransaction())
                {
                    if (full)
                    {
                        await erp.ExecuteAsync("DELETE dbo.OrderCopy;", transaction: transaction).ConfigureAwait(false);
                    }

                    await erp.ExecuteAsync("DELETE dbo.OrderCopy WHERE Id = @Id;",
                        changes.Where(c => c.Operation == "D"), transaction).ConfigureAwait(false);

                    await erp.ExecuteAsync(@"
UPDATE dbo.OrderCopy SET Product = @Product, Qty = @Qty, Status = @Status WHERE Id = @Id;
IF @@ROWCOUNT = 0
    INSERT dbo.OrderCopy (Id, Product, Qty, Status) VALUES (@Id, @Product, @Qty, @Status);",
                        changes.Where(c => c.Operation != "D"), transaction).ConfigureAwait(false);

                    await erp.ExecuteAsync(@"
UPDATE dbo.SyncState SET LastVersion = @current WHERE Name = @SyncName;
IF @@ROWCOUNT = 0
    INSERT dbo.SyncState (Name, LastVersion) VALUES (@SyncName, @current);",
                        new { current, SyncName }, transaction).ConfigureAwait(false);

                    transaction.Commit();
                }
            }

            return changes.Count;
        }
    }
}
