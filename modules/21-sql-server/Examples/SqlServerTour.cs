using System.Data;
using Dapper;
using M21.SqlServer.Support;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace M21.SqlServer.Examples;

// A guided tour: the same small jobs done three ways. Run it with
//   make examples M=21        (Windows: .\course examples 21)
// and read the output next to this file. Like the tests, the tour is skipped without a server,
// except the first class, which only looks at the SQL that EF Core WOULD send.

/// <summary>No server needed: ToQueryString() shows the T-SQL that EF Core generates.</summary>
public sealed class WhatEfCoreSends(ITestOutputHelper output)
{
    // The connection string is never opened here, so any server name will do.
    private static ShopContext Context() => ShopContext.Create("Server=nowhere;Database=Shop;TrustServerCertificate=true");

    [Fact]
    public void LINQ_becomes_TSQL_with_parameters()
    {
        using var db = Context();
        var category = "Hardware";

        var sql = db.Products
            .Where(p => p.Category == category && p.Price < 100)
            .OrderBy(p => p.Name)
            .ToQueryString();

        output.WriteLine(sql);
        Assert.Contains("@", sql);                    // the variable became a parameter, not text
        Assert.Contains("[p].[Category] = @", sql);   // SQL Server puts names in [brackets]
    }

    [Fact]
    public void Skip_and_Take_become_OFFSET_and_FETCH()
    {
        using var db = Context();

        var sql = db.Products.OrderBy(p => p.Name).Skip(20).Take(10).ToQueryString();

        output.WriteLine(sql);
        Assert.Contains("OFFSET", sql);
        Assert.Contains("FETCH NEXT", sql);
    }

    [Fact]
    public void FromSql_is_wrapped_so_LINQ_can_continue_the_query()
    {
        using var db = Context();
        var pattern = "%o%";

        var sql = db.Products
            .FromSql($"SELECT * FROM dbo.Products WHERE Name LIKE {pattern}")
            .Where(p => p.Stock > 0)
            .ToQueryString();

        output.WriteLine(sql);
        Assert.Contains("LIKE @p", sql);       // a parameter stands where {pattern} was
        Assert.Contains("[Stock] > 0", sql);   // your SQL became a sub-query, the Where was added around it
    }
}

[Collection(SqlServerCollection.Name)]
public sealed class SqlServerTour(SqlServerDb db, ITestOutputHelper output)
{
    private async Task<string> FreshDatabaseAsync()
    {
        db.RequireServer();
        await db.ResetAsync();
        return db.ConnectionString;
    }

    [Fact]
    public async Task AdoNet_the_four_steps_connection_command_parameters_reader()
    {
        var cs = await FreshDatabaseAsync();

        await using var connection = new SqlConnection(cs);            // 1. connection (nothing happens yet)
        await connection.OpenAsync();                                  //    now it is taken from the pool

        await using var command = new SqlCommand(                      // 2. command: the SQL text
            "SELECT Name, Price FROM dbo.Products WHERE Stock < @limit ORDER BY Name;", connection);
        command.Parameters.Add("@limit", SqlDbType.Int).Value = 20;    // 3. parameters: the values, sent separately

        var rows = new List<(string Name, decimal Price)>();
        await using var reader = await command.ExecuteReaderAsync();   // 4. reader: one row at a time
        while (await reader.ReadAsync())
        {
            rows.Add((reader.GetString(0), reader.GetDecimal(1)));     //    columns by position, typed
        }

        foreach (var row in rows) output.WriteLine($"{row.Name} costs {row.Price}");
        Assert.Equal([("Keyboard", 100.00m), ("Monitor", 329.99m), ("Old Manual", 5.00m)], rows);
    }

    [Fact]
    public async Task The_three_Execute_methods()
    {
        var cs = await FreshDatabaseAsync();
        await using var connection = new SqlConnection(cs);
        await connection.OpenAsync();

        // ExecuteScalar: the first column of the first row. For COUNT, SUM, a new id...
        await using var count = new SqlCommand("SELECT COUNT(*) FROM dbo.Products;", connection);
        Assert.Equal(5, (int)(await count.ExecuteScalarAsync())!);

        // ExecuteNonQuery: no rows come back, only "how many rows did you change?"
        await using var update = new SqlCommand("UPDATE dbo.Products SET Stock = Stock + 1 WHERE Category = N'Hardware';", connection);
        Assert.Equal(3, await update.ExecuteNonQueryAsync());

        // ExecuteReader: rows. A reader can even hold several result sets from one round trip.
        await using var two = new SqlCommand("SELECT COUNT(*) FROM dbo.Customers; SELECT COUNT(*) FROM dbo.Orders;", connection);
        await using var reader = await two.ExecuteReaderAsync();
        await reader.ReadAsync();
        var customers = reader.GetInt32(0);
        await reader.NextResultAsync();
        await reader.ReadAsync();
        var orders = reader.GetInt32(0);
        Assert.Equal((3, 3), (customers, orders));
    }

