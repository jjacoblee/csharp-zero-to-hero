using M21.SqlServer.Support;
using Microsoft.Data.SqlClient;

namespace M21.SqlServer.Tests;

// These tests talk to a real SQL Server. Without one they are SKIPPED (yellow), not failed.
// "Get a SQL Server" in the module README shows how to get one on Windows in a few minutes.
// Every test starts from the same freshly seeded database, so the order does not matter.

public class Ex1_ConnectionStringTests
{
    // No server needed for these two.

    [Fact]
    public void Ex1_Windows_sign_in_when_no_user_is_given()
    {
        var builder = new SqlConnectionStringBuilder(AdoNetQueries.BuildConnectionString(@"(localdb)\MSSQLLocalDB", "Shop"));

        Assert.Equal(@"(localdb)\MSSQLLocalDB", builder.DataSource);
        Assert.Equal("Shop", builder.InitialCatalog);
        Assert.True(builder.IntegratedSecurity);
        Assert.Equal(SqlConnectionEncryptOption.Mandatory, builder.Encrypt);
        Assert.True(builder.TrustServerCertificate);
        Assert.Equal("CSharpCourse", builder.ApplicationName);
        Assert.Equal(5, builder.ConnectTimeout);
    }

    [Fact]
    public void Ex1_Sql_sign_in_keeps_awkward_passwords_intact()
    {
        // A password with ; and = in it breaks a connection string that is glued together by hand.
        var builder = new SqlConnectionStringBuilder(
            AdoNetQueries.BuildConnectionString("localhost,1433", "Shop", "course", "p;ss=w'ord"));

        Assert.False(builder.IntegratedSecurity);
        Assert.Equal("course", builder.UserID);
        Assert.Equal("p;ss=w'ord", builder.Password);
        Assert.Equal("Shop", builder.InitialCatalog);
    }
}

[Collection(SqlServerCollection.Name)]
public class AdoNetTests(SqlServerDb db)
{
    private async Task<string> FreshDatabaseAsync()
    {
        db.RequireServer();
        await db.ResetAsync();
        return db.ConnectionString;
    }

    [Fact]
    public async Task Ex1_Connects_and_reads_the_database_name()
    {
        var cs = await FreshDatabaseAsync();

        Assert.Equal(SqlServerDb.DatabaseName, await AdoNetQueries.GetDatabaseNameAsync(cs));
    }

    [Fact]
    public async Task Ex2_Finds_products_of_a_category_up_to_a_price_cheapest_first()
    {
        var cs = await FreshDatabaseAsync();

        var products = await AdoNetQueries.FindProductsAsync(cs, "Hardware", 100.00m);

        Assert.Equal(["Mouse", "Keyboard"], products.Select(p => p.Name));
        Assert.Equal(new Product(2, "Mouse", "Hardware", 25.50m, 50, null), products[0]);
    }

    [Fact]
    public async Task Ex2_Reads_NULL_as_null_and_a_date_as_a_date()
    {
        var cs = await FreshDatabaseAsync();

        var books = await AdoNetQueries.FindProductsAsync(cs, "Books", 1000m);

        Assert.Equal(["Old Manual", "Ebook"], books.Select(p => p.Name));
        Assert.Equal(new DateTime(2025, 6, 1), books[0].DiscontinuedAt);
        Assert.Null(books[1].DiscontinuedAt);
    }

