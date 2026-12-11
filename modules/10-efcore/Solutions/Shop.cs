using Microsoft.EntityFrameworkCore;

namespace M10.EfCore.Solutions;

// ----- Entities: plain classes, EF discovers them by convention --------------------------------
public class Customer
{
    public int Id { get; set; }                    // "Id" -> primary key, auto-increment
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public List<Order> Orders { get; } = [];       // navigation: one customer, many orders
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public int PriceCents { get; set; }            // SQLite has no decimal type; on SQL Server use decimal(18,2)
    public int Version { get; set; }               // bumped on every change (exercise 5)
}

public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }            // "<Navigation>Id" -> foreign key
    public Customer Customer { get; set; } = null!;
    public DateTime PlacedAt { get; set; }
    public List<OrderLine> Lines { get; set; } = [];
}

public class OrderLine
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }
    public int UnitPriceCents { get; set; }
}

public record CustomerSummary(string Name, int OrderCount, int TotalCents);

public class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    // EXERCISE 1: Configure the model with the fluent API:
    //   - Customer.Name: required, max length 100
    //   - Customer.Email: max length 200, with a UNIQUE index
    //   - Product.Version: a concurrency token
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(customer =>
        {
            customer.Property(c => c.Name).IsRequired().HasMaxLength(100);
            customer.Property(c => c.Email).HasMaxLength(200);
            customer.HasIndex(c => c.Email).IsUnique();
        });

        modelBuilder.Entity<Product>().Property(p => p.Version).IsConcurrencyToken();
    }
}

public static class ShopQueries
{
    // EXERCISE 2: One row per customer (INCLUDING customers without orders), ordered by name:
    //   name, number of orders, and total spent (sum of Quantity * UnitPriceCents over all lines).
    //   It must be ONE SQL statement: project with Select, do not load entities and loop.
    public static async Task<List<CustomerSummary>> GetCustomerSummariesAsync(ShopContext db, CancellationToken ct = default)
    {
        return await db.Customers
            .OrderBy(c => c.Name)
            .Select(c => new CustomerSummary(
                c.Name,
                c.Orders.Count,
                c.Orders.SelectMany(o => o.Lines).Sum(l => l.Quantity * l.UnitPriceCents)))
            .ToListAsync(ct);
    }

    // EXERCISE 3: Load one order WITH its lines AND each line's product, for display only
    //   (so: not tracked). Null when it does not exist. One round trip.
    //   Hint: Include / ThenInclude / AsNoTracking.
    public static async Task<Order?> GetOrderDetailsAsync(ShopContext db, int orderId, CancellationToken ct = default)
    {
        return await db.Orders
            .AsNoTracking()
            .Include(o => o.Lines)
            .ThenInclude(l => l.Product)
            .SingleOrDefaultAsync(o => o.Id == orderId, ct);
    }

    // EXERCISE 4: Reduce the price of every product in a category by `percent` (integer maths:
    //   price * (100 - percent) / 100) and return how many rows changed.
    //   Do it as ONE UPDATE statement without loading any product. Hint: ExecuteUpdateAsync.
    public static async Task<int> ApplyCategoryDiscountAsync(ShopContext db, string category, int percent, CancellationToken ct = default)
    {
        return await db.Products
            .Where(p => p.Category == category)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.PriceCents, p => p.PriceCents * (100 - percent) / 100), ct);
    }

    // EXERCISE 5: Optimistic concurrency. `product` was loaded by `db` a while ago (say, when the
    //   edit form was opened). Rename it, increment Version and save.
    //   - saved -> return true
    //   - someone else changed the row in the meantime (DbUpdateConcurrencyException) -> reload the
    //     entity so it shows the current database values, and return false
    public static async Task<bool> TryRenameAsync(ShopContext db, Product product, string newName, CancellationToken ct = default)
    {
        product.Name = newName;
        product.Version++;

        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            await db.Entry(product).ReloadAsync(ct);
            return false;
        }
    }

    // EXERCISE 6: Paging. Return page number `page` (1-based) of products ordered by name, plus the
    //   total number of products. Two statements: a COUNT and a SELECT with LIMIT/OFFSET.
    public static async Task<(List<Product> Items, int Total)> GetProductPageAsync(ShopContext db, int page, int pageSize, CancellationToken ct = default)
    {
        var total = await db.Products.CountAsync(ct);
        var items = await db.Products
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }
}