    [Fact]
    public async Task NULL_in_the_database_is_DBNull_in_AdoNet()
    {
        var cs = await FreshDatabaseAsync();
        await using var connection = new SqlConnection(cs);
        await connection.OpenAsync();

        await using var command = new SqlCommand("SELECT DiscontinuedAt FROM dbo.Products WHERE Id = 1;", connection);
        var value = await command.ExecuteScalarAsync();

        Assert.IsType<DBNull>(value);      // not null! A special object that means "the database said NULL"
        Assert.Same(DBNull.Value, value);

        // The other direction: a C# null must be SENT as DBNull.Value, or the parameter is treated as missing.
        await using var update = new SqlCommand("UPDATE dbo.Products SET DiscontinuedAt = @at WHERE Id = 5;", connection);
        DateTime? at = null;
        update.Parameters.Add("@at", SqlDbType.DateTime2).Value = (object?)at ?? DBNull.Value;
        Assert.Equal(1, await update.ExecuteNonQueryAsync());
    }

    [Fact]
    public async Task A_transaction_that_is_not_committed_never_happened()
    {
        var cs = await FreshDatabaseAsync();

        await using (var connection = new SqlConnection(cs))
        {
            await connection.OpenAsync();
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
            await using var delete = new SqlCommand("DELETE FROM dbo.OrderLines;", connection, transaction);
            Assert.Equal(4, await delete.ExecuteNonQueryAsync());
            // no CommitAsync: disposing the transaction rolls it back
        }

        Assert.Equal(4, await db.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.OrderLines"));
    }

    [Fact]
    public async Task Dapper_same_query_a_quarter_of_the_code()
    {
        var cs = await FreshDatabaseAsync();
        await using var connection = new SqlConnection(cs);   // Dapper opens and closes it when needed

        // Columns are matched to the record by NAME. The anonymous object becomes the parameters.
        var cheap = (await connection.QueryAsync<Product>(
            "SELECT Id, Name, Category, Price, Stock, DiscontinuedAt FROM dbo.Products WHERE Price < @max ORDER BY Price;",
            new { max = 20m })).ToList();

        Assert.Equal(["Old Manual", "Ebook"], cheap.Select(p => p.Name));

        // One value, one optional row:
        Assert.Equal(3, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Customers;"));
        Assert.Null(await connection.QuerySingleOrDefaultAsync<Product>(
            "SELECT Id, Name, Category, Price, Stock, DiscontinuedAt FROM dbo.Products WHERE Id = @id;", new { id = 999 }));
    }

    [Fact]
    public async Task EfCore_tracked_entities_write_themselves_back()
    {
        var cs = await FreshDatabaseAsync();
        await using var context = ShopContext.Create(cs);

        var mouse = await context.Products.SingleAsync(p => p.Name == "Mouse");   // SELECT TOP(2) ...
        mouse.Stock -= 1;                                                          // just a property
        await context.SaveChangesAsync();                                          // UPDATE ... SET Stock = @p0 WHERE Id = @p1

        Assert.Equal(49, await db.ScalarAsync<int>("SELECT Stock FROM dbo.Products WHERE Id = 2"));
    }

    [Fact]
    public async Task EfCore_set_based_update_without_loading_anything()
    {
        var cs = await FreshDatabaseAsync();
        await using var context = ShopContext.Create(cs);

        // Built-in, no SQL text, and still ONE UPDATE statement in the database:
        var changed = await context.Products
            .Where(p => p.Category == "Hardware")
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.Stock, p => p.Stock + 100));

        Assert.Equal(3, changed);
        Assert.Equal(110, await db.ScalarAsync<int>("SELECT Stock FROM dbo.Products WHERE Id = 1"));
    }

    [Fact]
    public async Task A_broken_rule_arrives_as_SqlException_with_a_number()
    {
        var cs = await FreshDatabaseAsync();
        await using var connection = new SqlConnection(cs);

        var error = await Assert.ThrowsAsync<SqlException>(() =>
            connection.ExecuteAsync("INSERT INTO dbo.Customers (Name, Email) VALUES (N'Ada again', N'ada@example.com');"));

        output.WriteLine($"{error.Number}: {error.Message}");
        Assert.Contains(error.Number, new[] { 2601, 2627 });   // the two "duplicate key" numbers
    }
}
