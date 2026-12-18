# 10 · Entity Framework Core

**Level:** intermediate → advanced · **Time:** 3–4 hours · **Prerequisites:** 03, 04, 07

<!-- real-world:start -->
## Real-world example

**The situation.** The daily production report takes 40 seconds and times out at month end.

**What goes wrong.** The code loads every order, then each order's lines one at a time: 3,001
queries instead of one (the "N+1" problem). It tracks thousands of objects it never changes. And
when two planners edit the same order, the second save silently overwrites the first.

**The solved pattern.** **Ask the database for exactly what you need, and let it say no.** Select
only the columns the report shows, turn off tracking for reads, change many rows with one `UPDATE`,
read a page at a time, and add a concurrency token so the second planner's save fails loudly instead
of winning silently. Exercise 1 maps the tables, 2 and 3 select only what is needed, 4 updates
without loading, 5 catches the conflicting edit, and 6 pages.

**Interview version:** "Explain database normalization."
**Job version:** turn a 40-second report into 300 ms by reading the SQL your code actually sends.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

A **relational database** stores data in **tables**. A table is like a spreadsheet: every **row**
is one thing (one customer), every **column** is one fact about it (the name). Tables point at each
other with ids: an order row stores the id of its customer. You ask the database questions in a
language called **SQL** (`SELECT Name FROM Customers WHERE Id = 7`).

**EF Core** (Entity Framework Core) is an **ORM**, an object-relational mapper. It lets you work
with ordinary C# classes and writes the SQL for you:

- one class per table (an **entity**), one object per row
- a `DbContext` is your session with the database: you query through it, and it remembers what you
  loaded so that `SaveChangesAsync()` can write back only what changed
- you write queries with LINQ (module 03); EF translates them into SQL and runs them **in the
  database**

```mermaid
flowchart LR
    A["Your LINQ query<br/>db.Products.Where(p => p.PriceCents > 1000)"] --> B["EF Core<br/>translates"]
    B --> C["SQL<br/>SELECT ... WHERE PriceCents > 1000"]
    C --> D[("Database")]
    D -- rows --> E["EF Core<br/>builds objects"]
    E --> F["List&lt;Product&gt;"]
```

The shop used in this module has four tables:

```mermaid
erDiagram
    CUSTOMER ||--o{ ORDER : places
    ORDER ||--|{ ORDERLINE : contains
    PRODUCT ||--o{ ORDERLINE : "appears in"
    CUSTOMER { int Id string Name string Email }
    ORDER { int Id int CustomerId datetime PlacedAt }
    ORDERLINE { int Id int OrderId int ProductId int Quantity int UnitPriceCents }
    PRODUCT { int Id string Name string Category int PriceCents int Version }
```

Read `||--o{` as "one to many": one customer places zero or more orders.

The most important habit in this module: **let the database do the work.** Every round trip to
the database costs time, and every row you load costs memory. A query that filters, sums and counts
in SQL is usually hundreds of times cheaper than loading objects and looping in C#.

The tests use SQLite, a tiny database engine that runs inside the test process. There is nothing
to install.

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **table / row / column** | spreadsheet / one line in it / one field |
| **primary key** | the column that uniquely identifies a row, usually `Id` |
| **foreign key** | a column holding another table's id, e.g. `Order.CustomerId` |
| **entity** | a C# class that maps to a table |
| **`DbContext`** | your session with the database; holds the `DbSet`s and tracks changes |
| **`DbSet<T>`** | "the table of T", the starting point of a query |
| **navigation property** | a property that points at related entities, e.g. `customer.Orders` |
| **change tracking** | EF remembering the original values of loaded entities so it can save only the differences |
| **`Include`** | "also load this related data in the same query" |
| **projection** | selecting only the fields you need with `Select`, instead of whole entities |
| **N+1 problem** | 1 query for a list, then 1 more per item. The classic ORM performance bug |
| **index** | a lookup structure that makes searching a column fast. A **unique** index also forbids duplicates |
| **migration** | a versioned script that changes the database structure to match your classes |
| **optimistic concurrency** | "assume nobody else edits this row, but check when saving" |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> Framework applications normally use **Entity Framework 6**, a different library from EF Core with
> the same core ideas: `DbContext`, `DbSet`, LINQ, change tracking, migrations. Differences you will
> notice: `Include` with lambdas needs `using System.Data.Entity`, lazy loading is ON by default (so
> the N+1 problem is easier to cause), there is no `ExecuteUpdate`/`ExecuteDelete` (use raw SQL or a
> library), raw SQL is `Database.SqlQuery<T>` and `Database.ExecuteSqlCommand`, and configuration is
> `OnModelCreating` with a slightly different fluent API or an EDMX designer file in older code.
>
> More: [module 22, .NET Framework for modern .NET developers](../22-dotnet-framework/README.md).

