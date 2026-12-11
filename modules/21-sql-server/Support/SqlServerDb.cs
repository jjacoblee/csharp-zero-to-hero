using Microsoft.Data.SqlClient;

namespace M21.SqlServer.Support;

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
/// </summary>
public sealed class SqlServerDb : IAsyncLifetime
{
    public const string DatabaseName = "CSharpCourse_M21";
    public const string EnvironmentVariable = "COURSE_SQLSERVER";

    /// <summary>Connection string for the course database. Only valid when <see cref="Available"/>.</summary>
    public string ConnectionString { get; private set; } = "";

    public bool Available { get; private set; }

    /// <summary>Why the server could not be used (shown when tests are skipped).</summary>
    public string Problem { get; private set; } = "";

    public static string? ServerConnectionString()
    {
        var fromEnvironment = Environment.GetEnvironmentVariable(EnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(fromEnvironment)) return fromEnvironment;
        return OperatingSystem.IsWindows()
            ? @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true"
            : null;
    }

    public async ValueTask InitializeAsync()
    {
        var server = ServerConnectionString();
        if (server is null)
        {
            Problem = $"No SQL Server configured. Set the environment variable {EnvironmentVariable} to a connection string. See the module README, 'Get a SQL Server'.";
            return;
        }

        try
        {
            // "master" always exists. From there we can create our own database.
            var master = new SqlConnectionStringBuilder(server) { InitialCatalog = "master", ConnectTimeout = 15 };
            await using (var connection = new SqlConnection(master.ConnectionString))
            {
                await connection.OpenAsync();
                await using var create = new SqlCommand(
                    $"IF DB_ID('{DatabaseName}') IS NULL CREATE DATABASE [{DatabaseName}];", connection);
                await create.ExecuteNonQueryAsync();
            }

            ConnectionString = new SqlConnectionStringBuilder(server) { InitialCatalog = DatabaseName }.ConnectionString;
            Available = true;
            await ResetAsync();
        }
        catch (Exception ex) when (ex is SqlException or InvalidOperationException or PlatformNotSupportedException)
        {
            Available = false;
            Problem = $"Could not reach SQL Server ({ex.Message.Split('\n')[0].Trim()}). See the module README, 'Get a SQL Server'.";
        }
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    /// <summary>Call first in every test: skips the test when there is no server to talk to.</summary>
    public void RequireServer()
    {
        if (Available) return;
        // CI sets COURSE_SQLSERVER_REQUIRED=1 so that a missing server is a failure, not a quiet skip.
        if (Environment.GetEnvironmentVariable("COURSE_SQLSERVER_REQUIRED") == "1") Assert.Fail(Problem);
        Assert.Skip(Problem);
    }

    /// <summary>Drops and recreates the tables and puts the same starting rows back, so every test
    /// begins from an identical database, with the same ids.</summary>
    public async Task ResetAsync()
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        foreach (var batch in new[] { Schema.DropTables, Schema.CreateTables, Schema.CreateProcedure, Schema.Seed })
        {
            await using var command = new SqlCommand(batch, connection);
            await command.ExecuteNonQueryAsync();
        }
    }

    /// <summary>Runs a query that returns one value. For checking results in tests.</summary>
    public async Task<T> ScalarAsync<T>(string sql)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync())!;
    }
}

/// <summary>One database for all test classes of this module, used by one test at a time.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerDb>
{
    public const string Name = "SQL Server";
}

/// <summary>
/// The course database, written in T-SQL (SQL Server's dialect of SQL). Read it: these are the
/// tables every exercise works with.
/// </summary>
public static class Schema
{
    public const string DropTables = """
        DROP TABLE IF EXISTS dbo.OrderLines;
        DROP TABLE IF EXISTS dbo.Orders;
        DROP TABLE IF EXISTS dbo.Products;
        DROP TABLE IF EXISTS dbo.Customers;
        """;

    public const string CreateTables = """
        CREATE TABLE dbo.Customers
        (
            Id    int IDENTITY(1,1) PRIMARY KEY,       -- IDENTITY: the server hands out 1, 2, 3, ...
            Name  nvarchar(100) NOT NULL,              -- nvarchar: Unicode text
            Email nvarchar(200) NOT NULL UNIQUE
        );

        CREATE TABLE dbo.Products
        (
            Id             int IDENTITY(1,1) PRIMARY KEY,
            Name           nvarchar(100) NOT NULL,
            Category       nvarchar(50)  NOT NULL,
            Price          decimal(18,2) NOT NULL,     -- exact money: 18 digits, 2 after the point
            Stock          int           NOT NULL CONSTRAINT CK_Products_Stock CHECK (Stock >= 0),
            DiscontinuedAt datetime2(0)  NULL          -- NULL means: still on sale
        );

        CREATE TABLE dbo.Orders
        (
            Id         int IDENTITY(1,1) PRIMARY KEY,
            CustomerId int NOT NULL REFERENCES dbo.Customers (Id),   -- foreign key
            PlacedAt   datetime2(0) NOT NULL
        );

        CREATE TABLE dbo.OrderLines
        (
            Id        int IDENTITY(1,1) PRIMARY KEY,
            OrderId   int NOT NULL REFERENCES dbo.Orders (Id),
            ProductId int NOT NULL REFERENCES dbo.Products (Id),
            Quantity  int NOT NULL,
            UnitPrice decimal(18,2) NOT NULL
        );
        """;

    // A stored procedure: a named piece of T-SQL that lives in the database (exercise 5).
    public const string CreateProcedure = """
        CREATE OR ALTER PROCEDURE dbo.RestockProduct
            @ProductId int,
            @Quantity  int,
            @NewStock  int OUTPUT
        AS
        BEGIN
            SET NOCOUNT ON;

            UPDATE dbo.Products
            SET Stock = Stock + @Quantity,
                @NewStock = Stock + @Quantity
            WHERE Id = @ProductId;

            RETURN @@ROWCOUNT;   -- 1 when the product exists, 0 when it does not
        END
        """;

    public const string Seed = """
        INSERT INTO dbo.Customers (Name, Email) VALUES
            (N'Ada',   N'ada@example.com'),      -- Id 1
            (N'Grace', N'grace@example.com'),    -- Id 2, has no orders
            (N'Linus', N'linus@example.com');    -- Id 3

        INSERT INTO dbo.Products (Name, Category, Price, Stock, DiscontinuedAt) VALUES
            (N'Keyboard',   N'Hardware', 100.00,   10, NULL),           -- Id 1
            (N'Mouse',      N'Hardware',  25.50,   50, NULL),           -- Id 2
            (N'Monitor',    N'Hardware', 329.99,    3, NULL),           -- Id 3
            (N'Ebook',      N'Books',     15.00, 1000, NULL),           -- Id 4
            (N'Old Manual', N'Books',      5.00,    0, '2025-06-01');   -- Id 5, discontinued

        INSERT INTO dbo.Orders (CustomerId, PlacedAt) VALUES
            (1, '2026-01-10'),   -- Id 1: Ada
            (1, '2026-02-01'),   -- Id 2: Ada
            (3, '2026-02-03');   -- Id 3: Linus

        INSERT INTO dbo.OrderLines (OrderId, ProductId, Quantity, UnitPrice) VALUES
            (1, 1, 1, 100.00),   -- Ada: 1 keyboard
            (1, 2, 2,  25.50),   -- Ada: 2 mice
            (2, 4, 1,  15.00),   -- Ada: 1 ebook        -> Ada: 2 orders, 166.00
            (3, 3, 1, 329.99);   -- Linus: 1 monitor    -> Linus: 1 order, 329.99
        """;
}
