using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using M38.AcrossDatabases.Support;
using Microsoft.Data.SqlClient;
using Xunit;
#if USE_SOLUTIONS
using M38.AcrossDatabases.Solutions;
#else
using M38.AcrossDatabases.Exercises;
#endif

namespace M38.AcrossDatabases.Tests
{
    // Most tests need a SQL Server and are skipped without one (module 21, "Get a SQL Server").
    // Exercise 5, the input checks of exercise 1 and the C# join of exercise 6 run anywhere.
    [Collection(SqlServerCollection.Name)]
    public class AcrossDatabasesTests
    {
        private readonly SqlServerDb _db;

        public AcrossDatabasesTests(SqlServerDb db)
        {
            _db = db;
        }

        private static async Task<List<T>> QueryAsync<T>(string connectionString, string sql)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                return (await connection.QueryAsync<T>(sql)).ToList();
            }
        }

        private Task<int> StockAsync(string product)
        {
            return _db.ScalarAsync<int>(_db.Erp, "SELECT Qty FROM dbo.Stock WHERE Product = N'" + product + "';");
        }

        // ---------------------------------------------------------------- Exercise 1: synonyms

        [Fact]
        public async Task Ex1_Synonyms_point_at_the_erp_tables()
        {
            await _db.FreshAsync();
            await _db.ExecuteAsync(_db.Mes, "DROP SYNONYM IF EXISTS dbo.ErpStock; DROP SYNONYM IF EXISTS dbo.ErpPostings;");

            await Synonyms.PointAtAsync(_db.Mes, SqlServerDb.ErpDatabase);

            Assert.Equal(3, await _db.ScalarAsync<int>(_db.Mes, "SELECT COUNT(*) FROM dbo.ErpStock;"));
            Assert.Equal(30, await _db.ScalarAsync<int>(_db.Mes, "SELECT COUNT(*) FROM dbo.ErpPostings;"));
        }

        [Fact]
        public async Task Ex1_Running_it_again_moves_the_synonyms()
        {
            await _db.FreshAsync();

            // A synonym is only checked when it is used: it may point at a database that does not exist.
            await Synonyms.PointAtAsync(_db.Mes, "CSharpCourse_M38_Nowhere");
            var error = await Assert.ThrowsAsync<SqlException>(() => _db.ScalarAsync<int>(_db.Mes, "SELECT COUNT(*) FROM dbo.ErpStock;"));
            Assert.Contains("CSharpCourse_M38_Nowhere", error.Message);

            await Synonyms.PointAtAsync(_db.Mes, SqlServerDb.ErpDatabase);
            Assert.Equal(3, await _db.ScalarAsync<int>(_db.Mes, "SELECT COUNT(*) FROM dbo.ErpStock;"));
        }

        [Theory]
        [InlineData("Erp]; DROP TABLE dbo.Orders; --")]
        [InlineData("ERP PROD")]
        [InlineData("1Erp")]
        [InlineData("")]
        [InlineData(null)]
        public async Task Ex1_Only_plain_database_names_are_accepted(string name)
        {
            // Checked before any connection is opened: this connection string leads nowhere.
            await Assert.ThrowsAsync<ArgumentException>(() => Synonyms.PointAtAsync("Server=nowhere.invalid;Connect Timeout=1", name));
        }

        [Fact]
        public async Task Ex1_TargetOf_tells_where_a_synonym_points()
        {
            await _db.FreshAsync();

            Assert.Equal("[" + SqlServerDb.ErpDatabase + "].[dbo].[Stock]", await Synonyms.TargetOfAsync(_db.Mes, "ErpStock"));
            Assert.Null(await Synonyms.TargetOfAsync(_db.Mes, "NoSuchSynonym"));
        }

        // ---------------------------------------------------------------- Exercise 2: one transaction, two databases

        [Fact]
        public async Task Ex2_A_shipment_changes_both_databases()
        {
            await _db.FreshAsync();

            Assert.True(await ShipmentPoster.PostAsync(_db.Mes, 1, "Bolt M8", 10));

            Assert.Equal(1, await _db.ScalarAsync<int>(_db.Mes, "SELECT COUNT(*) FROM dbo.Shipments WHERE OrderId = 1 AND Qty = 10;"));
            Assert.Equal(90, await StockAsync("Bolt M8"));
        }

        [Fact]
        public async Task Ex2_Not_enough_stock_changes_neither()
        {
            await _db.FreshAsync();

            Assert.False(await ShipmentPoster.PostAsync(_db.Mes, 2, "Nut M8", 41));

            Assert.Equal(0, await _db.ScalarAsync<int>(_db.Mes, "SELECT COUNT(*) FROM dbo.Shipments;"));
            Assert.Equal(40, await StockAsync("Nut M8"));
        }

        [Fact]
        public async Task Ex2_An_unknown_product_changes_neither()
        {
            await _db.FreshAsync();

            Assert.False(await ShipmentPoster.PostAsync(_db.Mes, 4, "Bracket", 5));

            Assert.Equal(0, await _db.ScalarAsync<int>(_db.Mes, "SELECT COUNT(*) FROM dbo.Shipments;"));
        }

        [Fact]
        public async Task Ex2_Several_shipments_add_up()
        {
            await _db.FreshAsync();

            Assert.True(await ShipmentPoster.PostAsync(_db.Mes, 1, "Bolt M8", 60));
            Assert.True(await ShipmentPoster.PostAsync(_db.Mes, 1, "Bolt M8", 40));
            Assert.False(await ShipmentPoster.PostAsync(_db.Mes, 1, "Bolt M8", 1));

            Assert.Equal(0, await StockAsync("Bolt M8"));
            Assert.Equal(100, await _db.ScalarAsync<int>(_db.Mes, "SELECT SUM(Qty) FROM dbo.Shipments;"));
        }

        // ---------------------------------------------------------------- Exercise 3: change tracking

        private async Task AssertCopyMatchesAsync()
        {
            var source = await QueryAsync<OrderRow>(_db.Mes, "SELECT Id, Product, Qty, Status FROM dbo.Orders ORDER BY Id;");
            var copy = await QueryAsync<OrderRow>(_db.Erp, "SELECT Id, Product, Qty, Status FROM dbo.OrderCopy ORDER BY Id;");
            Assert.Equal(source.Select(o => o.ToString()), copy.Select(o => o.ToString()));
        }

        [Fact]
        public async Task Ex3_The_first_sync_copies_everything()
        {
            await _db.FreshAsync();

            Assert.Equal(4, await ChangeSync.SyncAsync(_db.Mes, _db.Erp));

            await AssertCopyMatchesAsync();
            Assert.Equal(1, await _db.ScalarAsync<int>(_db.Erp, "SELECT COUNT(*) FROM dbo.SyncState WHERE Name = 'Orders';"));
        }

        [Fact]
        public async Task Ex3_Nothing_changed_nothing_applied()
        {
            await _db.FreshAsync();
            await ChangeSync.SyncAsync(_db.Mes, _db.Erp);

            Assert.Equal(0, await ChangeSync.SyncAsync(_db.Mes, _db.Erp));
            await AssertCopyMatchesAsync();
        }

        [Fact]
        public async Task Ex3_Inserts_updates_and_deletes_arrive()
        {
            await _db.FreshAsync();
            await ChangeSync.SyncAsync(_db.Mes, _db.Erp);

            await _db.ExecuteAsync(_db.Mes, @"
UPDATE dbo.Orders SET Qty = 550, Status = 'Running' WHERE Id = 1;
INSERT dbo.Orders (Id, Product, Qty, Status) VALUES (5, N'Hinge', 80, 'Planned');
DELETE dbo.Orders WHERE Id = 4;");

            Assert.Equal(3, await ChangeSync.SyncAsync(_db.Mes, _db.Erp));
            await AssertCopyMatchesAsync();
        }

        [Fact]
        public async Task Ex3_Several_changes_to_one_row_arrive_as_one()
        {
            await _db.FreshAsync();
            await ChangeSync.SyncAsync(_db.Mes, _db.Erp);

            await _db.ExecuteAsync(_db.Mes, @"
UPDATE dbo.Orders SET Qty = 510 WHERE Id = 1;
UPDATE dbo.Orders SET Qty = 520 WHERE Id = 1;
UPDATE dbo.Orders SET Status = 'Running' WHERE Id = 1;");

            Assert.Equal(1, await ChangeSync.SyncAsync(_db.Mes, _db.Erp));
            await AssertCopyMatchesAsync();
        }

        [Fact]
        public async Task Ex3_A_failed_sync_changes_nothing_and_the_next_one_catches_up()
        {
            await _db.FreshAsync();
            await ChangeSync.SyncAsync(_db.Mes, _db.Erp);
            var version = await _db.ScalarAsync<long>(_db.Erp, "SELECT LastVersion FROM dbo.SyncState;");

            // The ERP refuses an order of 0 parts (CHECK Qty > 0). The update of order 1 that
            // arrives in the same sync must not be applied on its own.
            await _db.ExecuteAsync(_db.Mes, @"
UPDATE dbo.Orders SET Qty = 600 WHERE Id = 1;
INSERT dbo.Orders (Id, Product, Qty, Status) VALUES (6, N'Spring', 0, 'Planned');");

            await Assert.ThrowsAsync<SqlException>(() => ChangeSync.SyncAsync(_db.Mes, _db.Erp));
            Assert.Equal(500, await _db.ScalarAsync<int>(_db.Erp, "SELECT Qty FROM dbo.OrderCopy WHERE Id = 1;"));
            Assert.Equal(version, await _db.ScalarAsync<long>(_db.Erp, "SELECT LastVersion FROM dbo.SyncState;"));

            await _db.ExecuteAsync(_db.Mes, "UPDATE dbo.Orders SET Qty = 25 WHERE Id = 6;");
            Assert.Equal(2, await ChangeSync.SyncAsync(_db.Mes, _db.Erp));
            await AssertCopyMatchesAsync();
        }

        [Fact]
        public async Task Ex3_When_the_history_is_gone_it_starts_again_from_a_full_copy()
        {
            await _db.FreshAsync();
            await ChangeSync.SyncAsync(_db.Mes, _db.Erp);

            // The copy drifted (someone edited it by hand), and the stored version is older than
            // anything change tracking still has.
            await _db.ExecuteAsync(_db.Erp, @"
DELETE dbo.OrderCopy WHERE Id = 2;
INSERT dbo.OrderCopy (Id, Product, Qty, Status) VALUES (99, N'Ghost', 1, 'Planned');
UPDATE dbo.SyncState SET LastVersion = -1;");

            Assert.Equal(4, await ChangeSync.SyncAsync(_db.Mes, _db.Erp));
            await AssertCopyMatchesAsync();
        }

        // ---------------------------------------------------------------- Exercise 4: reconciliation

        private static readonly DateTime March1 = new DateTime(2026, 3, 1);

        [Fact]
        public async Task Ex4_Only_the_days_that_differ_are_listed()
        {
            await _db.FreshAsync();

            var days = await Reconciler.CompareDaysAsync(_db.Mes, _db.Erp, March1, March1.AddDays(5));

            Assert.Equal(new[]
            {
                "2026-03-02  MES 10 rows / 100 parts,  ERP 9 rows / 90 parts",
                "2026-03-03  MES 10 rows / 100 parts,  ERP 10 rows / 102 parts",
                "2026-03-04  MES 0 rows / 0 parts,  ERP 1 rows / 10 parts",
            }, days.Select(d => d.ToString()));
        }

        [Fact]
        public async Task Ex4_The_range_includes_from_and_excludes_to()
        {
            await _db.FreshAsync();

            Assert.Empty(await Reconciler.CompareDaysAsync(_db.Mes, _db.Erp, March1, March1.AddDays(1)));
            var days = await Reconciler.CompareDaysAsync(_db.Mes, _db.Erp, March1.AddDays(1), March1.AddDays(2));
            Assert.Equal(new DateTime(2026, 3, 2), Assert.Single(days).Day);
        }

        [Fact]
        public async Task Ex4_Agreeing_data_has_no_differences()
        {
            await _db.FreshAsync();
            await _db.ExecuteAsync(_db.Erp, @"
INSERT dbo.Postings (ProductionId, ProducedAt, Qty) VALUES (15, '2026-03-02T10:00:00', 10);
UPDATE dbo.Postings SET Qty = 10 WHERE ProductionId = 27;
DELETE dbo.Postings WHERE ProductionId = 31;");

            Assert.Empty(await Reconciler.CompareDaysAsync(_db.Mes, _db.Erp, March1, March1.AddDays(5)));
        }

        [Fact]
        public async Task Ex4_The_differing_records_of_one_day()
        {
            await _db.FreshAsync();

            var march2 = await Reconciler.FindDifferencesAsync(_db.Mes, _db.Erp, new DateTime(2026, 3, 2));
            var march3 = await Reconciler.FindDifferencesAsync(_db.Mes, _db.Erp, new DateTime(2026, 3, 3, 14, 30, 0));
            var march4 = await Reconciler.FindDifferencesAsync(_db.Mes, _db.Erp, new DateTime(2026, 3, 4));

            Assert.Equal("15: MES 10, ERP missing", Assert.Single(march2).ToString());
            Assert.Equal("27: MES 10, ERP 12", Assert.Single(march3).ToString());
            Assert.Equal("31: MES missing, ERP 10", Assert.Single(march4).ToString());
            Assert.Empty(await Reconciler.FindDifferencesAsync(_db.Mes, _db.Erp, March1));
        }

        // ---------------------------------------------------------------- Exercise 5: consistency router (no server)

        private const string Primary = "Server=plant-sql;Database=Mes;Integrated Security=true";
        private const string Replica = "Server=plant-sql;Database=Mes;Integrated Security=true;ApplicationIntent=ReadOnly";
        private DateTime _now = new DateTime(2026, 3, 1, 6, 0, 0, DateTimeKind.Utc);

        private ConsistencyRouter Router()
        {
            return new ConsistencyRouter(Primary, Replica, TimeSpan.FromSeconds(30), () => _now);
        }

        [Fact]
        public void Ex5_The_replica_connection_string_asks_for_a_read_only_secondary()
        {
            var replica = ConsistencyRouter.ReplicaConnectionString("Server=ag-listener,1433;Database=Mes;Integrated Security=true;MultiSubnetFailover=true");

            var parsed = new SqlConnectionStringBuilder(replica);
            Assert.Equal(ApplicationIntent.ReadOnly, parsed.ApplicationIntent);
            Assert.Equal("ag-listener,1433", parsed.DataSource);
            Assert.Equal("Mes", parsed.InitialCatalog);
            Assert.True(parsed.MultiSubnetFailover);
        }

        [Fact]
        public void Ex5_Ordinary_reads_go_to_the_replica()
        {
            Assert.Equal(Replica, Router().ChooseFor("station-3", Freshness.RecentIsFine, TimeSpan.FromSeconds(1)));
        }

        [Fact]
        public void Ex5_Reads_that_must_be_current_go_to_the_primary()
        {
            Assert.Equal(Primary, Router().ChooseFor("station-3", Freshness.MustBeCurrent, TimeSpan.Zero));
        }

        [Fact]
        public void Ex5_A_replica_too_far_behind_or_of_unknown_lag_is_not_used()
        {
            var router = Router();

            Assert.Equal(Primary, router.ChooseFor("station-3", Freshness.RecentIsFine, TimeSpan.FromSeconds(31)));
            Assert.Equal(Primary, router.ChooseFor("station-3", Freshness.RecentIsFine, null));
            Assert.Equal(Replica, router.ChooseFor("station-3", Freshness.RecentIsFine, TimeSpan.FromSeconds(30)));
        }

        [Fact]
        public void Ex5_A_session_reads_its_own_writes()
        {
            var router = Router();
            router.RecordWrite("station-3");

            _now = _now.AddSeconds(2);
            Assert.Equal(Primary, router.ChooseFor("station-3", Freshness.RecentIsFine, TimeSpan.FromSeconds(5)));

            _now = _now.AddSeconds(4);   // 6 s after the write; the replica is 5 s behind: it has it
            Assert.Equal(Replica, router.ChooseFor("station-3", Freshness.RecentIsFine, TimeSpan.FromSeconds(5)));
        }

        [Fact]
        public void Ex5_Another_sessions_write_does_not_matter()
        {
            var router = Router();
            router.RecordWrite("station-3");

            Assert.Equal(Replica, router.ChooseFor("station-4", Freshness.RecentIsFine, TimeSpan.FromSeconds(5)));
            Assert.Equal(Replica, router.ChooseFor(null, Freshness.RecentIsFine, TimeSpan.FromSeconds(5)));
        }

        [Fact]
        public void Ex5_Empty_sessions_are_ignored_and_many_threads_are_fine()
        {
            var router = Router();
            router.RecordWrite(null);
            router.RecordWrite("");

            Parallel.For(0, 1000, i => router.RecordWrite("station-" + (i % 10)));

            Assert.Equal(Primary, router.ChooseFor("station-7", Freshness.RecentIsFine, TimeSpan.FromSeconds(1)));
            Assert.Equal(Replica, router.ChooseFor("", Freshness.RecentIsFine, TimeSpan.FromSeconds(1)));
        }

        // ---------------------------------------------------------------- Exercise 6: join in code

        [Fact]
        public async Task Ex6_Thousands_of_ids_are_fetched_in_chunks()
        {
            await _db.FreshAsync();

            var orders = await RemoteLookup.GetOrdersAsync(_db.Erp, Enumerable.Range(1, 5000));

            Assert.Equal(5000, orders.Count);
            Assert.Equal("Customer 1", orders[4001].Customer);
            Assert.Equal(100 + 4001 % 7, orders[4001].Qty);
        }

        [Fact]
        public async Task Ex6_All_at_once_is_refused_by_SQL_Server()
        {
            await _db.FreshAsync();

            using (var connection = new SqlConnection(_db.Erp))
            {
                var error = await Assert.ThrowsAsync<SqlException>(() =>
                    connection.QueryAsync<ErpOrder>(KnownQueries.LookupAllAtOnce, new { ids = Enumerable.Range(1, 3000).ToList() }));
                Assert.Equal(8003, error.Number);   // "The incoming request has too many parameters"
            }
        }

        [Fact]
        public async Task Ex6_Repeated_and_unknown_ids()
        {
            await _db.FreshAsync();

            var orders = await RemoteLookup.GetOrdersAsync(_db.Erp, new[] { 7, 7, 8, 9999, 8 });

            Assert.Equal(new[] { 7, 8 }, orders.Keys.OrderBy(k => k));
        }

        [Fact]
        public async Task Ex6_No_ids_no_query()
        {
            // This connection string leads nowhere: opening it would fail.
            var orders = await RemoteLookup.GetOrdersAsync("Server=nowhere.invalid;Connect Timeout=1", new int[0]);

            Assert.Empty(orders);
        }

        [Fact]
        public void Ex6_The_report_joins_both_sides()
        {
            var produced = new[]
            {
                new ProducedTotal { OrderId = 12, Produced = 40 },
                new ProducedTotal { OrderId = 10, Produced = 100 },
                new ProducedTotal { OrderId = 12, Produced = 30 },
                new ProducedTotal { OrderId = 11, Produced = 120 },
                new ProducedTotal { OrderId = 77, Produced = 5 },
            };
            var orders = new Dictionary<int, ErpOrder>
            {
                { 10, new ErpOrder { Id = 10, Customer = "Acme", Qty = 250 } },
                { 11, new ErpOrder { Id = 11, Customer = "Bosch", Qty = 100 } },
                { 12, new ErpOrder { Id = 12, Customer = "Acme", Qty = 70 } },
                { 13, new ErpOrder { Id = 13, Customer = "Nobody produced this", Qty = 5 } },
            };

            var report = ProgressReport.Build(produced, orders);

            Assert.Equal(new[]
            {
                "10 Acme ordered 250, produced 100, remaining 150",
                "11 Bosch ordered 100, produced 120, remaining 0",
                "12 Acme ordered 70, produced 70, remaining 0",
                "77 (not in ERP) ordered 0, produced 5, remaining 0",
            }, report.Select(r => r.ToString()));
        }

        [Fact]
        public void Ex6_Nothing_produced_an_empty_report()
        {
            Assert.Empty(ProgressReport.Build(new ProducedTotal[0], new Dictionary<int, ErpOrder>()));
        }
    }
}
