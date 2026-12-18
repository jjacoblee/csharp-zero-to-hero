# 21 · SQL Server

**Level:** intermediate → advanced · **Time:** 4–5 hours · **Prerequisites:** 03, 04, 07, 10

> **When to do it:** right after [module 10](../10-efcore/README.md). It is numbered 21 only because
> it was added later. Module 10 taught EF Core on a toy database inside the test process. This
> module talks to a real **Microsoft SQL Server**, in the three ways you will meet at work.

<!-- real-world:start -->
## Real-world example

**The situation.** Placing an order writes the header, then the lines, then reserves the stock. The
network blips after the header. Now there is an order with no lines, and a planner releases it.

**What goes wrong.** There is no transaction, so half the work is saved. The SQL is built by gluing
strings, so a customer called O'Brien breaks it (and a curious user can do worse). Loading 50,000
rows one `INSERT` at a time takes ten minutes.

**The solved pattern.** **Parameters always, transactions for all-or-nothing, bulk for big loads.**
Every value goes in as a parameter. Work that must happen together runs in one transaction that
commits or rolls back as a whole. Stored procedures keep logic the database team owns. `SqlBulkCopy`
loads thousands of rows in one trip. Dapper and Entity Framework sit on top of the same rules.
Exercise 4 is the order transaction, 3 the parameters, 6 the bulk load, and 7 to 9 the same jobs
with Dapper and EF Core.

**Interview version:** "Write a query that finds the second-highest salary."
**Job version:** an order that is either fully saved or not saved at all, whatever the network does.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

