using M10.EfCore.Support;
using Microsoft.EntityFrameworkCore;

namespace M10.EfCore.Tests;

public sealed class ShopTests : IDisposable
{
    private readonly ShopDb _shop = new();

    public void Dispose() => _shop.Dispose();

    [Fact]
    public void Ex1_Model_configuration()
    {
        using var db = _shop.CreateContext();
        var customer = db.Model.FindEntityType(typeof(Customer))!;
        var product = db.Model.FindEntityType(typeof(Product))!;

        Assert.Equal(100, customer.FindProperty(nameof(Customer.Name))!.GetMaxLength());
        Assert.False(customer.FindProperty(nameof(Customer.Name))!.IsNullable);
        Assert.Equal(200, customer.FindProperty(nameof(Customer.Email))!.GetMaxLength());
        Assert.True(product.FindProperty(nameof(Product.Version))!.IsConcurrencyToken);
    }

    [Fact]
    public async Task Ex1_The_database_enforces_unique_emails()
    {
        await using var db = _shop.CreateContext();
        db.Customers.Add(new Customer { Name = "Impostor", Email = "ada@example.com" });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Ex2_Customer_summaries_in_a_single_statement()
    {
        await using var db = _shop.CreateContext();

        var summaries = await ShopQueries.GetCustomerSummariesAsync(db);

        Assert.Equal(
            [new CustomerSummary("Ada", 2, 16_500), new CustomerSummary("Grace", 0, 0), new CustomerSummary("Linus", 1, 10_000)],
            summaries);
        Assert.Single(_shop.Sql.Commands);
        Assert.Empty(db.ChangeTracker.Entries());
    }

    [Fact]
    public async Task Ex3_Order_details_are_complete_untracked_and_one_round_trip()
    {
        await using var db = _shop.CreateContext();
        var orderId = await db.Orders.Where(o => o.Lines.Count == 2).Select(o => o.Id).SingleAsync();
        _shop.Sql.Commands.Clear();

        var order = await ShopQueries.GetOrderDetailsAsync(db, orderId);

        Assert.NotNull(order);
        Assert.Equal(["Keyboard", "Mouse"], order.Lines.Select(l => l.Product.Name).Order());
        Assert.Single(_shop.Sql.Commands);
        Assert.Empty(db.ChangeTracker.Entries());
    }

    [Fact]
    public async Task Ex3_Unknown_order_is_null()
    {
        await using var db = _shop.CreateContext();

        Assert.Null(await ShopQueries.GetOrderDetailsAsync(db, 9_999));
    }

    [Fact]
    public async Task Ex4_Discount_is_one_UPDATE_and_loads_nothing()
    {
        await using var db = _shop.CreateContext();

        var affected = await ShopQueries.ApplyCategoryDiscountAsync(db, "Hardware", 10);

        Assert.Equal(2, affected);
        var command = Assert.Single(_shop.Sql.Commands);
        Assert.StartsWith("UPDATE", command);
        Assert.Empty(db.ChangeTracker.Entries());

        var prices = await db.Products.AsNoTracking().ToDictionaryAsync(p => p.Name, p => p.PriceCents);
        Assert.Equal(9_000, prices["Keyboard"]);
        Assert.Equal(2_250, prices["Mouse"]);
        Assert.Equal(1_500, prices["Ebook"]);
    }

    [Fact]
    public async Task Ex5_Rename_succeeds_when_nobody_interfered()
    {
        await using var db = _shop.CreateContext();
        var mouse = await db.Products.SingleAsync(p => p.Name == "Mouse");

        Assert.True(await ShopQueries.TryRenameAsync(db, mouse, "Trackball"));

        await using var fresh = _shop.CreateContext();
        var saved = await fresh.Products.SingleAsync(p => p.Id == mouse.Id);
        Assert.Equal(("Trackball", 1), (saved.Name, saved.Version));
    }

    [Fact]
    public async Task Ex5_Rename_detects_a_concurrent_change()
    {
        await using var mine = _shop.CreateContext();
        var myCopy = await mine.Products.SingleAsync(p => p.Name == "Mouse");

        // Meanwhile, another request renames the same product.
        await using (var theirs = _shop.CreateContext())
        {
            var theirCopy = await theirs.Products.SingleAsync(p => p.Name == "Mouse");
            Assert.True(await ShopQueries.TryRenameAsync(theirs, theirCopy, "Their name"));
        }

        var saved = await ShopQueries.TryRenameAsync(mine, myCopy, "My name");

        Assert.False(saved);                           // lost the race, and we KNOW it
        Assert.Equal("Their name", myCopy.Name);       // reloaded: showing current data
        Assert.Equal(1, myCopy.Version);
        await using var fresh = _shop.CreateContext();
        Assert.Equal("Their name", (await fresh.Products.SingleAsync(p => p.Id == myCopy.Id)).Name);
    }

    [Fact]
    public async Task Ex6_Paging()
    {
        await using var db = _shop.CreateContext();

        var (first, total) = await ShopQueries.GetProductPageAsync(db, page: 1, pageSize: 2);
        var (second, _) = await ShopQueries.GetProductPageAsync(db, page: 2, pageSize: 2);

        Assert.Equal(3, total);
        Assert.Equal(["Ebook", "Keyboard"], first.Select(p => p.Name));
        Assert.Equal(["Mouse"], second.Select(p => p.Name));
        Assert.Equal(4, _shop.Sql.Commands.Count);
        Assert.Contains(_shop.Sql.Commands, sql => sql.Contains("LIMIT"));
    }
}