    [Fact]
    public async Task Ex2_Text_from_a_user_is_data_never_SQL()
    {
        var cs = await FreshDatabaseAsync();

        // If this text were glued into the SQL it would return every product, or drop the table.
        var products = await AdoNetQueries.FindProductsAsync(cs, "Books' OR 1=1; DROP TABLE dbo.OrderLines; --", 1000m);

        Assert.Empty(products);
        Assert.Equal(4, await db.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.OrderLines"));
    }

    [Fact]
    public async Task Ex3_Insert_returns_the_new_id()
    {
        var cs = await FreshDatabaseAsync();

        var id = await AdoNetQueries.InsertProductAsync(cs, new NewProduct("Webcam", "Hardware", 59.90m, 7));

        Assert.Equal(6, id);   // five products are seeded
        Assert.Equal("Webcam", await db.ScalarAsync<string>($"SELECT Name FROM dbo.Products WHERE Id = {id}"));
        Assert.Equal(59.90m, await db.ScalarAsync<decimal>($"SELECT Price FROM dbo.Products WHERE Id = {id}"));
    }

    [Fact]
    public async Task Ex3_SetPrice_says_whether_a_row_was_changed()
    {
        var cs = await FreshDatabaseAsync();

        Assert.True(await AdoNetQueries.SetPriceAsync(cs, 2, 27.00m));
        Assert.False(await AdoNetQueries.SetPriceAsync(cs, 999, 1.00m));

        Assert.Equal(27.00m, await db.ScalarAsync<decimal>("SELECT Price FROM dbo.Products WHERE Id = 2"));
    }

    [Fact]
    public async Task Ex4_PlaceOrder_changes_three_tables_together()
    {
        var cs = await FreshDatabaseAsync();

        var orderId = await AdoNetQueries.PlaceOrderAsync(cs, customerId: 2, productId: 3, quantity: 2);

        Assert.Equal(4, orderId);   // three orders are seeded
        Assert.Equal(1, await db.ScalarAsync<int>("SELECT Stock FROM dbo.Products WHERE Id = 3"));
        Assert.Equal(2, await db.ScalarAsync<int>("SELECT CustomerId FROM dbo.Orders WHERE Id = 4"));
        Assert.Equal(329.99m, await db.ScalarAsync<decimal>("SELECT UnitPrice FROM dbo.OrderLines WHERE OrderId = 4"));
        Assert.Equal(2, await db.ScalarAsync<int>("SELECT Quantity FROM dbo.OrderLines WHERE OrderId = 4"));
    }

    [Fact]
    public async Task Ex4_PlaceOrder_returns_null_and_changes_nothing_when_stock_is_short()
    {
        var cs = await FreshDatabaseAsync();

        var orderId = await AdoNetQueries.PlaceOrderAsync(cs, customerId: 2, productId: 3, quantity: 4);   // only 3 in stock

        Assert.Null(orderId);
        Assert.Equal(3, await db.ScalarAsync<int>("SELECT Stock FROM dbo.Products WHERE Id = 3"));
        Assert.Equal(3, await db.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.Orders"));
    }

    [Fact]
    public async Task Ex4_PlaceOrder_refuses_a_discontinued_product()
    {
        var cs = await FreshDatabaseAsync();
        await db.ScalarAsync<int>("UPDATE dbo.Products SET Stock = 10 WHERE Id = 5; SELECT 1;");

        Assert.Null(await AdoNetQueries.PlaceOrderAsync(cs, customerId: 1, productId: 5, quantity: 1));
        Assert.Equal(10, await db.ScalarAsync<int>("SELECT Stock FROM dbo.Products WHERE Id = 5"));
    }

    [Fact]
    public async Task Ex4_PlaceOrder_rolls_back_when_a_later_step_fails()
    {
        var cs = await FreshDatabaseAsync();

        // Customer 999 does not exist, so inserting the order breaks a foreign key AFTER the stock
        // was already taken. The transaction must put the stock back.
        await Assert.ThrowsAsync<SqlException>(() => AdoNetQueries.PlaceOrderAsync(cs, customerId: 999, productId: 1, quantity: 5));

        Assert.Equal(10, await db.ScalarAsync<int>("SELECT Stock FROM dbo.Products WHERE Id = 1"));
        Assert.Equal(3, await db.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.Orders"));
    }

    [Fact]
    public async Task Ex5_Restock_returns_the_output_parameter()
    {
        var cs = await FreshDatabaseAsync();

        Assert.Equal(8, await AdoNetQueries.RestockAsync(cs, productId: 3, quantity: 5));
        Assert.Equal(8, await db.ScalarAsync<int>("SELECT Stock FROM dbo.Products WHERE Id = 3"));
    }

    [Fact]
    public async Task Ex5_Restock_returns_null_for_an_unknown_product()
    {
        var cs = await FreshDatabaseAsync();

        Assert.Null(await AdoNetQueries.RestockAsync(cs, productId: 999, quantity: 5));
    }

    [Fact]
    public async Task Ex6_Bulk_insert_writes_every_row()
    {
        var cs = await FreshDatabaseAsync();
        var products = Enumerable.Range(1, 2_000)
            .Select(i => new NewProduct($"Sticker {i}", "Stickers", 0.50m + i / 100m, i))
            .ToList();

        var written = await AdoNetQueries.BulkInsertProductsAsync(cs, products);

        Assert.Equal(2_000, written);
        Assert.Equal(2_000, await db.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.Products WHERE Category = N'Stickers'"));
        Assert.Equal(20.50m, await db.ScalarAsync<decimal>("SELECT Price FROM dbo.Products WHERE Name = N'Sticker 2000'"));
        Assert.Equal(7, await db.ScalarAsync<int>("SELECT Stock FROM dbo.Products WHERE Name = N'Sticker 7'"));
    }
}

[Collection(SqlServerCollection.Name)]
public class DapperTests(SqlServerDb db)
{
    private async Task<string> FreshDatabaseAsync()
    {
        db.RequireServer();
        await db.ResetAsync();
        return db.ConnectionString;
    }

    [Fact]
    public async Task Ex7_Customer_totals_include_customers_without_orders()
    {
        var cs = await FreshDatabaseAsync();

        var totals = await DapperQueries.GetCustomerTotalsAsync(cs);

        Assert.Equal(
            [
                new CustomerTotal("Ada", 2, 166.00m),
                new CustomerTotal("Grace", 0, 0m),
                new CustomerTotal("Linus", 1, 329.99m),
            ],
            totals);
    }

    [Fact]
    public async Task Ex7_Products_by_ids_skips_ids_that_do_not_exist()
    {
        var cs = await FreshDatabaseAsync();

        var products = await DapperQueries.GetProductsByIdsAsync(cs, [4, 1, 999, 5]);

        Assert.Equal([1, 4, 5], products.Select(p => p.Id));
        Assert.Equal(new Product(1, "Keyboard", "Hardware", 100.00m, 10, null), products[0]);
        Assert.Equal(new DateTime(2025, 6, 1), products[2].DiscontinuedAt);
    }

    [Fact]
    public async Task Ex7_Raise_prices_changes_only_products_on_sale_in_that_category()
    {
        var cs = await FreshDatabaseAsync();

        var changed = await DapperQueries.RaisePricesAsync(cs, "Books", 10m);

        Assert.Equal(1, changed);   // Old Manual is discontinued
        Assert.Equal(16.50m, await db.ScalarAsync<decimal>("SELECT Price FROM dbo.Products WHERE Id = 4"));
        Assert.Equal(5.00m, await db.ScalarAsync<decimal>("SELECT Price FROM dbo.Products WHERE Id = 5"));
        Assert.Equal(100.00m, await db.ScalarAsync<decimal>("SELECT Price FROM dbo.Products WHERE Id = 1"));
    }
}

[Collection(SqlServerCollection.Name)]
public class EfCoreTests(SqlServerDb db)
{
    private async Task<ShopContext> FreshContextAsync()
    {
        db.RequireServer();
        await db.ResetAsync();
        return ShopContext.Create(db.ConnectionString);
    }

    [Fact]
    public async Task Ex8_Category_stats_count_only_products_on_sale()
    {
        await using var context = await FreshContextAsync();

        var stats = await EfQueries.GetCategoryStatsAsync(context);

        Assert.Equal(2, stats.Count);
        Assert.Equal(new CategoryStats("Books", 1, 15.00m, 1000), stats[0]);
        Assert.Equal("Hardware", stats[1].Category);
        Assert.Equal(3, stats[1].Products);
        Assert.Equal(151.83m, Math.Round(stats[1].AveragePrice, 2));
        Assert.Equal(63, stats[1].TotalStock);
    }

    [Fact]
    public async Task Ex8_Paging_returns_one_page_in_name_order_untracked()
    {
        await using var context = await FreshContextAsync();

        var first = await EfQueries.GetProductPageAsync(context, page: 1, pageSize: 2);
        var third = await EfQueries.GetProductPageAsync(context, page: 3, pageSize: 2);

        Assert.Equal(["Ebook", "Keyboard"], first.Select(p => p.Name));
        Assert.Equal(["Old Manual"], third.Select(p => p.Name));
        Assert.Empty(context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task Ex9_Search_mixes_raw_SQL_with_LINQ()
    {
        await using var context = await FreshContextAsync();

        var found = await EfQueries.SearchProductsAsync(context, "o");

        // Keyboard, Monitor, Mouse, Ebook and Old Manual contain an "o"; Old Manual is discontinued.
        Assert.Equal(["Ebook", "Keyboard", "Monitor", "Mouse"], found.Select(p => p.Name));
        Assert.Empty(context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task Ex9_Search_term_is_a_parameter()
    {
        await using var context = await FreshContextAsync();

        var found = await EfQueries.SearchProductsAsync(context, "' OR 1=1 --");

        Assert.Empty(found);
    }

    [Fact]
    public async Task Ex9_Big_spenders_come_back_as_plain_records()
    {
        await using var context = await FreshContextAsync();

        Assert.Equal(
            [new CustomerTotal("Linus", 1, 329.99m), new CustomerTotal("Ada", 2, 166.00m)],
            await EfQueries.GetBigSpendersAsync(context, 100m));

        Assert.Equal(
            [new CustomerTotal("Linus", 1, 329.99m)],
            await EfQueries.GetBigSpendersAsync(context, 200m));
    }

    [Fact]
    public async Task Ex9_Discontinue_runs_one_statement_and_returns_the_row_count()
    {
        await using var context = await FreshContextAsync();
        var at = new DateTime(2026, 1, 15, 9, 30, 0);

        var changed = await EfQueries.DiscontinueCategoryAsync(context, "Hardware", at);

        Assert.Equal(3, changed);
        Assert.Equal(0, await db.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.Products WHERE Category = N'Hardware' AND DiscontinuedAt IS NULL"));
        Assert.Equal(at, await db.ScalarAsync<DateTime>("SELECT DiscontinuedAt FROM dbo.Products WHERE Id = 1"));
        Assert.Equal(1, await db.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.Products WHERE Category = N'Books' AND DiscontinuedAt IS NULL"));
    }
}
