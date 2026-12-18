using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Xunit;

namespace M38.AcrossDatabases.Support
{
    /// <summary>
    /// Finds a SQL Server for this module and prepares TWO course databases on it: one plays the
    /// MES (production, orders, shipments) and one the ERP (stock, postings, customer orders).
    /// In a plant they are often on different servers; here they share one, which is enough to
    /// show every problem and every pattern of this module.
    ///
    /// Where is the server? In this order:
    ///   1. the environment variable COURSE_SQLSERVER, a connection string WITHOUT a database, e.g.
    ///        Server=localhost,1433;User Id=sa;Password=...;TrustServerCertificate=true
    ///   2. on Windows: SQL Server LocalDB, the small developer edition that needs no setup
    ///        Server=(localdb)\MSSQLLocalDB;Integrated Security=true
    ///
    /// No server found? The tests are SKIPPED with a message that says what to do. They never touch
    /// any database other than the two named below, which they create themselves. Same rules as
    /// module 21.
    /// </summary>
    public sealed class SqlServerDb : IAsyncLifetime
    {
        public const string MesDatabase = "CSharpCourse_M38_Mes";
        public const string ErpDatabase = "CSharpCourse_M38_Erp";
        public const string EnvironmentVariable = "COURSE_SQLSERVER";

        /// <summary>Connection string for the MES database. Only valid when <see cref="Available"/>.</summary>
        public string Mes { get; private set; } = "";

        /// <summary>Connection string for the ERP database. Only valid when <see cref="Available"/>.</summary>
        public string Erp { get; private set; } = "";

        public bool Available { get; private set; }

        /// <summary>Why the server could not be used (shown when tests are skipped).</summary>
        public string Problem { get; private set; } = "";

        public static string ServerConnectionString()
        {
            var fromEnvironment = Environment.GetEnvironmentVariable(EnvironmentVariable);
            if (!string.IsNullOrWhiteSpace(fromEnvironment)) return fromEnvironment;
            return RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true"
                : null;
        }

        public async ValueTask InitializeAsync()
        {
            var server = ServerConnectionString();
            if (server == null)
            {
                Problem = "No SQL Server configured. Set the environment variable " + EnvironmentVariable +
                          " to a connection string. See module 21, 'Get a SQL Server'.";
                return;
            }

            try
            {
                var master = new SqlConnectionStringBuilder(server) { InitialCatalog = "master", ConnectTimeout = 15 };
                using (var connection = new SqlConnection(master.ConnectionString))
                {
                    await connection.OpenAsync();
                    // The MES database has change tracking switched on (exercise 3) and allows
                    // snapshot isolation, which change tracking readers should use.
                    using (var create = new SqlCommand(@"
IF DB_ID('" + MesDatabase + @"') IS NULL CREATE DATABASE [" + MesDatabase + @"];
IF DB_ID('" + ErpDatabase + @"') IS NULL CREATE DATABASE [" + ErpDatabase + @"];
ALTER DATABASE [" + MesDatabase + @"] SET ALLOW_SNAPSHOT_ISOLATION ON;
IF NOT EXISTS (SELECT 1 FROM sys.change_tracking_databases WHERE database_id = DB_ID('" + MesDatabase + @"'))
    ALTER DATABASE [" + MesDatabase + @"] SET CHANGE_TRACKING = ON (CHANGE_RETENTION = 2 DAYS, AUTO_CLEANUP = ON);", connection))
                    {
                        await create.ExecuteNonQueryAsync();
                    }
                }

                Mes = new SqlConnectionStringBuilder(server) { InitialCatalog = MesDatabase }.ConnectionString;
                Erp = new SqlConnectionStringBuilder(server) { InitialCatalog = ErpDatabase }.ConnectionString;
                Available = true;
                await ResetAsync();
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException || ex is PlatformNotSupportedException)
            {
                Available = false;
                Problem = "Could not reach SQL Server (" + ex.Message.Split('\n')[0].Trim() + "). See module 21, 'Get a SQL Server'.";
            }
        }

        public ValueTask DisposeAsync()
        {
            return default(ValueTask);
        }

        /// <summary>Call first in every test: skips the test when there is no server to talk to.</summary>
        public void RequireServer()
        {
            if (Available) return;
            // COURSE_SQLSERVER_REQUIRED=1 makes a missing server a failure instead of a quiet skip.
            if (Environment.GetEnvironmentVariable("COURSE_SQLSERVER_REQUIRED") == "1") Assert.Fail(Problem);
            Assert.Skip(Problem);
        }

        /// <summary>Skips the test when there is no server, else puts both databases back to the
        /// seeded state. Call it first in every server test, then use <see cref="Mes"/> and <see cref="Erp"/>.</summary>
        public async Task FreshAsync()
        {
            RequireServer();
            await ResetAsync();
        }

        public async Task ResetAsync()
        {
            // The ERP first: the MES synonyms point at its tables.
            await ExecuteAsync(Erp, Schema.ResetErp);
            await ExecuteAsync(Mes, Schema.ResetMes);
        }

        /// <summary>Runs one batch of T-SQL on one of the databases. For setting up a situation in a test.</summary>
        public async Task ExecuteAsync(string connectionString, string sql)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();
                using (var command = new SqlCommand(sql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                }
            }
        }

        /// <summary>Runs a query that returns one value. For checking results in tests.</summary>
        public async Task<T> ScalarAsync<T>(string connectionString, string sql)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();
                using (var command = new SqlCommand(sql, connection))
                {
                    var value = await command.ExecuteScalarAsync();
                    return value == null || value is DBNull ? default(T) : (T)value;
                }
            }
        }
    }

    /// <summary>One pair of databases for all test classes of this module, used by one test at a time.</summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class SqlServerCollection : ICollectionFixture<SqlServerDb>
    {
        public const string Name = "SQL Server M38";
    }
}
