using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using M38.AcrossDatabases.Support;
using Microsoft.Data.SqlClient;

namespace M38.AcrossDatabases.Exercises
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
            throw new NotImplementedException("TODO");
        }
    }
}