## The short version, for experienced developers

EF Core is the default data-access layer in .NET: an ORM whose queries are **LINQ translated to
SQL**. Coming from Prisma, TypeORM or Drizzle the concepts map well; the differences that matter
are the **change tracker** and the fact that your query is real, compiler-checked C#.

## Prisma / TypeORM → EF Core

| Prisma / TypeORM | EF Core |
| --- | --- |
| `schema.prisma` / `@Entity()` classes | plain C# classes + `DbContext` (+ fluent config in `OnModelCreating`) |
| `PrismaClient` / `DataSource` | `DbContext` (scoped: one per request) |
| `prisma.user.findMany({ where, orderBy, take })` | `db.Users.Where(...).OrderBy(...).Take(n).ToListAsync(ct)` |
| `include: { posts: true }` | `.Include(u => u.Posts)` |
| `select: { name: true }` | `.Select(u => new { u.Name })` |
| `prisma.user.update({ where, data })` | load, set properties, `SaveChangesAsync()`; or `ExecuteUpdateAsync` |
| `prisma.$transaction([...])` | one `SaveChangesAsync()` is already a transaction; `BeginTransactionAsync` for more |
| `prisma migrate dev` | `dotnet ef migrations add Name` + `dotnet ef database update` |
| `prisma.$queryRaw` | `db.Database.SqlQuery<T>($"...")`, `FromSql($"...")` (parameterized by interpolation) |

## The mental model

```
your LINQ ──► expression tree ──► provider (SQL Server / Postgres / SQLite) ──► SQL ──► rows
                                                                                         │
entities ◄── materialization + CHANGE TRACKER snapshot ◄─────────────────────────────────┘
   │
   └─ you mutate properties ──► SaveChangesAsync() diffs against the snapshot ──► INSERT/UPDATE/DELETE in one transaction
```

- **`DbContext` = unit of work + identity map.** Short-lived, not thread-safe, registered scoped
  (`builder.Services.AddDbContext<AppDb>(o => o.UseNpgsql(cs))`). Never inject it into a singleton:
  use `IDbContextFactory<T>` or a scope there.
- **Tracking** costs memory and time. Read-only queries: `.AsNoTracking()` or, better, project
  to a DTO with `Select` (projections are never tracked).
- **Deferred execution** applies (module 03): nothing hits the database until `ToListAsync`,
  `FirstOrDefaultAsync`, `CountAsync`, `await foreach`...

## The five classic mistakes

| Mistake | Symptom | Fix |
| --- | --- | --- |
| N+1 queries | a loop that touches a navigation; hundreds of tiny SELECTs | `Include` or a `Select` projection |
| Loading entities to read two columns | slow, huge memory | `Select` into a DTO |
| Loading entities to bulk-update | 10,000 UPDATEs | `ExecuteUpdateAsync` / `ExecuteDeleteAsync` |
| `ToList()` before `Where()` | whole table in memory | keep it `IQueryable` until the end |
| Long-lived or shared `DbContext` | stale data, threading exceptions, memory growth | one context per unit of work |

You cannot review any of these by reading C#. **Look at the SQL**: `query.ToQueryString()`,
`LogTo(Console.WriteLine)`, or an interceptor like `Support/SqlLog` in this module, which the tests
use to assert how many statements your code sends.

## Concurrency

Two requests load the same row, both save: last write silently wins unless you opt in to
optimistic concurrency. Mark a column as a concurrency token (`IsConcurrencyToken()`, or
`IsRowVersion()` on SQL Server); EF adds `WHERE Version = @original` to the UPDATE and throws
`DbUpdateConcurrencyException` when no row matched. Exercise 5.

