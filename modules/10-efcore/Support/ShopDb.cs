using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace M10.EfCore.Support;

/// <summary>
/// A real relational database per test: SQLite in memory. It lives as long as the connection
/// stays open, so every context created here shares the same data. Fast, isolated, and it runs
/// real SQL (the EF "InMemory" provider does not, which is why you should avoid it).
/// </summary>
public sealed class ShopDb : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly DbContextOptions<ShopContext> _options;

    public ShopDb()
    {
        _connection.Open();
        _options = new DbContextOptionsBuilder<ShopContext>()
            .UseSqlite(_connection)
            .AddInterceptors(Sql)
            .Options;

        using var db = CreateContext();
        db.Database.EnsureCreated();   // tests only. Real apps use migrations.
        Seed(db);
        Sql.Commands.Clear();
    }

    /// <summary>Every SQL command EF sent, in order. The honest way to find N+1 queries.</summary>
    public SqlLog Sql { get; } = new();

    public ShopContext CreateContext() => new(_options);

    private static void Seed(ShopContext db)
    {
        var keyboard = new Product { Name = "Keyboard", Category = "Hardware", PriceCents = 10_000 };
        var mouse = new Product { Name = "Mouse", Category = "Hardware", PriceCents = 2_500 };
        var ebook = new Product { Name = "Ebook", Category = "Books", PriceCents = 1_500 };

        var ada = new Customer { Name = "Ada", Email = "ada@example.com" };
        var linus = new Customer { Name = "Linus", Email = "linus@example.com" };
        var grace = new Customer { Name = "Grace", Email = "grace@example.com" };   // no orders

        ada.Orders.Add(new Order
        {
            PlacedAt = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc),
            Lines =
            [
                new OrderLine { Product = keyboard, Quantity = 1, UnitPriceCents = 10_000 },
                new OrderLine { Product = mouse, Quantity = 2, UnitPriceCents = 2_500 },
            ],
        });
        ada.Orders.Add(new Order
        {
            PlacedAt = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
            Lines = [new OrderLine { Product = ebook, Quantity = 1, UnitPriceCents = 1_500 }],
        });
        linus.Orders.Add(new Order
        {
            PlacedAt = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc),
            Lines = [new OrderLine { Product = mouse, Quantity = 4, UnitPriceCents = 2_500 }],
        });

        db.AddRange(ada, linus, grace);
        db.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();
}

public sealed class SqlLog : DbCommandInterceptor
{
    public List<string> Commands { get; } = [];

    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Commands.Add(command.CommandText);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Commands.Add(command.CommandText);
        return ValueTask.FromResult(result);
    }

    public override InterceptionResult<int> NonQueryExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
    {
        Commands.Add(command.CommandText);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Commands.Add(command.CommandText);
        return ValueTask.FromResult(result);
    }

    public override InterceptionResult<object> ScalarExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
    {
        Commands.Add(command.CommandText);
        return result;
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
    {
        Commands.Add(command.CommandText);
        return ValueTask.FromResult(result);
    }
}