**SQL Server** is a database that runs as its own program, usually on another machine. Your C#
code is a **client**: it opens a **connection** over the network, sends text written in **T-SQL**
(SQL Server's dialect of SQL), and gets **rows** back.

Every way of talking to SQL Server from C# does the same four things. The only difference is how
much of it you write yourself:

```mermaid
flowchart TB
    subgraph you["Who writes what"]
        direction LR
        A["<b>ADO.NET</b><br/>Microsoft.Data.SqlClient<br/><br/>you: SQL, parameters,<br/>reading every column"]
        B["<b>Dapper</b><br/><br/>you: SQL<br/>Dapper: parameters,<br/>rows to objects"]
        C["<b>EF Core</b><br/><br/>you: LINQ<br/>EF: SQL, parameters,<br/>objects, change tracking"]
    end
    A --> D["SqlConnection"]
    B --> D
    C --> D
    D -- "T-SQL + parameters" --> E[("SQL Server")]
    E -- rows --> D
```

- **ADO.NET** is the bottom layer, the driver. Nothing is hidden, which makes it the best place to
  learn what really happens. Dapper and EF Core are built on top of it.
- **Dapper** is a small library. You still write the SQL, and it removes the boring part: sending
  values in and turning rows into objects.
- **EF Core** writes the SQL for you from LINQ (module 10). When LINQ is not enough, it lets you
  drop down to your own SQL without leaving EF.

One round trip always looks like this:

```mermaid
sequenceDiagram
    participant App as Your code
    participant Pool as Connection pool
    participant Sql as SQL Server
    App->>Pool: OpenAsync()
    Pool-->>App: an open connection (reused, fast)
    App->>Sql: SQL text + parameter values, sent separately
    Sql-->>App: rows, one value, or "3 rows affected"
    App->>Pool: Dispose() gives the connection back
```

Three ideas carry the whole module:

1. **Values travel as parameters, never inside the SQL text.** If you glue a user's text into
   SQL, the user can write SQL. That is **SQL injection**, still one of the most common security
   holes. A parameter is sent next to the SQL as pure data, so it can never be run as code.
2. **Open late, close early.** Opening a connection is cheap because .NET keeps a **pool** of
   open ones. `await using` gives yours back as soon as you are done.
3. **Several changes that belong together go in a transaction.** Either all of them happen, or
   none.

The shop database of this module:

```mermaid
erDiagram
    CUSTOMERS ||--o{ ORDERS : places
    ORDERS ||--|{ ORDERLINES : contains
    PRODUCTS ||--o{ ORDERLINES : "appears in"
    CUSTOMERS { int Id string Name string Email }
    ORDERS { int Id int CustomerId datetime2 PlacedAt }
    ORDERLINES { int Id int OrderId int ProductId int Quantity decimal UnitPrice }
    PRODUCTS { int Id string Name string Category decimal Price int Stock datetime2 DiscontinuedAt }
```

`DiscontinuedAt` is empty (`NULL`) for a product that is still on sale. The tables, one stored
procedure and the starting rows are plain T-SQL in `Support/SqlServerDb.cs`. Read that file once:
it is the kind of script you will see at work.

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| T-SQL | SQL Server's own flavour of SQL: standard SQL plus extras such as `OUTPUT`, `TOP`, `OFFSET ... FETCH` |
| connection string | One line of text that says where the server is, which database, and how to sign in |
| ADO.NET | The basic .NET database classes: connection, command, parameter, reader, transaction |
| `Microsoft.Data.SqlClient` | The NuGet package with the ADO.NET classes for SQL Server (`SqlConnection`, `SqlCommand`, ...) |
| parameter | A named placeholder in SQL (`@category`) whose value is sent separately, as data |
| SQL injection | An attack where text from a user ends up being run as SQL |
| data reader | A forward-only cursor over the result: you read one row at a time |
| `DBNull.Value` | How ADO.NET represents a database `NULL`. It is not the same as C# `null` |
| scalar | A single value (first column of the first row), for example a count or a new id |
| transaction | A group of statements that succeed or fail as one |
| stored procedure | A named piece of T-SQL saved in the database, called like a function |
| bulk copy | SQL Server's fast path for inserting thousands of rows at once |
| Dapper | A "micro-ORM": you write SQL, it maps parameters and rows |
| raw SQL | SQL you write yourself and hand to EF Core, instead of LINQ |
| LocalDB | A tiny SQL Server for developers on Windows. No service, no setup |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> All of part A and B works on Framework: ADO.NET and Dapper are the same. `System.Data.SqlClient`
> is built in and is what older code uses; `Microsoft.Data.SqlClient` is its maintained successor
> and also supports Framework. Part C differs: Framework projects use EF6, where the raw SQL doors
> are `context.Database.SqlQuery<T>(sql, parameters)`, `DbSet.SqlQuery` and
> `context.Database.ExecuteSqlCommand`. They take the SQL and `SqlParameter` objects separately;
> there is no interpolated-string protection, so the rule "never build the SQL text from values" is
> yours to keep.
>
> More: [module 22, .NET Framework for modern .NET developers](../22-dotnet-framework/README.md).

## Get a SQL Server

The exercises need a real SQL Server. Without one the tests are **skipped** (yellow) with a
message, they do not fail. You only do this once.

### Option A (Windows, recommended): LocalDB

LocalDB is the real SQL Server engine in a small developer package. It starts by itself when you
connect and signs you in with your Windows account, so there is no password and nothing to
configure.

1. Check whether you already have it. It comes with Visual Studio (workloads "ASP.NET and web
   development" and "Data storage and processing"). In a terminal:
   ```powershell
   sqllocaldb info
   ```
   If that prints `MSSQLLocalDB`, you are done. Go to "Check the connection".
2. Otherwise install it. Download **SQL Server Express** from
   [microsoft.com/sql-server/sql-server-downloads](https://www.microsoft.com/sql-server/sql-server-downloads)
   and start the installer. Choose **Download Media**, select **LocalDB**, and run the small
   `SqlLocalDB.msi` it downloads. If your version of the installer has no LocalDB choice there,
   choose **Custom** instead and tick **LocalDB** on the feature selection page.
3. Open a **new** terminal and run `sqllocaldb info` again.

The course finds LocalDB by itself at `(localdb)\MSSQLLocalDB`. You do not set anything.

> The very first connection creates the instance and can take 10 to 30 seconds, sometimes long
> enough to time out. Run the tests a second time. `sqllocaldb start MSSQLLocalDB` warms it up.

### Option B: any other SQL Server

A SQL Server Express or Developer edition on your machine, a server at work that you are allowed
to use for practice, or a container. Tell the course where it is with the environment variable
`COURSE_SQLSERVER`: a connection string **without** a database.

```powershell
# PowerShell, for this terminal only. Windows sign-in:
$env:COURSE_SQLSERVER = "Server=localhost\SQLEXPRESS;Integrated Security=true;TrustServerCertificate=true"

# or a SQL login (put your own password in; never commit it):
$env:COURSE_SQLSERVER = "Server=localhost,1433;User Id=sa;Password=<your password>;TrustServerCertificate=true"
```

```bash
# macOS / Linux / Git Bash
export COURSE_SQLSERVER='Server=localhost,1433;User Id=sa;Password=<your password>;TrustServerCertificate=true'
```

Your login must be allowed to create a database. The course creates one database called
`CSharpCourse_M21`, and it never touches anything else on the server. Do not point this at a
production server all the same: a course has no business there.

### Check the connection

```bash
make test M=21 EX=1          # Windows: .\course test 21 1
```

Three tests run for exercise 1. Before you have written any code, two fail with
`NotImplementedException` and one is either **skipped** (no server found, the message says why) or
also fails with `NotImplementedException` (server found: you are ready).

### Look inside the database (optional, and worth it)

Seeing the rows change while you work helps a lot. Any of these connect to
`(localdb)\MSSQLLocalDB` with Windows authentication:

- **VS Code:** the "SQL Server (mssql)" extension.
- **SQL Server Management Studio (SSMS):** the classic free tool, Windows only.
- **Visual Studio:** View, SQL Server Object Explorer.

## The short version, for experienced developers

- `Microsoft.Data.SqlClient` (not the old `System.Data.SqlClient`). `await using` connection,
  command and reader. Pooling is per distinct connection string.
- Always parameters, with an explicit type and size for strings (`SqlDbType.NVarChar, 50`), so
  that the query plan is reused and indexes on `varchar` columns stay usable.
- `ExecuteReaderAsync` for rows, `ExecuteScalarAsync` for one value, `ExecuteNonQueryAsync` for
  the affected row count. `OUTPUT INSERTED.Id` returns generated values in the same statement.
- `BeginTransactionAsync`, pass the transaction to every command, `CommitAsync`. Dispose without
  commit rolls back.
- Dapper: `QueryAsync<T>`, `QuerySingleOrDefaultAsync<T>`, `ExecuteAsync`, `IN @ids` expansion.
- EF Core: LINQ first. `FromSql($"...")` for entities (composable), `Database.SqlQuery<T>($"...")`
  for other shapes, `Database.ExecuteSqlAsync($"...")` for statements. The interpolated holes
  become parameters. `FromSqlRaw` with string concatenation is the injection foot-gun.

## Node / TypeScript → .NET

| You know | In .NET | Notes |
| --- | --- | --- |
| `mssql` / `tedious` | `Microsoft.Data.SqlClient` | The driver. `request.input('id', sql.Int, 7)` is `command.Parameters.Add("@id", SqlDbType.Int).Value = 7` |
| `new sql.ConnectionPool(config)` | nothing to write | Pooling is automatic, keyed by connection string |
| Knex `.raw()` / `sql` tagged templates | Dapper | SQL in, typed objects out |
| Prisma / TypeORM | EF Core | See module 10 |
| `prisma.$queryRaw` with a tagged template | `FromSql($"...")`, `Database.SqlQuery<T>($"...")` | Same trick: the template holes become parameters |
| `prisma.$executeRaw` | `Database.ExecuteSqlAsync($"...")` | Returns rows affected |
| `prisma.$transaction([...])` | `BeginTransactionAsync` / `CommitAsync` | |

## Which one do I use?

```mermaid
flowchart TD
    Q1{"Ordinary create, read,<br/>update, delete on entities?"} -- yes --> EF["EF Core with LINQ"]
    Q1 -- no --> Q2{"Does the app already<br/>use EF Core?"}
    Q2 -- yes --> Q3{"Result is an entity?"}
    Q3 -- yes --> FS["FromSql, then LINQ on top"]
    Q3 -- no --> SQ["Database.SqlQuery&lt;T&gt;<br/>or ExecuteSqlAsync"]
    Q2 -- no --> Q4{"Thousands of rows to insert,<br/>or streaming a huge result?"}
    Q4 -- yes --> ADO["ADO.NET<br/>SqlBulkCopy, SqlDataReader"]
    Q4 -- no --> DAP["Dapper"]
```

Many real code bases use two of them side by side: EF Core for the everyday work, and Dapper or
raw SQL for reports and hot paths. That is normal, not a smell.

## How C# types and SQL Server types line up

| SQL Server | C# | Watch out |
| --- | --- | --- |
| `int`, `bigint` | `int`, `long` | `COUNT(*)` is `int`, `COUNT_BIG(*)` is `long` |
| `nvarchar(n)` | `string` | Unicode. Write literals as `N'text'` |
| `varchar(n)` | `string` | Not Unicode. Sending an `nvarchar` parameter against it can disable an index |
| `decimal(18,2)` | `decimal` | Money. Never `float` |
| `bit` | `bool` | |
| `datetime2` | `DateTime` | Prefer it over the old `datetime` |
| `datetimeoffset` | `DateTimeOffset` | Keeps the offset from UTC |
| `uniqueidentifier` | `Guid` | |
| `varbinary(max)` | `byte[]` | |
| `rowversion` | `byte[]` | Changes on every update: the concurrency token of module 10 |
| any column that allows `NULL` | a nullable type (`int?`, `string?`) | ADO.NET hands you `DBNull.Value` |

## Run it

```bash
make examples M=21     # Windows: .\course examples 21    the guided tour in Examples/
make test M=21         # Windows: .\course test 21        your exercises
make solutions M=21    # Windows: .\course solutions 21  the reference solutions
```

`Examples/SqlServerTour.cs` does the same small jobs in all three styles. Its first class needs no
server at all: it prints the T-SQL that EF Core would send.

Every test first drops and recreates the four tables and puts the same rows back, so each test
starts from the same data and the ids are always the same.

## Exercises, step by step

Part A (exercises 1 to 6) is in `Exercises/AdoNetQueries.cs`, part B (exercise 7) in
`Exercises/DapperQueries.cs`, part C (exercises 8 and 9) in `Exercises/EfQueries.cs`. The records
in `Exercises/Models.cs` and the EF model at the top of `EfQueries.cs` are given.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · Connect: `BuildConnectionString` and `GetDatabaseNameAsync`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

First build a connection string from its parts, then use it: open a connection and ask the server which database you are in. The first half needs no server, so you can start even before your SQL Server works.

**New ideas you will use**

- `SqlConnectionStringBuilder` has one property per setting and produces correctly escaped text from `.ConnectionString`.
- `IntegratedSecurity = true` means "sign in as the Windows user who runs the program". Otherwise you give `UserID` and `Password`.
- `await using var connection = new SqlConnection(cs);` then `await connection.OpenAsync(ct);`.
- `ExecuteScalarAsync` returns the first column of the first row as `object?`.

**A plan in plain words**

1. Create the builder and set `DataSource`, `InitialCatalog`, `Encrypt`, `TrustServerCertificate`, `ApplicationName` and `ConnectTimeout`.
2. If `user` is null set `IntegratedSecurity = true`. Otherwise set `UserID` and `Password`.
3. Return `builder.ConnectionString`.
4. For the second method: create and open the connection, create a `SqlCommand` with `SELECT DB_NAME();`, run `ExecuteScalarAsync`, cast the result to `string`.

<details>
<summary>Hint 1</summary>

An object initializer keeps it tidy: `new SqlConnectionStringBuilder { DataSource = server, InitialCatalog = database, ... }`.

</details>

<details>
<summary>Hint 2</summary>

`await using var command = new SqlCommand("SELECT DB_NAME();", connection);`

`return (string)(await command.ExecuteScalarAsync(ct))!;`

</details>

**Common mistakes**

- Gluing the string together yourself: `$"Server={server};Password={password}"`. A password that contains `;` or `=` then silently changes the meaning of the string. The second test uses exactly such a password.
- Forgetting `OpenAsync`. Creating a `SqlConnection` object does not connect; the error then says the connection is closed.
- `TrustServerCertificate = true` is for a developer machine only. In production the server has a real certificate and you leave this off.

**Check it:** `make test M=21 EX=1` &nbsp;·&nbsp; Windows: `.\course test 21 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Read rows: `FindProductsAsync`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

The bread and butter: send a `SELECT` with two values from the caller, and turn every row that comes back into a `Product`. One column can be `NULL`.

**New ideas you will use**

- `command.Parameters.Add("@category", SqlDbType.NVarChar, 50).Value = category;` sends a value next to the SQL.
- `await using var reader = await command.ExecuteReaderAsync(ct);` and `while (await reader.ReadAsync(ct))` walk over the rows.
- `reader.GetInt32(0)`, `GetString(1)`, `GetDecimal(3)`: typed access by column position, in the order of your `SELECT` list.
- `reader.IsDBNull(5)` asks "is this column NULL in this row?".

**A plan in plain words**

1. Write the SQL with `@category` and `@maxPrice` where the values go, and `ORDER BY Price`. List the six columns by name.
2. Open the connection, create the command, add the two parameters.
3. Run `ExecuteReaderAsync`. In the loop build one `Product` per row and add it to a list.
4. For `DiscontinuedAt`: if the column is NULL use `null`, otherwise `reader.GetDateTime(5)`.

<details>
<summary>Hint 1</summary>

A raw string literal keeps the SQL readable:

```csharp
const string sql = """
    SELECT Id, Name, Category, Price, Stock, DiscontinuedAt
    FROM dbo.Products
    WHERE Category = @category AND Price <= @maxPrice
    ORDER BY Price;
    """;
```

</details>

<details>
<summary>Hint 2</summary>

`reader.IsDBNull(5) ? null : reader.GetDateTime(5)`

</details>

**Common mistakes**

- Putting the value into the text: `$"... WHERE Category = '{category}'"`. The third test sends a category that contains SQL. With a parameter it is harmless text; glued in, it deletes a table.
- `SELECT *`. The column order can change when someone alters the table, and then `GetString(1)` reads the wrong column. Name the columns.
- Calling `reader.GetDateTime(5)` on a NULL column throws `SqlNullValueException`. Ask `IsDBNull` first.

**Check it:** `make test M=21 EX=2` &nbsp;·&nbsp; Windows: `.\course test 21 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · Write rows: `InsertProductAsync` and `SetPriceAsync`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Insert a row and get back the id that SQL Server generated for it, then update a row and report whether anything was changed.

**New ideas you will use**

- An `IDENTITY` column is numbered by the server. `INSERT ... OUTPUT INSERTED.Id VALUES (...)` hands the new number back as a one-value result.
- `ExecuteNonQueryAsync` runs a statement that returns no rows and gives you the number of rows it changed.

**A plan in plain words**

1. Insert: write the `INSERT` with four parameters and `OUTPUT INSERTED.Id` between the column list and `VALUES`.
2. Add the four parameters, run `ExecuteScalarAsync`, cast to `int`.
3. Update: `UPDATE dbo.Products SET Price = @price WHERE Id = @id;` with `ExecuteNonQueryAsync`.
4. Return `true` when exactly one row was affected.

<details>
<summary>Hint 1</summary>

```sql
INSERT INTO dbo.Products (Name, Category, Price, Stock)
OUTPUT INSERTED.Id
VALUES (@name, @category, @price, @stock);
```

</details>

<details>
<summary>Hint 2</summary>

`var rows = await command.ExecuteNonQueryAsync(ct); return rows == 1;`

</details>

**Common mistakes**

- Running a second query `SELECT MAX(Id)` to find the new id. Another user can insert between your two statements, and you get their id.
- An `UPDATE` without `WHERE`. It changes every row, and SQL Server does not ask "are you sure?".
- Treating "0 rows affected" as an error. It is an answer: no row matched.

**Check it:** `make test M=21 EX=3` &nbsp;·&nbsp; Windows: `.\course test 21 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · All or nothing: `PlaceOrderAsync`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Placing an order changes three tables: stock goes down, an order appears, an order line appears. If the program stops halfway, the shop has taken stock for an order that does not exist. A transaction makes the three changes one.

**New ideas you will use**

- `await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);`
- Every command must be told about it: `new SqlCommand(sql, connection, transaction)`.
- `await transaction.CommitAsync(ct);` makes everything permanent. Leaving the method without it (a `return` or an exception) rolls everything back.
- A condition in the `WHERE` of an `UPDATE` is a safe "check and change" in one step.

**A plan in plain words**

1. Open the connection and begin the transaction.
2. Take the stock: `UPDATE ... SET Stock = Stock - @quantity ... WHERE Id = @productId AND Stock >= @quantity AND DiscontinuedAt IS NULL`. Add `OUTPUT INSERTED.Price` so the same statement tells you the price.
3. If no row came back (`ExecuteScalarAsync` returned `null`), return `null`.
4. Insert the order with `OUTPUT INSERTED.Id` and keep the id.
5. Insert the order line with that id, the quantity and the price.
6. Commit, then return the order id.

<details>
<summary>Hint 1</summary>

The stock statement:

```sql
UPDATE dbo.Products
SET Stock = Stock - @quantity
OUTPUT INSERTED.Price
WHERE Id = @productId AND Stock >= @quantity AND DiscontinuedAt IS NULL;
```

</details>

<details>
<summary>Hint 2</summary>

`var price = await take.ExecuteScalarAsync(ct); if (price is null) return null;`

</details>

<details>
<summary>Hint 3</summary>

You do not need `try`/`catch` for the rollback. `await using` disposes the transaction when the method is left, and an uncommitted transaction is rolled back on dispose.

</details>

**Common mistakes**

- Reading the stock with a `SELECT`, checking it in C#, then writing it with an `UPDATE`. Two buyers can both read "1 left" and both buy it. Let the `UPDATE` check.
- Forgetting to pass the transaction to one command. SqlClient throws `InvalidOperationException` ("requires the command to have a transaction").
- Forgetting `CommitAsync`. Everything works, the method returns an id, and the database is unchanged.

**Check it:** `make test M=21 EX=4` &nbsp;·&nbsp; Windows: `.\course test 21 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · Call a stored procedure: `RestockAsync`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Many companies keep important logic in stored procedures. `dbo.RestockProduct` adds stock and reports the new amount through an **output parameter**. Read its few lines in `Support/SqlServerDb.cs` first.

**New ideas you will use**

- `command.CommandType = CommandType.StoredProcedure;` and the command text is only the procedure name.
- A parameter has a direction. `ParameterDirection.Output` means the server fills it in.
- You read an output parameter from `parameter.Value` after the command has run.

**A plan in plain words**

1. Create the command with the text `dbo.RestockProduct` and set the command type.
2. Add `@ProductId` and `@Quantity` as normal parameters.
3. Add `@NewStock` as `SqlDbType.Int`, keep it in a variable, and set its `Direction` to `Output`.
4. Run `ExecuteNonQueryAsync`.
5. If the value is `DBNull` return `null`, otherwise cast it to `int`.

<details>
<summary>Hint 1</summary>

```csharp
var newStock = command.Parameters.Add("@NewStock", SqlDbType.Int);
newStock.Direction = ParameterDirection.Output;
```

</details>

<details>
<summary>Hint 2</summary>

`return newStock.Value is DBNull ? null : (int)newStock.Value;`

</details>

**Common mistakes**

- Writing `EXEC dbo.RestockProduct ...` as text and wondering where the output value went. With `CommandType.StoredProcedure` SqlClient wires up the output parameter for you.
- Reading `newStock.Value` before the command ran, or checking it against C# `null`. A database NULL arrives as `DBNull.Value`.
- Parameter names must match the procedure: `@ProductId`, not `@id`.

**Check it:** `make test M=21 EX=5` &nbsp;·&nbsp; Windows: `.\course test 21 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · Thousands of rows at once: `BulkInsertProductsAsync`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

Inserting 2,000 products with 2,000 `INSERT` statements means 2,000 round trips. `SqlBulkCopy` streams all rows to the server in one go, the way import jobs do it.

**New ideas you will use**

- A `DataTable` is an in-memory table: you define columns, then add rows.
- `SqlBulkCopy` copies a `DataTable` (or a data reader) into a destination table.
- `ColumnMappings` says which source column goes into which destination column.

**A plan in plain words**

1. Create a `DataTable` with the columns `Name`, `Category`, `Price`, `Stock` and their types.
2. Add one row per product.
3. Open the connection, create a `SqlBulkCopy` for it, set `DestinationTableName = "dbo.Products"`.
4. Map each column by name, call `WriteToServerAsync(table, ct)`, return the row count.

<details>
<summary>Hint 1</summary>

`table.Columns.Add("Price", typeof(decimal));` and `table.Rows.Add(product.Name, product.Category, product.Price, product.Stock);`

</details>

<details>
<summary>Hint 2</summary>

```csharp
foreach (DataColumn column in table.Columns)
{
    bulk.ColumnMappings.Add(column.ColumnName, column.ColumnName);
}
```

</details>

**Common mistakes**

- No column mappings. Bulk copy then matches by **position**, so `Name` would be written into the `Id` column and the copy fails with a confusing type error.
- Using bulk copy for 5 rows. It shines from a few hundred rows up; below that a normal insert is simpler.
- Expecting the new ids back. Bulk copy does not return them.

**Check it:** `make test M=21 EX=6` &nbsp;·&nbsp; Windows: `.\course test 21 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

### Exercise 7 · Dapper: `GetCustomerTotalsAsync`, `GetProductsByIdsAsync`, `RaisePricesAsync`

![Animated explanation of exercise 7](media/ex7.gif)

<sub>Too fast? [Open the same clip as a video](media/ex7.mp4) that you can pause and step through.</sub>

The same kind of work as exercises 2 and 3, with Dapper doing the plumbing. You concentrate on the SQL, here a report with joins and grouping.

**New ideas you will use**

- `using Dapper;` adds methods to the connection: `QueryAsync<T>(sql, parameters)` for rows, `ExecuteAsync(sql, parameters)` for statements.
- Parameters are an anonymous object: `new { category, percent }` fills `@category` and `@percent`.
- Dapper matches result **column names** to the record: a column `Orders` fills `Orders`.
- `WHERE Id IN @ids` with a list is expanded by Dapper into one parameter per item.
- `LEFT JOIN` keeps rows from the left table even when nothing matches on the right.

**A plan in plain words**

1. Totals: start `FROM dbo.Customers`, `LEFT JOIN` the orders, `LEFT JOIN` the order lines.
2. `GROUP BY` the customer. Count the **distinct** order ids, sum `Quantity * UnitPrice`.
3. A customer without orders sums to `NULL`. Turn that into 0 with `COALESCE(..., 0)`.
4. Name the result columns `Name`, `Orders`, `Total` and order by name.
5. By ids: `WHERE Id IN @ids ORDER BY Id` and pass `new { ids }`.
6. Raise prices: one `UPDATE` with `ROUND(Price * (1 + @percent / 100), 2)`, run with `ExecuteAsync`, which returns the rows affected.

<details>
<summary>Hint 1</summary>

```sql
SELECT c.Name,
       COUNT(DISTINCT o.Id) AS Orders,
       COALESCE(SUM(l.Quantity * l.UnitPrice), 0) AS Total
FROM dbo.Customers AS c
LEFT JOIN dbo.Orders AS o ON o.CustomerId = c.Id
LEFT JOIN dbo.OrderLines AS l ON l.OrderId = o.Id
GROUP BY c.Id, c.Name
ORDER BY c.Name;
```

</details>

<details>
<summary>Hint 2</summary>

`var rows = await connection.QueryAsync<CustomerTotal>(sql); return rows.ToList();` You do not have to open the connection; Dapper does.

</details>

**Common mistakes**

- `COUNT(*)` or `COUNT(o.Id)` instead of `COUNT(DISTINCT o.Id)`. Ada has 2 orders but 3 order lines; after the join there are 3 rows for her.
- An inner `JOIN`. Grace has no orders and disappears from the result.
- Writing `IN (@ids)` with brackets. Dapper wants `IN @ids`.
- Dapper does not protect you from injection by magic. It is safe because you pass an object with values; building the SQL with `$"..."` is as dangerous as ever.

**Check it:** `make test M=21 EX=7` &nbsp;·&nbsp; Windows: `.\course test 21 7`

**Solution explained:** passed, or truly stuck? [Watch exercise 7 solved line by line](Solutions/README.md#exercise-7).

### Exercise 8 · EF Core, built-in methods: `GetCategoryStatsAsync` and `GetProductPageAsync`

![Animated explanation of exercise 8](media/ex8.gif)

<sub>Too fast? [Open the same clip as a video](media/ex8.mp4) that you can pause and step through.</sub>

Now no SQL text at all. You write LINQ, EF Core writes T-SQL. The skill is to shape the LINQ so that the **database** does the grouping and paging, exactly as in module 10, now against SQL Server.

**New ideas you will use**

- `GroupBy(p => p.Category)` followed by `Select` with `g.Count()`, `g.Average(...)`, `g.Sum(...)` becomes one `GROUP BY` statement.
- `Skip(n).Take(m)` becomes `OFFSET n ROWS FETCH NEXT m ROWS ONLY`. SQL Server requires an `ORDER BY` for that.
- `AsNoTracking()` tells EF not to remember the loaded objects. Right for read-only lists.

**A plan in plain words**

1. Stats: filter on `DiscontinuedAt == null`, group by category, order by the group key.
2. Project each group into a `CategoryStats` and finish with `ToListAsync(ct)`.
3. Page: `AsNoTracking`, order by name, skip `(page - 1) * pageSize`, take `pageSize`, `ToListAsync(ct)`.

<details>
<summary>Hint 1</summary>

`.GroupBy(p => p.Category).OrderBy(g => g.Key).Select(g => new CategoryStats(g.Key, g.Count(), g.Average(p => p.Price), g.Sum(p => p.Stock)))`

</details>

<details>
<summary>Hint 2</summary>

Run `make examples M=21` and read the output of `Skip_and_Take_become_OFFSET_and_FETCH` to see the SQL for paging.

</details>

**Common mistakes**

- Calling `ToListAsync()` first and grouping afterwards. It gives the right answer and loads the whole table into memory to do it.
- Paging without `OrderBy`. The rows have no guaranteed order, so pages can overlap or skip rows.
- Pages are 1-based here. `Skip(page * pageSize)` skips the first page.

**Check it:** `make test M=21 EX=8` &nbsp;·&nbsp; Windows: `.\course test 21 8`

**Solution explained:** passed, or truly stuck? [Watch exercise 8 solved line by line](Solutions/README.md#exercise-8).

### Exercise 9 · EF Core, raw SQL: `SearchProductsAsync`, `GetBigSpendersAsync`, `DiscontinueCategoryAsync`

![Animated explanation of exercise 9](media/ex9.gif)

<sub>Too fast? [Open the same clip as a video](media/ex9.mp4) that you can pause and step through.</sub>

Sometimes LINQ cannot say what you need: a special T-SQL feature, a hand-tuned query, a report. EF Core has three doors for your own SQL, and you use each one once.

**New ideas you will use**

- `db.Products.FromSql($"SELECT ... {value}")` runs your SQL and returns **entities**. You can keep adding LINQ (`Where`, `OrderBy`) and EF wraps your SQL in a sub-query.
- `db.Database.SqlQuery<T>($"...")` returns any type whose property names match the columns. No entity needed.
- `db.Database.ExecuteSqlAsync($"...")` runs a statement and returns the rows affected.
- In all three, every `{hole}` in the `$"..."` text becomes a **parameter**. It looks like string gluing and is not.

**A plan in plain words**

1. Search: build the pattern `%term%` in C#, then `FromSql($"SELECT * FROM dbo.Products WHERE Name LIKE {pattern}")`.
2. Add `.Where(p => p.DiscontinuedAt == null)`, `.OrderBy(p => p.Name)`, `.AsNoTracking()` and `ToListAsync(ct)`.
3. Big spenders: the join of exercise 7 with inner joins, `HAVING SUM(...) >= {minimum}`, `ORDER BY Total DESC`, through `SqlQuery<CustomerTotal>`.
4. Discontinue: one `UPDATE ... SET DiscontinuedAt = {at} WHERE Category = {category} AND DiscontinuedAt IS NULL` through `ExecuteSqlAsync`.

<details>
<summary>Hint 1</summary>

The pattern must be built outside the SQL: `var pattern = $"%{term}%";`. Inside the SQL text, `'%{term}%'` would put a parameter inside quotes, which does not work.

</details>

<details>
<summary>Hint 2</summary>

`return await db.Database.SqlQuery<CustomerTotal>($"""...""").ToListAsync(ct);` A raw string with `$"""` keeps multi-line SQL readable and still makes parameters.

</details>

<details>
<summary>Hint 3</summary>

`return await db.Database.ExecuteSqlAsync($"UPDATE dbo.Products SET DiscontinuedAt = {at} WHERE Category = {category} AND DiscontinuedAt IS NULL", ct);`

</details>

**Common mistakes**

- `FromSqlRaw("... LIKE '%" + term + "%'")`. That one really is string gluing, and the test with `' OR 1=1 --` shows why it must not be used with user input.
- Building the string first (`var sql = $"..."; db.Products.FromSql(sql)`) does not compile, on purpose: by then the values are already glued in. The `$"..."` must be written directly inside the call.
- `FromSql` must return **all** columns of the entity with the right names. `SELECT Id, Name FROM ...` fails when EF looks for `Price`.
- After `ExecuteSqlAsync`, entities you loaded earlier are stale. EF does not know your statement changed their rows.

**Check it:** `make test M=21 EX=9` &nbsp;·&nbsp; Windows: `.\course test 21 9`

**Solution explained:** passed, or truly stuck? [Watch exercise 9 solved line by line](Solutions/README.md#exercise-9).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- **Connection strings are secrets and configuration.** They live in user secrets, environment
  variables or a vault (module 05 and 19), never in source code. Prefer Windows sign-in or a
  managed identity, so that there is no password to leak at all.
- **One connection per unit of work, opened late, disposed early.** Never keep a `SqlConnection`
  in a static field or share it between requests: it is not thread-safe, and the pool already
  makes opening cheap.
- **Pool exhaustion** ("Timeout expired... obtaining a connection from the pool") almost always
  means a connection or reader was not disposed, or async code was blocked with `.Result`.
- **Type your string parameters.** `Parameters.AddWithValue("@name", text)` sends `nvarchar` with
  the length of this particular value. Against a `varchar` column SQL Server may convert the
  whole column and ignore its index, and every length gets its own cached plan.
- **Keep transactions short.** They hold locks. Never wait for a user or call another service
  inside one. For "read, then decide, then write", learn the isolation levels and `rowversion`
  (optimistic concurrency, module 10).
- **Transient errors are normal** in the cloud: failovers, throttling. EF Core has
  `EnableRetryOnFailure()`; SqlClient has configurable retry logic. A retry must wrap the whole
  transaction, not one statement.
- **Read the SQL that EF generates** (`ToQueryString()`, logging) and the execution plan for slow
  queries. Most slow EF queries are an N+1 or a missing index, not EF itself.
- **`SqlException.Number`** tells you what happened: 2601 and 2627 duplicate key, 547 constraint
  violation, 1205 deadlock victim (safe to retry), -2 timeout.
- **Stored procedures are neither good nor evil.** They are a deployment and ownership choice. If
  the company uses them, call them properly, as in exercise 5, and keep them in source control.
- **Schema changes go through migrations or reviewed scripts**, not through someone typing in
  SSMS. The drop-and-recreate in this module is for tests only.
- **Integration tests against the real engine** catch what SQLite cannot: T-SQL syntax,
  collations, `decimal` precision, locking. At work, Testcontainers starts a throwaway SQL Server
  per test run.
