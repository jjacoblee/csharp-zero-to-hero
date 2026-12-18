using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Xunit;

namespace M36.AdvancedTsql.Support
{
    /// <summary>
    /// Finds a SQL Server for this module and prepares the course database on it.
    ///
    /// Where is the server? In this order:
    ///   1. the environment variable COURSE_SQLSERVER, a connection string WITHOUT a database, e.g.
    ///        Server=localhost,1433;User Id=sa;Password=...;TrustServerCertificate=true
    ///   2. on Windows: SQL Server LocalDB, the small developer edition that needs no setup
    ///        Server=(localdb)\MSSQLLocalDB;Integrated Security=true
    ///
    /// No server found? The tests are SKIPPED with a message that says what to do. They never touch
    /// any database other than the one named <see cref="DatabaseName"/>, which they create themselves.
    /// Same rules as module 21.
    /// </summary>
    public sealed class SqlServerDb : IAsyncLifetime
    {
        public const string DatabaseName = "CSharpCourse_M36";
        public const string EnvironmentVariable = "COURSE_SQLSERVER";

        /// <summary>Connection string for the course database. Only valid when <see cref="Available"/>.</summary>
        public string ConnectionString { get; private set; } = "";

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
                // "master" always exists. From there we can create our own database.
                var master = new SqlConnectionStringBuilder(server) { InitialCatalog = "master", ConnectTimeout = 15 };
                using (var connection = new SqlConnection(master.ConnectionString))
                {
                    await connection.OpenAsync();
                    using (var create = new SqlCommand(
                        "IF DB_ID('" + DatabaseName + "') IS NULL CREATE DATABASE [" + DatabaseName + "];", connection))
                    {
                        await create.ExecuteNonQueryAsync();
                    }
                }

                ConnectionString = new SqlConnectionStringBuilder(server) { InitialCatalog = DatabaseName }.ConnectionString;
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

        /// <summary>Skips the test when there is no server, else puts every table back to the
        /// seeded state and returns the connection string. Call it first in every server test.</summary>
        public async Task<string> FreshAsync()
        {
            RequireServer();
            await ResetAsync();
            return ConnectionString;
        }

        /// <summary>Drops and recreates the tables and puts the same starting rows back.</summary>
        public async Task ResetAsync()
        {
            foreach (var batch in Schema.All)
            {
                await ExecuteAsync(batch);
            }
        }

        /// <summary>Runs one batch of T-SQL. For setting up a situation in a test.</summary>
        public async Task ExecuteAsync(string sql)
        {
            using (var connection = new SqlConnection(ConnectionString))
            {
                await connection.OpenAsync();
                using (var command = new SqlCommand(sql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                }
            }
        }

        /// <summary>Runs a query that returns one value. For checking results in tests.</summary>
        public async Task<T> ScalarAsync<T>(string sql)
        {
            using (var connection = new SqlConnection(ConnectionString))
            {
                await connection.OpenAsync();
                using (var command = new SqlCommand(sql, connection))
                {
                    return (T)await command.ExecuteScalarAsync();
                }
            }
        }
    }

    /// <summary>One database for all test classes of this module, used by one test at a time.</summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class SqlServerCollection : ICollectionFixture<SqlServerDb>
    {
        public const string Name = "SQL Server M36";
    }
}