## Migrations (not exercised here, but you will use them daily)

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add AddTaskDueDate --project capstone/src/TaskTracker.Api
dotnet ef database update --project capstone/src/TaskTracker.Api
dotnet ef migrations script --idempotent -o migrate.sql   # what you actually run in production
```

Migrations are C# files checked into git. Review the generated SQL; never call
`Database.Migrate()` from several app instances at startup in production.

## Run it

```bash
dotnet test --project modules/10-efcore --filter-namespace "*.Examples"
dotnet test --project modules/10-efcore --filter-namespace "*.Tests"
```

Every test gets its own in-memory SQLite database (`Support/ShopDb.cs`): real SQL, real
constraints, milliseconds to create.

## Exercises, step by step

Open `Exercises/Shop.cs`. The entity classes at the top are given. To see the SQL that EF generates for your query, run `make examples M=10` (Windows: `.\course examples 10`): the examples log every statement.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `OnModelCreating`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

EF works out most of the database structure from your classes. Here you add three rules it cannot guess: the customer name is required and at most 100 characters, the email is at most 200 characters and must be unique, and `Product.Version` is a concurrency token.

**New ideas you will use**

- `modelBuilder.Entity<Customer>(customer => { ... })` opens the configuration for one entity.
- `Property(...)` configures a column; `HasIndex(...)` creates an index.

**A plan in plain words**

1. For `Customer.Name`: `IsRequired()` and `HasMaxLength(100)`.
2. For `Customer.Email`: `HasMaxLength(200)`, then a separate `HasIndex(c => c.Email).IsUnique()`.
3. For `Product.Version`: `IsConcurrencyToken()`.

<details>
<summary>Hint 1</summary>

`customer.Property(c => c.Name).IsRequired().HasMaxLength(100);`

</details>

<details>
<summary>Hint 2</summary>

`modelBuilder.Entity<Product>().Property(p => p.Version).IsConcurrencyToken();`

</details>

**Common mistakes**

- Checking uniqueness in C# with "does this email exist? no? then insert". Two requests can both pass the check at the same moment. Only a unique index in the database is watertight.

**Check it:** `make test M=10 EX=1` &nbsp;·&nbsp; Windows: `.\course test 10 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `GetCustomerSummariesAsync`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Return one line per customer: name, number of orders, and total money spent. Customers without orders must appear too, with 0 and 0. It must be a single SQL statement.

**New ideas you will use**

- Inside `Select`, you can use navigation properties and aggregates: `c.Orders.Count`, `c.Orders.SelectMany(o => o.Lines).Sum(...)`. EF turns them into SQL sub-queries.
- The total of one line is `Quantity * UnitPriceCents`.

**A plan in plain words**

1. Start from `db.Customers`, `OrderBy(c => c.Name)`.
2. `Select(c => new CustomerSummary(c.Name, c.Orders.Count, <sum over all lines of all orders>))`.
3. `ToListAsync(ct)`.

<details>
<summary>Hint 1</summary>

`c.Orders.SelectMany(o => o.Lines).Sum(l => l.Quantity * l.UnitPriceCents)`

</details>

**Common mistakes**

- `await db.Customers.ToListAsync()` followed by a `foreach` that queries orders per customer. That is the N+1 problem; the test counts SQL statements and fails.
- Starting from `db.Orders` and grouping. Customers without orders would disappear.

**Check it:** `make test M=10 EX=2` &nbsp;·&nbsp; Windows: `.\course test 10 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · `GetOrderDetailsAsync`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Load one order to display it: the order, its lines, and the product of each line. Return `null` if there is no such order.

**New ideas you will use**

- Related data is not loaded unless you ask. `Include(o => o.Lines)` asks for the lines, `ThenInclude(l => l.Product)` continues from each line to its product.
- `AsNoTracking()` tells EF you will not modify these objects, so it can skip remembering their original values.

**A plan in plain words**

1. `db.Orders.AsNoTracking()`
2. `.Include(o => o.Lines).ThenInclude(l => l.Product)`
3. `.FirstOrDefaultAsync(o => o.Id == orderId, ct)`

<details>
<summary>Hint 1</summary>

`FirstOrDefaultAsync` returns `null` when nothing matches, which is exactly the required behaviour.

</details>

**Common mistakes**

- Forgetting `ThenInclude`: `line.Product` is `null` and the page crashes when it prints the product name.
- Using `db.Orders.FindAsync(id)`: it cannot be combined with `Include`.

**Check it:** `make test M=10 EX=3` &nbsp;·&nbsp; Windows: `.\course test 10 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · `ApplyCategoryDiscountAsync`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Make every product of one category cheaper by a percentage, and return how many products were changed. Do it with one `UPDATE` statement, without loading the products.

