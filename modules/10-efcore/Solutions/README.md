# Solutions explained · 10 · Entity Framework Core

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### OnModelCreating

*What each line changes in the database schema*

![Line-by-line walkthrough of OnModelCreating](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | EF Core already guessed tables and keys from the classes. This method adds what it cannot guess. | `table Customers (by convention)` |
| 5 | Name: NOT NULL and at most 100 characters. | `Name   TEXT(100) NOT NULL` |
| 6 | Email: at most 200 characters. | `Email  TEXT(200)` |
| 7 | A unique index: the DATABASE refuses a second customer with the same email. | `UNIQUE INDEX on Email` |
| 10 | Version becomes a concurrency token: every UPDATE also checks that Version is unchanged. | `UPDATE ... WHERE Id = @id AND Version = @old` |

**Why it is written this way**

- Rules in the model end up in the database itself, so they hold for every program that writes to it, not only for this code.
- A uniqueness check done in C# ("look first, then insert") has a gap between the two steps. Only an index closes it.
- The fluent API keeps the entity classes plain. Attributes on the properties would also work; teams pick one style.

## Exercise 2

### GetCustomerSummariesAsync

*Traced with Ada (2 orders) and Bob (no orders)*

![Line-by-line walkthrough of GetCustomerSummariesAsync](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public static async Task<List<CustomerSummary>> GetCustomerSummariesAsync(ShopContext db,
    CancellationToken ct = default)
{
    return await db.Customers
        .OrderBy(c => c.Name)
        .Select(c => new CustomerSummary(
            c.Name,
            c.Orders.Count,
            c.Orders.SelectMany(o => o.Lines).Sum(l => l.Quantity * l.UnitPriceCents)))
        .ToListAsync(ct);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Start from Customers, not Orders. That is why customers WITHOUT orders are included. | `nothing sent to the database yet` |
| 5 | Still only describing the query. | `ORDER BY Name` |
| 6 | Project: say exactly which values are wanted. Only these are fetched. | `SELECT Name, ...` |
| 8 | Using the navigation inside the query becomes a COUNT in SQL. | `(SELECT COUNT(*) FROM Orders ...)` |
| 9 | All lines of all orders, quantity times price, summed. Also done by the database. | `(SELECT SUM(Quantity * UnitPriceCents) ...)` |
| 10 | NOW one SQL statement is sent, and the rows come back as summaries. | `Ada  2  4200`<br>`Bob  0     0` |

**Why it is written this way**

- One round trip, whatever the number of customers. Loading customers and then looping over `customer.Orders` would send one extra query per customer: the N+1 problem.
- A projection to a small record fetches three columns instead of whole entities, and nothing is change-tracked.
- The sum over no rows is 0 because the target type is a non-nullable `int`.

## Exercise 3

### GetOrderDetailsAsync

*Traced with orderId = 5 (two lines)*

![Line-by-line walkthrough of GetOrderDetailsAsync](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public static async Task<Order?> GetOrderDetailsAsync(ShopContext db, int orderId,
    CancellationToken ct = default)
{
    return await db.Orders
        .AsNoTracking()
        .Include(o => o.Lines)
        .ThenInclude(l => l.Product)
        .SingleOrDefaultAsync(o => o.Id == orderId, ct);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Start describing a query on Orders. |  |
| 5 | For display only: tell EF Core not to remember these objects for change detection. | `tracking: off (faster, less memory)` |
| 6 | Related data is NOT loaded unless asked for. Include asks for the lines... | `Order + Lines` |
| 7 | ...and ThenInclude goes one level deeper: each line's product. | `Order + Lines + Product` |
| 8 | Execute. Exactly one match gives the order; none gives null. | `Order 5`<br>`  2 x Keyboard`<br>`  1 x Mouse` |

**Why it is written this way**

- Without `Include`, `order.Lines` would simply be empty. EF Core does not load related data behind your back unless lazy loading is switched on, and it usually should not be.
- `AsNoTracking` is the right default for read-only requests. Tracking is only needed when you intend to change and save.
- `SingleOrDefault` states that an id matches at most one row; `FirstOrDefault` would hide a duplicate.

## Exercise 4

### ApplyCategoryDiscountAsync

*Traced with category = "books", percent = 10, three matching products*

![Line-by-line walkthrough of ApplyCategoryDiscountAsync](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public static async Task<int> ApplyCategoryDiscountAsync(ShopContext db, string category,
    int percent, CancellationToken ct = default)
{
    return await db.Products
        .Where(p => p.Category == category)
        .ExecuteUpdateAsync(s => s.SetProperty(p => p.PriceCents, p =>
            p.PriceCents * (100 - percent) / 100), ct);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | Describe WHICH rows. | `WHERE Category = 'books'` |
| 6 | ExecuteUpdate turns the whole thing into ONE UPDATE statement. No product is loaded into memory. | `UPDATE Products SET ...` |
| 6 | The new value is computed by the database from the old one, in whole cents. | `PriceCents = PriceCents * 90 / 100`<br>`1000 -> 900` |
| 4 | The result is the number of rows the database changed. | `returns 3` |

**Why it is written this way**

- The load-change-save way would fetch every product, change it in C#, and send one UPDATE per row. For ten thousand products that is ten thousand statements instead of one.
- `ExecuteUpdate` runs immediately and bypasses the change tracker. Entities already loaded in this context still show the old price, so do not mix the two styles in one unit of work.

## Exercise 5

### TryRenameAsync

*Traced when someone else changed the product after we loaded it*

![Line-by-line walkthrough of TryRenameAsync](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public static async Task<bool> TryRenameAsync(ShopContext db, Product product, string newName,
    CancellationToken ct = default)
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | We loaded the product at Version 1. Meanwhile another user saved it: the database now has Version 2. | `ours: Version 1`<br>`database: Version 2` |
| 5 | Make our change and bump the version. | `ours: Version 2 (was 1)` |
| 9 | EF Core sends: UPDATE ... WHERE Id = 7 AND Version = 1. No row has Version 1 any more. | `rows affected: 0` |
| 12 | Zero rows where one was expected: EF Core throws. Our change was NOT written. | `conflict detected` |
| 14 | Refresh our object with what is really in the database, so the caller can show it. | `ours: the other user's values, Version 2` |
| 15 | Report the conflict instead of overwriting the other user's work. | `returns false` |

**Why it is written this way**

- Without the token the second save silently wins and the first user's change disappears: a lost update.
- Nothing is locked while the user is thinking. The check happens only at the moment of saving, which is why it is called *optimistic*.
- On SQL Server you would normally use a `rowversion` column that the database bumps itself. SQLite has none, so this course bumps an integer by hand.

## Exercise 6

### GetProductPageAsync

*Traced with page = 2, pageSize = 10, 25 products*

![Line-by-line walkthrough of GetProductPageAsync](../media/sol6.gif)

<sub>[Open as a video](../media/sol6.mp4) to pause on any step.</sub>

```csharp
public static async Task<(List<Product> Items, int Total)> GetProductPageAsync(ShopContext db,
    int page, int pageSize, CancellationToken ct = default)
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | First query: how many products are there in total? Needed to show 'page 2 of 3'. | `total = 25` |
| 6 | Second query, read-only. |  |
| 7 | Paging REQUIRES a fixed order. Without it the database may return rows in any order. | `ORDER BY Name` |
| 8 | Skip the pages before this one. | `(2 - 1) * 10 = skip 10` |
| 9 | Take one page. | `take 10  -> rows 11 to 20` |
| 10 | Execute: only ten rows travel from the database. | `items = 10 products` |
| 11 | Return both values as a tuple. | `(10 items, 25)` |

**Why it is written this way**

- Skip and Take are translated to SQL (`LIMIT`/`OFFSET`). Calling `ToList()` first and paging in memory would transfer the whole table.
- Without `OrderBy`, the same product can appear on two pages or on none.
- Offset paging gets slow for very deep pages; large data sets page by key instead ("give me ten after name X").
