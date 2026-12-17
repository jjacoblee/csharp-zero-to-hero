using System;
using System.Linq;
using System.Threading.Tasks;
using System.Transactions;
using Dapper;
using M38.AcrossDatabases.Support;
using Microsoft.Data.SqlClient;
using Xunit;

// Run with:  make examples M=38     (Windows: .\course examples 38)
// Every example prints what it found. Read the output next to the code.
// All but the last need a SQL Server and are skipped without one (module 21, "Get a SQL Server").

namespace M38.AcrossDatabases.Examples
{
    [Collection(SqlServerCollection.Name)]
    public class CrossServerTour
    {
        private readonly SqlServerDb _db;
        private readonly ITestOutputHelper _output;

        public CrossServerTour(SqlServerDb db, ITestOutputHelper output)
        {
            _db = db;
            _output = output;
        }

        [Fact]
        public async Task Three_part_names_reach_another_database_on_the_same_server()
        {
            await _db.FreshAsync();

            // database.schema.table: any database on the same server, in the same statement, the
            // same transaction, the same plan. This is a normal join, not a "distributed" anything.
            using (var connection = new SqlConnection(_db.Mes))
            {
                var rows = await connection.QueryAsync(@"
SELECT o.Id, o.Product, o.Qty AS Ordered, s.Qty AS InStock
FROM dbo.Orders AS o
LEFT JOIN [" + SqlServerDb.ErpDatabase + @"].dbo.Stock AS s ON s.Product = o.Product
ORDER BY o.Id;");
                foreach (var row in rows)
                {
                    _output.WriteLine(row.Id + " " + row.Product + ": ordered " + row.Ordered + ", in stock " + (row.InStock ?? "(no row)"));
                }
            }
        }

        [Fact]
        public async Task TransactionScope_with_one_connection_stays_a_local_transaction()
        {
            await _db.FreshAsync();

            // Older Framework code uses TransactionScope everywhere. With ONE connection inside it
            // (one connection string, opened once), SQL Server runs an ordinary local transaction,
            // even across two databases of the same server.
            using (var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
            using (var connection = new SqlConnection(_db.Mes))
            {
                await connection.OpenAsync();
                await connection.ExecuteAsync("INSERT dbo.Shipments (OrderId, Product, Qty) VALUES (1, N'Bolt M8', 5);");
                await connection.ExecuteAsync("UPDATE dbo.ErpStock SET Qty = Qty - 5 WHERE Product = N'Bolt M8';");

                var id = Transaction.Current.TransactionInformation.DistributedIdentifier;
                _output.WriteLine("distributed id: " + id + (id == Guid.Empty ? "  (empty: NOT distributed, no MSDTC)" : ""));
                Assert.Equal(Guid.Empty, id);
                scope.Complete();
            }
        }

        [Fact]
        public async Task TransactionScope_with_two_connection_strings_wants_MSDTC()
        {
            await _db.FreshAsync();

            // Two DIFFERENT connection strings in one scope: SQL Server cannot treat them as one
            // session, so System.Transactions "promotes" the transaction to a distributed one,
            // coordinated by MSDTC (a Windows service). On .NET Framework that works if MSDTC is
            // running and allowed through the firewall on BOTH machines; otherwise it fails at the
            // second Open. On .NET (Core) 7 and later it fails unless the program explicitly sets
            // TransactionManager.ImplicitDistributedTransactions = true (Windows only).
            try
            {
                using (var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
                {
                    using (var mes = new SqlConnection(_db.Mes))
                    {
                        await mes.OpenAsync();
                        await mes.ExecuteAsync("INSERT dbo.Shipments (OrderId, Product, Qty) VALUES (1, N'Bolt M8', 5);");
                    }

                    using (var erp = new SqlConnection(_db.Erp))
                    {
                        await erp.OpenAsync();   // <- the promotion happens here
                        await erp.ExecuteAsync("UPDATE dbo.Stock SET Qty = Qty - 5 WHERE Product = N'Bolt M8';");
                    }

                    _output.WriteLine("promoted: distributed id " + Transaction.Current.TransactionInformation.DistributedIdentifier);
                    // Not completed on purpose: this example rolls back.
                }
            }
            catch (Exception ex)
            {
                _output.WriteLine(ex.GetType().Name + ": " + ex.Message.Split('\n')[0]);
                _output.WriteLine("That is the escalation. Exercise 2 avoids it with one connection and synonyms.");
            }

            Assert.Equal(0, await _db.ScalarAsync<int>(_db.Mes, "SELECT COUNT(*) FROM dbo.Shipments;"));
        }

        [Fact]
        public async Task Change_tracking_records_which_rows_changed_and_how()
        {
            await _db.FreshAsync();

            using (var connection = new SqlConnection(_db.Mes))
            {
                var before = await connection.QuerySingleAsync<long>("SELECT CHANGE_TRACKING_CURRENT_VERSION();");
                await connection.ExecuteAsync(@"
UPDATE dbo.Orders SET Status = 'Running' WHERE Id = 1;
UPDATE dbo.Orders SET Qty = 320 WHERE Id = 2;
UPDATE dbo.Orders SET Qty = 330 WHERE Id = 2;
INSERT dbo.Orders (Id, Product, Qty, Status) VALUES (5, N'Hinge', 80, 'Planned');
DELETE dbo.Orders WHERE Id = 4;");

                // One row per changed key, the latest operation: order 2 changed twice, listed once.
                // Change tracking keeps KEYS and versions, not old values. For "what was it before",
                // use change data capture (CDC) or a temporal table (module 36).
                var changes = await connection.QueryAsync(
                    "SELECT Id, SYS_CHANGE_OPERATION AS Op, SYS_CHANGE_VERSION AS Version FROM CHANGETABLE(CHANGES dbo.Orders, @before) AS ct ORDER BY Id;",
                    new { before });
                _output.WriteLine("changes since version " + before + ":");
                foreach (var c in changes)
                {
                    _output.WriteLine("  order " + c.Id + "  " + c.Op + "  at version " + c.Version);
                }
            }
        }

        [Fact]
        public async Task A_copy_is_eventually_consistent()
        {
            await _db.FreshAsync();
            await Solutions.ChangeSync.SyncAsync(_db.Mes, _db.Erp);

            await _db.ExecuteAsync(_db.Mes, "UPDATE dbo.Orders SET Qty = 999 WHERE Id = 1;");
            var mes = await _db.ScalarAsync<int>(_db.Mes, "SELECT Qty FROM dbo.Orders WHERE Id = 1;");
            var copyBefore = await _db.ScalarAsync<int>(_db.Erp, "SELECT Qty FROM dbo.OrderCopy WHERE Id = 1;");
            _output.WriteLine("MES says " + mes + ", the ERP copy still says " + copyBefore + "  (until the next sync)");

            await Solutions.ChangeSync.SyncAsync(_db.Mes, _db.Erp);
            var copyAfter = await _db.ScalarAsync<int>(_db.Erp, "SELECT Qty FROM dbo.OrderCopy WHERE Id = 1;");
            _output.WriteLine("after the sync the copy says " + copyAfter);

            // The question for every copy: who reads it, and can they live with "a minute old"?
            // A dashboard: yes. "Can I promise this customer 999 parts?": read the source.
            Assert.Equal(999, copyAfter);
        }

        [Fact]
        public void Linked_servers_in_one_page()
        {
            // No server needed: this prints what the README explains. Linked servers are configured
            // by a DBA on the server, so the course does not create one.
            _output.WriteLine(@"
-- A linked server makes another server reachable by a four-part name:
EXEC sp_addlinkedserver @server = N'ERPSRV', @srvproduct = N'', @provider = N'MSOLEDBSQL', @datasrc = N'erp-sql01';

-- Looks like a normal join. It may copy the WHOLE remote table across the network first,
-- because the local server cannot see the remote statistics well:
SELECT o.Id, s.Qty FROM dbo.Orders AS o JOIN ERPSRV.Erp.dbo.Stock AS s ON s.Product = o.Product;

-- OPENQUERY sends the text to the remote server and brings back only its result:
SELECT * FROM OPENQUERY(ERPSRV, 'SELECT Product, Qty FROM Erp.dbo.Stock WHERE Qty < 10');

-- Writing to both servers in one transaction needs MSDTC on both (BEGIN DISTRIBUTED TRANSACTION).
");
            Assert.True(true);
        }
    }
}