**New ideas you will use**

- `ExecuteUpdateAsync` runs immediately as SQL. It does not use change tracking, and you do not call `SaveChangesAsync`.
- Prices are whole cents, so use integer maths: `price * (100 - percent) / 100`.

**A plan in plain words**

1. `db.Products.Where(p => p.Category == category)`
2. `.ExecuteUpdateAsync(set => set.SetProperty(p => p.PriceCents, p => p.PriceCents * (100 - percent) / 100), ct)`
3. Return its result: the number of rows affected.

<details>
<summary>Hint 1</summary>

`SetProperty(column, newValueExpression)`: the second lambda receives the current row, so the new price can be computed from the old one.

</details>

**Common mistakes**

- Loading 50,000 products, changing each one in a loop, and saving. It works, but it sends 50,000 updates. The test checks that no product was loaded.

**Check it:** `make test M=10 EX=4` &nbsp;·&nbsp; Windows: `.\course test 10 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · `TryRenameAsync`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Two people open the same product in an edit form. The first saves. When the second saves, their change must not silently overwrite the first one. Return `true` if the rename was saved, `false` if someone else got there first.

**New ideas you will use**

- Because `Version` is a concurrency token (exercise 1), EF adds `WHERE Version = <the value I loaded>` to its `UPDATE`. If nobody changed the row, one row is updated. If somebody did, zero rows match and EF throws `DbUpdateConcurrencyException`.

**A plan in plain words**

1. Set `product.Name = newName` and `product.Version++`.
2. `try { await db.SaveChangesAsync(ct); return true; }`
3. `catch (DbUpdateConcurrencyException)`: reload the entity from the database and return `false`.

<details>
<summary>Hint 1</summary>

`await db.Entry(product).ReloadAsync(ct);` replaces the object's values with what is in the database now.

</details>

**Common mistakes**

- Catching the exception and saving again. That is "last write wins", the data loss this exercise is about.
- Forgetting to increment `Version`. Then the next editor cannot detect *your* change.

**Check it:** `make test M=10 EX=5` &nbsp;·&nbsp; Windows: `.\course test 10 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · `GetProductPageAsync`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

A list page shows 20 products at a time and "page 3 of 12". Return the products of the requested page (pages start at 1), ordered by name, together with the total number of products.

**New ideas you will use**

- `Skip(n)` jumps over n rows, `Take(n)` returns the next n. In SQL these become `OFFSET` and `LIMIT`.

**A plan in plain words**

1. `var total = await db.Products.CountAsync(ct);`
2. `OrderBy(p => p.Name)`, then `Skip((page - 1) * pageSize)`, then `Take(pageSize)`, then `ToListAsync(ct)`.
3. Return the tuple `(items, total)`.

<details>
<summary>Hint 1</summary>

Page 1 skips 0. Page 2 skips `pageSize`. In general: `(page - 1) * pageSize`.

</details>

**Common mistakes**

- Paging without `OrderBy`. The database may return rows in any order, so items can repeat or go missing between pages.
- `ToListAsync()` first and `Skip`/`Take` afterwards: that loads the whole table into memory.

**Check it:** `make test M=10 EX=6` &nbsp;·&nbsp; Windows: `.\course test 10 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Next: a real SQL Server

This module used SQLite inside the test process. [Module 21 · SQL Server](../21-sql-server/README.md)
is the follow-up: connecting to Microsoft SQL Server and querying it with plain ADO.NET, with
Dapper, with EF Core's built-in methods, and with raw SQL through EF Core.

## Things a senior would point out

- Do not wrap EF in a generic `IRepository<T>`: `DbSet<T>` already is one, and the wrapper hides
  `Include`, projections and bulk operations. Wrap *queries that mean something* instead.
- The EF "InMemory" provider is not a relational database (no constraints, no SQL). Test against
  SQLite in-memory or, for provider-specific behaviour, the real engine in a container (Testcontainers).
- Always pass the `CancellationToken`.
- `Include` on several collections multiplies rows (cartesian explosion): use `AsSplitQuery()`.
- Offset paging gets slow on deep pages; keyset paging (`WHERE Id > @last ORDER BY Id`) does not.
- Hot read paths can drop to Dapper or raw SQL on the same connection. EF is a tool, not a religion.
