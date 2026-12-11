using M10.EfCore.Support;
using Microsoft.EntityFrameworkCore;

namespace M10.EfCore.Examples;

public sealed class EfTour(ITestOutputHelper output) : IDisposable
{
    private readonly ShopDb _shop = new();

    public void Dispose() => _shop.Dispose();

    [Fact]
    public async Task LINQ_becomes_SQL_only_when_enumerated()
    {
        await using var db = _shop.CreateContext();

        IQueryable<string> query = db.Products
            .Where(p => p.Category == "Hardware" && p.PriceCents > 5_000)
            .OrderBy(p => p.Name)
            .Select(p => p.Name);                 // still nothing sent

        output.WriteLine(query.ToQueryString());  // peek at the SQL without running it
        Assert.Empty(_shop.Sql.Commands);

        var names = await query.ToListAsync();    // NOW it runs: one SELECT with WHERE + ORDER BY

        Assert.Equal(["Keyboard"], names);
        Assert.Single(_shop.Sql.Commands);
        Assert.Contains("WHERE", _shop.Sql.Commands[0]);
    }

    [Fact]
    public async Task The_change_tracker_turns_property_sets_into_UPDATEs()
    {
        await using var db = _shop.CreateContext();

        var mouse = await db.Products.SingleAsync(p => p.Name == "Mouse");   // tracked
        Assert.Equal(EntityState.Unchanged, db.Entry(mouse).State);

        mouse.PriceCents = 3_000;                                            // just a property set
        Assert.Equal(EntityState.Modified, db.Entry(mouse).State);

        await db.SaveChangesAsync();                                         // unit of work: one transaction

        Assert.Contains(_shop.Sql.Commands, sql => sql.StartsWith("UPDATE"));
        await using var fresh = _shop.CreateContext();
        Assert.Equal(3_000, (await fresh.Products.SingleAsync(p => p.Name == "Mouse")).PriceCents);
    }

    [Fact]
    public async Task AsNoTracking_for_read_only_queries()
    {
        await using var db = _shop.CreateContext();

        var products = await db.Products.AsNoTracking().ToListAsync();

        Assert.Equal(3, products.Count);
        Assert.Empty(db.ChangeTracker.Entries());   // nothing to snapshot, nothing to diff: faster, less memory
    }

    [Fact]
    public async Task The_N_plus_1_problem_and_two_cures()
    {
        // The disease: 1 query for the orders, then 1 more PER order.
        await using (var db = _shop.CreateContext())
        {
            var orders = await db.Orders.ToListAsync();
            foreach (var order in orders)
            {
                await db.Entry(order).Collection(o => o.Lines).LoadAsync();
            }
            Assert.Equal(1 + 3, _shop.Sql.Commands.Count);
        }

        // Cure 1: eager loading with Include (a JOIN).
        _shop.Sql.Commands.Clear();
        await using (var db = _shop.CreateContext())
        {
            var orders = await db.Orders.Include(o => o.Lines).ToListAsync();
            Assert.Equal(4, orders.Sum(o => o.Lines.Count));
            Assert.Single(_shop.Sql.Commands);
        }

        // Cure 2 (usually best): project exactly the columns you need.
        _shop.Sql.Commands.Clear();
        await using (var db = _shop.CreateContext())
        {
            var totals = await db.Orders
                .Select(o => new { o.Id, Total = o.Lines.Sum(l => l.Quantity * l.UnitPriceCents) })
                .ToListAsync();
            Assert.Equal(26_500, totals.Sum(t => t.Total));
            Assert.Single(_shop.Sql.Commands);
        }
    }

    private static bool IsShortName(string name) => name.Length <= 5;

    [Fact]
    public async Task Untranslatable_code_fails_loudly()
    {
        await using var db = _shop.CreateContext();

        // EF cannot turn your C# method into SQL. Since EF Core 3 this throws instead of silently
        // downloading the whole table and filtering in memory.
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => db.Products.Where(p => IsShortName(p.Name)).ToListAsync());

        Assert.Contains("could not be translated", ex.Message);
    }

    [Fact]
    public async Task Bulk_operations_skip_the_change_tracker()
    {
        await using var db = _shop.CreateContext();

        var deleted = await db.Products.Where(p => p.Category == "Books" && !db.OrderLines.Any(l => l.ProductId == p.Id)).ExecuteDeleteAsync();
        var updated = await db.Products.Where(p => p.Category == "Hardware").ExecuteUpdateAsync(s => s.SetProperty(p => p.Category, "Peripherals"));

        Assert.Equal(0, deleted);   // the ebook has an order line, so it stays
        Assert.Equal(2, updated);
        Assert.Equal(2, _shop.Sql.Commands.Count);   // one DELETE, one UPDATE, zero entities loaded
    }

    [Fact]
    public async Task A_DbContext_is_a_short_lived_unit_of_work()
    {
        // One context per request/operation (DI registers it as SCOPED). It is not thread-safe
        // and its change tracker only grows, so never keep one in a singleton.
        await using var first = _shop.CreateContext();
        await using var second = _shop.CreateContext();

        var a = await first.Customers.SingleAsync(c => c.Name == "Ada");
        var b = await second.Customers.SingleAsync(c => c.Name == "Ada");
        var again = await first.Customers.SingleAsync(c => c.Name == "Ada");

        Assert.NotSame(a, b);       // different contexts, different objects
        Assert.Same(a, again);      // same context: identity map returns the tracked instance
    }
}
