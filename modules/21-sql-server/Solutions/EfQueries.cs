using Microsoft.EntityFrameworkCore;

namespace M21.SqlServer.Solutions;

// ----- The EF Core model for the same tables (given) ---------------------------------------------

/// <summary>An entity: a class that EF Core maps to one row of dbo.Products.</summary>
public class ProductEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public DateTime? DiscontinuedAt { get; set; }
}

public class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
{
    public DbSet<ProductEntity> Products => Set<ProductEntity>();

    /// <summary>A context for the course database. In an application this is done once, with
    /// services.AddDbContext&lt;ShopContext&gt;(o => o.UseSqlServer(connectionString)).</summary>
    public static ShopContext Create(string connectionString) =>
        new(new DbContextOptionsBuilder<ShopContext>().UseSqlServer(connectionString).Options);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductEntity>(product =>
        {
            product.ToTable("Products", "dbo");
            product.Property(p => p.Name).HasMaxLength(100);
            product.Property(p => p.Category).HasMaxLength(50);
            product.Property(p => p.Price).HasPrecision(18, 2);          // decimal(18,2)
            product.Property(p => p.DiscontinuedAt).HasColumnType("datetime2(0)");
        });
    }
}

/// <summary>
/// Part C: EF Core on SQL Server. First with the built-in query methods (LINQ), then with SQL you
/// write yourself for the cases where LINQ is not enough.
/// </summary>
public static class EfQueries
{
    // EXERCISE 8a: Built-in methods only (no SQL text). For the products ON SALE, one row per
    //   category, ordered by category: how many products, their average price, their total stock.
    //   It must run in the database as one statement (GROUP BY), not in a C# loop.
    public static async Task<List<CategoryStats>> GetCategoryStatsAsync(ShopContext db, CancellationToken ct = default)
    {
        return await db.Products
            .Where(p => p.DiscontinuedAt == null)
            .GroupBy(p => p.Category)
            .OrderBy(g => g.Key)
            .Select(g => new CategoryStats(
                g.Key,
                g.Count(),
                g.Average(p => p.Price),
                g.Sum(p => p.Stock)))
            .ToListAsync(ct);
    }

    // EXERCISE 8b: Built-in methods only. Page `page` (1-based) of ALL products ordered by name,
    //   `pageSize` per page, read-only (not tracked).
    public static async Task<List<ProductEntity>> GetProductPageAsync(ShopContext db, int page, int pageSize, CancellationToken ct = default)
    {
        return await db.Products
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
    }

    // EXERCISE 9a: Raw SQL that returns entities. Find the products whose name contains `term`
    //   with FromSql and a LIKE, then let LINQ add "on sale only" and "ordered by name" on top.
    //   The term must reach the server as a parameter: use the $"..." form of FromSql.
    public static async Task<List<ProductEntity>> SearchProductsAsync(ShopContext db, string term, CancellationToken ct = default)
    {
        var pattern = $"%{term}%";

        return await db.Products
            .FromSql($"SELECT * FROM dbo.Products WHERE Name LIKE {pattern}")
            .Where(p => p.DiscontinuedAt == null)
            .OrderBy(p => p.Name)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    // EXERCISE 9b: Raw SQL that returns something that is NOT an entity. The customers who spent
    //   at least `minimum`, biggest spender first, as CustomerTotal. Hint: Database.SqlQuery<T>.
    public static async Task<List<CustomerTotal>> GetBigSpendersAsync(ShopContext db, decimal minimum, CancellationToken ct = default)
    {
        return await db.Database
            .SqlQuery<CustomerTotal>($"""
                SELECT c.Name,
                       COUNT(DISTINCT o.Id) AS Orders,
                       SUM(l.Quantity * l.UnitPrice) AS Total
                FROM dbo.Customers AS c
                JOIN dbo.Orders AS o ON o.CustomerId = c.Id
                JOIN dbo.OrderLines AS l ON l.OrderId = o.Id
                GROUP BY c.Id, c.Name
                HAVING SUM(l.Quantity * l.UnitPrice) >= {minimum}
                ORDER BY Total DESC
                """)
            .ToListAsync(ct);
    }

    // EXERCISE 9c: A raw SQL statement that returns no rows. Mark every product of a category
    //   that is still on sale as discontinued at `at`. Return the number of rows changed.
    //   Hint: Database.ExecuteSqlAsync.
    public static async Task<int> DiscontinueCategoryAsync(ShopContext db, string category, DateTime at, CancellationToken ct = default)
    {
        return await db.Database.ExecuteSqlAsync(
            $"UPDATE dbo.Products SET DiscontinuedAt = {at} WHERE Category = {category} AND DiscontinuedAt IS NULL",
            ct);
    }
}
