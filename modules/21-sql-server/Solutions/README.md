# Solutions explained · 21 · SQL Server

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### BuildConnectionString

*Traced twice: with no user, and with user "course" and password "p;ss=w'ord"*

![Line-by-line walkthrough of BuildConnectionString](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
public static string BuildConnectionString(string server, string database, string? user = null,
    string? password = null)
{
    var builder = new SqlConnectionStringBuilder
    {
        DataSource = server,
        InitialCatalog = database,
        Encrypt = true,
        TrustServerCertificate = true,
        ApplicationName = "CSharpCourse",
        ConnectTimeout = 5,
    };

    if (user is null)
    {
        builder.IntegratedSecurity = true;
    }
    else
    {
        builder.UserID = user;
        builder.Password = password;
    }

    return builder.ConnectionString;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | The builder is an object with one property per setting. No text yet. | `builder: empty` |
| 6 | Where is the server? On LocalDB this is (localdb)\MSSQLLocalDB. | `Data Source = (localdb)\MSSQLLocalDB` |
| 7 | Which database on that server. 'Initial Catalog' is the old name for 'Database'. | `Initial Catalog = Shop` |
| 8–9 | Encrypt the traffic. A developer machine has no real certificate, so accept the one it has. | `Encrypt = True`<br>`Trust Server Certificate = True` |
| 10–11 | The name shows up in the server's monitoring. Give up connecting after 5 seconds. | `Application Name = CSharpCourse`<br>`Connect Timeout = 5` |
| 14 | No user given? Then sign in as the Windows account that runs the program. | `user = null` |
| 16 | No password anywhere. This is the preferred way inside a company network. | `Integrated Security = True` |
| 20–21 | Second call: a SQL login. The builder stores the password exactly as given. | `User ID = course`<br>`Password = p;ss=w'ord` |
| 24 | Only now is the text produced, with awkward values quoted correctly. | `...;Password="p;ss=w'ord";...` |

**Why it is written this way**

- A connection string is a list of `key=value` pairs separated by `;`. A value that itself contains `;`, `=` or a quote must be escaped. The builder knows the rules; hand-written string gluing gets them wrong the day someone picks such a password.
- The builder also validates: a misspelled key is a compile error on a property instead of a runtime surprise.
- `TrustServerCertificate = true` belongs to development only. In production the server presents a real certificate and you want the check.
- In an application the finished string comes from configuration (module 05), not from code. The builder is still useful to change one part of it, as the test fixture of this module does to switch the database.

### GetDatabaseNameAsync

*The smallest possible round trip: open, ask for one value, close*

![Line-by-line walkthrough of GetDatabaseNameAsync](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
public static async Task<string> GetDatabaseNameAsync(string connectionString,
    CancellationToken ct = default)
{
    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync(ct);

    await using var command = new SqlCommand("SELECT DB_NAME();", connection);
    var name = await command.ExecuteScalarAsync(ct);
    return (string)name!;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Creating the object does not connect. It only remembers the connection string. | `connection: closed` |
| 5 | Now a connection is taken from the pool, or a new one is made (sign-in happens here). | `connection: open` |
| 7 | A command is SQL text plus the connection to run it on. | `SELECT DB_NAME();` |
| 8 | Run it and take the first column of the first row. The type is object. | `name = "CSharpCourse_M21" (object)` |
| 9 | Cast to the type you know it is. The ! says: this is not null. | `returns "CSharpCourse_M21"` |
| 10 | End of the method: 'await using' disposes the command and gives the connection back to the pool. | `connection: back in the pool` |

**Why it is written this way**

- `await using` guarantees the connection is returned even when an exception is thrown. A connection that is never disposed is lost to the pool, and after 100 of those the application stops with a timeout.
- `ExecuteScalarAsync` fits a query with exactly one value. It returns `object?`: `null` when there is no row at all, `DBNull.Value` when the value is a database NULL.
- Every database call is `async` with a `CancellationToken`. The thread is free while the server works, and a request that was abandoned can stop its query.

## Exercise 2

### FindProductsAsync

*Traced with category = "Books", maxPrice = 1000*

![Line-by-line walkthrough of FindProductsAsync](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public static async Task<List<Product>> FindProductsAsync(string connectionString, string category,
    decimal maxPrice, CancellationToken ct = default)
{
    const string sql = """
        SELECT Id, Name, Category, Price, Stock, DiscontinuedAt
        FROM dbo.Products
        WHERE Category = @category AND Price <= @maxPrice
        ORDER BY Price;
        """;

    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync(ct);

    await using var command = new SqlCommand(sql, connection);
    command.Parameters.Add("@category", SqlDbType.NVarChar, 50).Value = category;
    command.Parameters.Add("@maxPrice", SqlDbType.Decimal).Value = maxPrice;

    var products = new List<Product>();
    await using var reader = await command.ExecuteReaderAsync(ct);
    while (await reader.ReadAsync(ct))
    {
        products.Add(new Product(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetDecimal(3),
            reader.GetInt32(4),
            reader.IsDBNull(5) ? null : reader.GetDateTime(5)));
    }

    return products;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4–8 | The SQL is a constant. @category and @maxPrice are placeholders, not values. | `sql never changes` |
| 11–12 | Open a connection. | `connection: open` |
| 14 | The command holds the text. The values are still missing. |  |
| 15 | A parameter: name, SQL type, maximum size, and the value. Sent separately from the text. | `@category nvarchar(50) = "Books"` |
| 16 | The second parameter. | `@maxPrice decimal = 1000` |
| 19 | Send it. The server answers with a stream of rows; the reader stands before the first. | `reader: before row 1` |
| 20 | ReadAsync moves to the next row. It returns false when there are no more. | `row 1: 5, Old Manual, Books, 5.00, 0, 2025-06-01` |
| 23–27 | Read each column by position, with the type it has in the database. | `Id = 5`<br>`Name = Old Manual`<br>`Price = 5.00`<br>`Stock = 0` |
| 28 | Column 5 may be NULL. Here it holds a date. | `DiscontinuedAt = 2025-06-01` |
| 20 | Next row. | `row 2: 4, Ebook, Books, 15.00, 1000, NULL` |
| 28 | This time the column IS NULL, so the product gets a C# null. | `DiscontinuedAt = null` |
| 20 | No third row: ReadAsync returns false and the loop ends. | `products: 2 items` |
| 31 | Cheapest first, because the database sorted them. | `[Old Manual, Ebook]` |

**Why it is written this way**

- The values never touch the SQL text. Whatever the caller passes as `category`, including `' OR 1=1; DROP TABLE ...`, the server compares it with the column as a piece of text and nothing more.
- `Parameters.Add(name, type, size)` instead of `AddWithValue`: with an explicit type and size the server sees the identical query every time and reuses its plan, and no implicit conversion can switch off an index.
- Columns are listed by name in the `SELECT`, so the positions 0 to 5 are fixed by this method and not by the table definition.
- The reader streams. Only one row is in memory at a time; the list is what keeps them. For a million rows you would process each row inside the loop instead of collecting them.
- Sorting is done by `ORDER BY`, not in C#. The database can use an index for it.

## Exercise 3

### InsertProductAsync

*Traced with a new product: Webcam, Hardware, 59.90, stock 7*

![Line-by-line walkthrough of InsertProductAsync](../media/sol3a.gif)

<sub>[Open as a video](../media/sol3a.mp4) to pause on any step.</sub>

```csharp
public static async Task<int> InsertProductAsync(string connectionString, NewProduct product,
    CancellationToken ct = default)
{
    const string sql = """
        INSERT INTO dbo.Products (Name, Category, Price, Stock)
        OUTPUT INSERTED.Id
        VALUES (@name, @category, @price, @stock);
        """;

    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync(ct);

    await using var command = new SqlCommand(sql, connection);
    command.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = product.Name;
    command.Parameters.Add("@category", SqlDbType.NVarChar, 50).Value = product.Category;
    command.Parameters.Add("@price", SqlDbType.Decimal).Value = product.Price;
    command.Parameters.Add("@stock", SqlDbType.Int).Value = product.Stock;

    return (int)(await command.ExecuteScalarAsync(ct))!;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | The column list leaves out Id. The server numbers the row itself. |  |
| 6 | OUTPUT makes the INSERT return a value from the row it just wrote. | `result: one row, one column` |
| 7 | Four placeholders for the four values. |  |
| 10–13 | Open a connection and create the command. | `connection: open` |
| 14–17 | One parameter per placeholder, each with its SQL type. | `@name = Webcam`<br>`@category = Hardware`<br>`@price = 59.90`<br>`@stock = 7` |
| 19 | Run it. The one value that comes back is the new Id. | `returns 6` |

**Why it is written this way**

- `OUTPUT INSERTED.Id` returns the generated id in the same statement that created it. There is no gap in which another user's insert could be confused with yours.
- `SCOPE_IDENTITY()` in a second statement is the older way and also correct. `SELECT MAX(Id)` and `@@IDENTITY` are the classic bugs.
- `OUTPUT` can return any column of the new row, for example a default date the server filled in, and it works for many rows at once.

### SetPriceAsync

*Traced with productId = 2, price = 27.00, then with productId = 999*

![Line-by-line walkthrough of SetPriceAsync](../media/sol3b.gif)

<sub>[Open as a video](../media/sol3b.mp4) to pause on any step.</sub>

```csharp
public static async Task<bool> SetPriceAsync(string connectionString, int productId, decimal price,
    CancellationToken ct = default)
{
    const string sql = "UPDATE dbo.Products SET Price = @price WHERE Id = @id;";

    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync(ct);

    await using var command = new SqlCommand(sql, connection);
    command.Parameters.Add("@price", SqlDbType.Decimal).Value = price;
    command.Parameters.Add("@id", SqlDbType.Int).Value = productId;

    var rows = await command.ExecuteNonQueryAsync(ct);
    return rows == 1;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | An UPDATE with a WHERE. Without the WHERE it would change every product. |  |
| 6–9 | Connection and command, as always. | `connection: open` |
| 10–11 | The two values travel as parameters. | `@price = 27.00`<br>`@id = 2` |
| 13 | No rows come back from an UPDATE. The answer is how many rows it changed. | `rows = 1` |
| 14 | Exactly one row changed: the product exists and has its new price. | `returns true` |
| 13 | Second call with id 999: the WHERE matches nothing. That is not an error. | `rows = 0` |
| 14 | Zero rows: tell the caller that nothing was changed. | `returns false` |

**Why it is written this way**

- The row count is free information. Using it avoids a separate "does this product exist?" query, and avoids the gap between that check and the update.
- Returning `bool` lets the caller decide what "not found" means. In a web API that is usually a 404.
- `rows == 1` and not `rows > 0`: `Id` is the primary key, so more than one would mean something is badly wrong.

## Exercise 4

### PlaceOrderAsync, part 1: take the stock

*Traced with customerId = 2, productId = 3 (Monitor, stock 3), quantity = 2*

![Line-by-line walkthrough of PlaceOrderAsync, part 1: take the stock](../media/sol4a.gif)

<sub>[Open as a video](../media/sol4a.mp4) to pause on any step.</sub>

```csharp
public static async Task<int?> PlaceOrderAsync(string connectionString, int customerId,
    int productId, int quantity, CancellationToken ct = default)
{
    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync(ct);
    await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);

    await using var take = new SqlCommand("""
        UPDATE dbo.Products
        SET Stock = Stock - @quantity
        OUTPUT INSERTED.Price
        WHERE Id = @productId AND Stock >= @quantity AND DiscontinuedAt IS NULL;
        """, connection, transaction);
    take.Parameters.Add("@quantity", SqlDbType.Int).Value = quantity;
    take.Parameters.Add("@productId", SqlDbType.Int).Value = productId;
    var price = await take.ExecuteScalarAsync(ct);
    if (price is null) return null;   // not enough stock: leaving the method rolls back
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4–5 | A transaction lives on ONE connection, so open that first. | `connection: open` |
| 6 | From here on, changes are provisional until the commit. | `transaction: open` |
| 13 | The command is told which transaction it belongs to. |  |
| 10 | Take the pieces off the shelf... | `Stock 3 -> 1` |
| 12 | ...but only if enough are there and the product is still sold. Check and change are ONE step. | `3 >= 2: the row matches` |
| 11 | And hand back the price of that row, saving a second query. | `result: 329.99` |
| 14–15 | The values, as parameters. | `@quantity = 2`<br>`@productId = 3` |
| 16 | One value if a row was changed. null if the WHERE matched nothing. | `price = 329.99` |
| 17 | With quantity = 4 no row would match: return null. Leaving without commit rolls back. | `price is not null: go on` |

**Why it is written this way**

- "Read the stock, compare in C#, then write" has a gap between read and write in which another buyer can take the last piece. Putting the condition in the `WHERE` makes the database do both under one lock.
- "Not enough stock" is an expected outcome, so it is reported with `null` and not with an exception.
- There is no `try`/`catch` with `Rollback`. `await using` disposes the transaction on every way out of the method, and disposing an uncommitted transaction rolls it back.

### PlaceOrderAsync, part 2: order, line, commit

*Continues: price = 329.99, the stock is already (provisionally) 1*

![Line-by-line walkthrough of PlaceOrderAsync, part 2: order, line, commit](../media/sol4b.gif)

<sub>[Open as a video](../media/sol4b.mp4) to pause on any step.</sub>

```csharp
await using var order = new SqlCommand("""
    INSERT INTO dbo.Orders (CustomerId, PlacedAt)
    OUTPUT INSERTED.Id
    VALUES (@customerId, SYSUTCDATETIME());
    """, connection, transaction);
order.Parameters.Add("@customerId", SqlDbType.Int).Value = customerId;
var orderId = (int)(await order.ExecuteScalarAsync(ct))!;

await using var line = new SqlCommand("""
    INSERT INTO dbo.OrderLines (OrderId, ProductId, Quantity, UnitPrice)
    VALUES (@orderId, @productId, @quantity, @unitPrice);
    """, connection, transaction);
line.Parameters.Add("@orderId", SqlDbType.Int).Value = orderId;
line.Parameters.Add("@productId", SqlDbType.Int).Value = productId;
line.Parameters.Add("@quantity", SqlDbType.Int).Value = quantity;
line.Parameters.Add("@unitPrice", SqlDbType.Decimal).Value = (decimal)price;
await line.ExecuteNonQueryAsync(ct);

await transaction.CommitAsync(ct);
return orderId;
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1–5 | Second statement, same connection, same transaction. | `transaction: open` |
| 3 | Insert the order and get its new id back, as in exercise 3. |  |
| 6 | If this customer does not exist, the foreign key makes the INSERT throw. | `@customerId = 2` |
| 7 | The exception would leave the method: no commit, the stock goes back to 3. | `orderId = 4` |
| 9–12 | Third statement: the order line. |  |
| 13–16 | It uses the id from statement 2 and the price from statement 1. | `@orderId = 4`<br>`@productId = 3`<br>`@quantity = 2`<br>`@unitPrice = 329.99` |
| 17 | Written, still provisional. Other connections do not see any of it yet. | `3 changes pending` |
| 19 | Commit: all three changes become permanent together. | `transaction: committed` |
| 20 | Only now is it safe to tell the caller about the order. | `returns 4` |

**Why it is written this way**

- The price is copied into the order line. An order must keep the price the customer saw, even when the product's price changes tomorrow.
- Every command gets the transaction in its constructor. SqlClient refuses to run a command without it on a connection that has an open transaction, which protects you from silently doing work outside it.
- `CommitAsync` is the last thing before `return`. Anything that fails before it leaves the database exactly as it was.
- Nothing slow happens inside: no HTTP call, no waiting for input. The row of the product is locked until the commit, and other buyers of that product wait.
- With EF Core the same guarantee comes from a single `SaveChangesAsync`, which wraps all its statements in one transaction.

## Exercise 5

### RestockAsync

*Traced with productId = 3 (stock 3), quantity = 5*

![Line-by-line walkthrough of RestockAsync](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public static async Task<int?> RestockAsync(string connectionString, int productId, int quantity,
    CancellationToken ct = default)
{
    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync(ct);

    await using var command = new SqlCommand("dbo.RestockProduct", connection)
    {
        CommandType = CommandType.StoredProcedure,
    };
    command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
    command.Parameters.Add("@Quantity", SqlDbType.Int).Value = quantity;
    var newStock = command.Parameters.Add("@NewStock", SqlDbType.Int);
    newStock.Direction = ParameterDirection.Output;

    await command.ExecuteNonQueryAsync(ct);
    return newStock.Value is DBNull ? null : (int)newStock.Value;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4–5 | Open a connection. | `connection: open` |
| 7 | The command text is only the NAME of the procedure. |  |
| 9 | This tells SqlClient to call it as a procedure instead of running it as SQL text. | `CommandType = StoredProcedure` |
| 11–12 | Input parameters. The names must match the procedure's definition. | `@ProductId = 3`<br>`@Quantity = 5` |
| 13 | A third parameter without a value... | `@NewStock = (nothing yet)` |
| 14 | ...marked as OUTPUT: the procedure will write into it. | `direction: Output` |
| 16 | Call the procedure. Inside the database it updates the row and sets @NewStock. | `Stock 3 -> 8` |
| 17 | After the call the parameter holds the answer. For an unknown product it is DBNull. | `newStock.Value = 8`<br>`returns 8` |

**Why it is written this way**

- With `CommandType.StoredProcedure`, parameters are matched by name and output parameters are wired up for you. Writing `EXEC dbo.RestockProduct @ProductId, ...` as text works too, but then you must declare the output yourself.
- A database NULL arrives as `DBNull.Value`, never as C# `null`. `is DBNull` is the explicit test for it.
- Procedures can answer in three ways: result rows (read them with a reader), output parameters (as here), and a return code (a parameter with `ParameterDirection.ReturnValue`). You will meet all three in older systems.
- Dapper can do the same with `DynamicParameters`, and EF Core with `ExecuteSqlAsync` and a `SqlParameter`. The mechanism underneath is the one shown here.

## Exercise 6

### BulkInsertProductsAsync

*Traced with 2000 new products*

![Line-by-line walkthrough of BulkInsertProductsAsync](../media/sol6.gif)

<sub>[Open as a video](../media/sol6.mp4) to pause on any step.</sub>

```csharp
public static async Task<int> BulkInsertProductsAsync(string connectionString,
    IEnumerable<NewProduct> products, CancellationToken ct = default)
{
    var table = new DataTable();
    table.Columns.Add("Name", typeof(string));
    table.Columns.Add("Category", typeof(string));
    table.Columns.Add("Price", typeof(decimal));
    table.Columns.Add("Stock", typeof(int));
    foreach (var product in products)
    {
        table.Rows.Add(product.Name, product.Category, product.Price, product.Stock);
    }

    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync(ct);

    using var bulk = new SqlBulkCopy(connection) { DestinationTableName = "dbo.Products" };
    foreach (DataColumn column in table.Columns)
    {
        bulk.ColumnMappings.Add(column.ColumnName, column.ColumnName);
    }

    await bulk.WriteToServerAsync(table, ct);
    return table.Rows.Count;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | An empty table in memory. | `table: 0 columns, 0 rows` |
| 5–8 | Give it the four columns to be written, with their .NET types. | `columns: Name, Category, Price, Stock` |
| 9–11 | One row per product. Still nothing has been sent anywhere. | `table: 2000 rows` |
| 14–15 | Now open the connection, as late as possible. | `connection: open` |
| 17 | The bulk copier and its target table. | `destination: dbo.Products` |
| 18–20 | Map every source column to the table column with the same name. | `Name -> Name`<br>`Category -> Category`<br>`Price -> Price`<br>`Stock -> Stock` |
| 23 | All rows are streamed to the server in one operation. | `2000 rows written, 1 round trip` |
| 24 | The number of rows sent. | `returns 2000` |

**Why it is written this way**

- 2000 separate `INSERT` statements are 2000 network round trips and 2000 log writes. Bulk copy uses the same fast path as SQL Server's own import tools.
- Without column mappings, bulk copy matches by position: the first source column would go into `Id`. Mapping by name makes it independent of the column order of the table, and lets the server fill `Id` and `DiscontinuedAt` itself.
- The `DataTable` is built before the connection is opened, so the connection is held only for the actual copy.
- For really large imports, pass an `IDataReader` instead of a `DataTable` so the rows are streamed and never all in memory, and set `BatchSize`.
- `SqlBulkCopy` only has a synchronous `Dispose`, which is why this line says `using` and not `await using`.

## Exercise 7

### GetCustomerTotalsAsync

*Traced with the seed data: Ada (2 orders, 3 lines), Grace (none), Linus (1 order)*

![Line-by-line walkthrough of GetCustomerTotalsAsync](../media/sol7a.gif)

<sub>[Open as a video](../media/sol7a.mp4) to pause on any step.</sub>

```csharp
public static async Task<List<CustomerTotal>> GetCustomerTotalsAsync(string connectionString)
{
    const string sql = """
        SELECT c.Name,
               COUNT(DISTINCT o.Id) AS Orders,
               COALESCE(SUM(l.Quantity * l.UnitPrice), 0) AS Total
        FROM dbo.Customers AS c
        LEFT JOIN dbo.Orders AS o ON o.CustomerId = c.Id
        LEFT JOIN dbo.OrderLines AS l ON l.OrderId = o.Id
        GROUP BY c.Id, c.Name
        ORDER BY c.Name;
        """;

    await using var connection = new SqlConnection(connectionString);
    var rows = await connection.QueryAsync<CustomerTotal>(sql);
    return rows.ToList();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 7 | Start from the customers: every one of them must appear in the result. | `Ada, Grace, Linus` |
| 8 | Attach the orders. LEFT keeps Grace, with empty order columns. | `Ada #1, Ada #2, Grace -, Linus #3` |
| 9 | Attach the lines. Ada's order #1 has two lines, so it is now there twice. | `5 rows: Ada x3, Grace x1, Linus x1` |
| 10 | Fold the rows back into one per customer. | `3 groups` |
| 5 | Count different order ids. Ada: #1, #1, #2 is 2. Grace: only NULL, which is not counted. | `Ada 2, Grace 0, Linus 1` |
| 6 | Add up quantity times price. Grace's sum over nothing is NULL; COALESCE turns it into 0. | `Ada 166.00, Grace 0, Linus 329.99` |
| 11 | Sorted by the database. |  |
| 14 | A connection, not opened. Dapper opens it for the query and closes it again. | `connection: closed` |
| 15 | Dapper runs the SQL and builds one CustomerTotal per row, matching columns by name. | `Name, Orders, Total -> CustomerTotal` |
| 16 | QueryAsync gives an IEnumerable; the method promises a List. | `[Ada 2 166.00, Grace 0 0, Linus 1 329.99]` |

**Why it is written this way**

- The whole report is one statement. The alternative, loading customers and then querying orders for each, is the N+1 problem of module 10.
- `COUNT(DISTINCT o.Id)` because the join to the lines repeats each order once per line. `COUNT(*)` would give Ada 3 and Grace 1.
- The column aliases `Orders` and `Total` are chosen to equal the property names of the record. That is the entire mapping configuration.
- Grouping by `c.Id` as well as `c.Name` keeps two customers who happen to share a name apart.
- The SQL is a `const`. Nothing is ever concatenated into it.

### GetProductsByIdsAsync

*Traced with ids = [4, 1, 999, 5]*

![Line-by-line walkthrough of GetProductsByIdsAsync](../media/sol7b.gif)

<sub>[Open as a video](../media/sol7b.mp4) to pause on any step.</sub>

```csharp
public static async Task<List<Product>> GetProductsByIdsAsync(string connectionString,
    IReadOnlyCollection<int> ids)
{
    const string sql = """
        SELECT Id, Name, Category, Price, Stock, DiscontinuedAt
        FROM dbo.Products
        WHERE Id IN @ids
        ORDER BY Id;
        """;

    await using var connection = new SqlConnection(connectionString);
    var rows = await connection.QueryAsync<Product>(sql, new { ids });
    return rows.ToList();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 7 | Not valid T-SQL as it stands: a parameter cannot be a list. This is a Dapper feature. |  |
| 11 | The connection. Dapper will open it. |  |
| 12 | An anonymous object: its property 'ids' fills the placeholder @ids. | `ids = [4, 1, 999, 5]` |
| 12 | Dapper rewrites the SQL to one parameter per item before sending it. | `WHERE Id IN (@ids1, @ids2, @ids3, @ids4)` |
| 12 | Each row becomes a Product through its constructor. NULL becomes null by itself. | `rows: 1, 4, 5` |
| 13 | 999 matched nothing and is simply absent. The order comes from ORDER BY, not from the input. | `[Keyboard, Ebook, Old Manual]` |

**Why it is written this way**

- Each id is still a real parameter. Building `IN (4, 1, 999, 5)` by joining the numbers into the string would work for integers and be an injection hole for strings; the habit is what counts.
- Compare with exercise 2: the reader loop, the `GetInt32(0)` calls and the `IsDBNull` check are gone. Dapper generates that code once per query shape and caches it.
- For thousands of ids an `IN` list is the wrong tool (SQL Server allows at most 2100 parameters). Then you pass a table-valued parameter or join against a temporary table.

### RaisePricesAsync

*Traced with category = "Books", percent = 10*

![Line-by-line walkthrough of RaisePricesAsync](../media/sol7c.gif)

<sub>[Open as a video](../media/sol7c.mp4) to pause on any step.</sub>

```csharp
public static async Task<int> RaisePricesAsync(string connectionString, string category,
    decimal percent)
{
    const string sql = """
        UPDATE dbo.Products
        SET Price = ROUND(Price * (1 + @percent / 100), 2)
        WHERE Category = @category AND DiscontinuedAt IS NULL;
        """;

    await using var connection = new SqlConnection(connectionString);
    return await connection.ExecuteAsync(sql, new { category, percent });
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 6 | The new price is calculated by the database from the old one. | `15.00 * (1 + 10 / 100) = 16.50` |
| 7 | Only this category, and only products still on sale. | `Ebook matches, Old Manual does not` |
| 10 | The connection. |  |
| 11 | Two properties, two parameters. The names match @category and @percent. | `@category = Books`<br>`@percent = 10` |
| 11 | ExecuteAsync is Dapper's ExecuteNonQuery: it returns the rows affected. | `returns 1` |

**Why it is written this way**

- One `UPDATE` changes all matching rows inside the database. Loading the products, changing them in C# and writing them back one by one would be slower and could overwrite somebody else's change.
- `@percent` is a `decimal`, so `@percent / 100` is a decimal division. With an `int` parameter, `10 / 100` would be 0 in T-SQL, exactly as in C#.
- `ROUND(..., 2)` keeps the stored value at two decimals instead of relying on the column to cut it off.

## Exercise 8

### GetCategoryStatsAsync

*Traced with the seed data: 3 hardware products and 1 book on sale*

![Line-by-line walkthrough of GetCategoryStatsAsync](../media/sol8a.gif)

<sub>[Open as a video](../media/sol8a.mp4) to pause on any step.</sub>

```csharp
public static async Task<List<CategoryStats>> GetCategoryStatsAsync(ShopContext db,
    CancellationToken ct = default)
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Start describing a query. Nothing is sent yet. | `FROM [dbo].[Products] AS [p]` |
| 5 | Only products on sale. '== null' becomes IS NULL. | `WHERE [p].[DiscontinuedAt] IS NULL` |
| 6 | One group per category. | `GROUP BY [p].[Category]` |
| 7 | Sort the groups by their key, the category. | `ORDER BY [p].[Category]` |
| 8–12 | What to calculate for each group. Each call becomes an aggregate function in SQL. | `SELECT [p].[Category], COUNT(*),`<br>`  AVG([p].[Price]), SUM([p].[Stock])` |
| 13 | Now the statement is sent, and each result row becomes a CategoryStats. | `Books     1   15.00  1000`<br>`Hardware  3  151.83    63` |

**Why it is written this way**

- The whole chain is translated to a single `SELECT ... GROUP BY`. The server reads the table once and sends back two rows.
- Everything before `ToListAsync` only builds the description. Put a `ToListAsync` or `AsEnumerable` earlier and the rest silently runs in C# on all rows.
- You can check the translation without a server: `query.ToQueryString()` returns the T-SQL. The first example class of this module does exactly that.
- The projection goes straight into a record. No entities are created, so nothing is tracked.

### GetProductPageAsync

*Traced with page = 2, pageSize = 2 (five products)*

![Line-by-line walkthrough of GetProductPageAsync](../media/sol8b.gif)

<sub>[Open as a video](../media/sol8b.mp4) to pause on any step.</sub>

```csharp
public static async Task<List<ProductEntity>> GetProductPageAsync(ShopContext db, int page,
    int pageSize, CancellationToken ct = default)
{
    return await db.Products
        .AsNoTracking()
        .OrderBy(p => p.Name)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync(ct);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | A list for display: do not keep these objects in the change tracker. | `tracking: off` |
| 6 | Paging needs a defined order. SQL Server even refuses OFFSET without ORDER BY. | `Ebook, Keyboard, Monitor, Mouse, Old Manual` |
| 7 | Skip the pages before the wanted one: (2 - 1) * 2. | `OFFSET 2 ROWS` |
| 8 | Then take one page. | `FETCH NEXT 2 ROWS ONLY` |
| 9 | The database skips and takes. Only two rows travel. | `[Monitor, Mouse]` |

**Why it is written this way**

- `Skip` and `Take` become `OFFSET ... ROWS FETCH NEXT ... ROWS ONLY`, with both numbers as parameters.
- `(page - 1) * pageSize` because pages are numbered from 1 for humans and offsets from 0 for the database.
- Offset paging gets slower the deeper you go, because the server still has to walk past the skipped rows. For endless scrolling, keyset paging (`WHERE Name > @last`) stays fast.
- If two products could share a name, add a second sort key such as `ThenBy(p => p.Id)`, otherwise a row could show up on two pages.

## Exercise 9

### SearchProductsAsync

*Traced with term = "o"*

![Line-by-line walkthrough of SearchProductsAsync](../media/sol9a.gif)

<sub>[Open as a video](../media/sol9a.mp4) to pause on any step.</sub>

```csharp
public static async Task<List<ProductEntity>> SearchProductsAsync(ShopContext db, string term,
    CancellationToken ct = default)
{
    var pattern = $"%{term}%";

    return await db.Products
        .FromSql($"SELECT * FROM dbo.Products WHERE Name LIKE {pattern}")
        .Where(p => p.DiscontinuedAt == null)
        .OrderBy(p => p.Name)
        .AsNoTracking()
        .ToListAsync(ct);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Build the LIKE pattern in C#. This is an ordinary string. | `pattern = "%o%"` |
| 7 | This $"..." is NOT turned into a string. EF receives the text and the hole separately. | `SELECT * FROM dbo.Products`<br>`WHERE Name LIKE @p0` |
| 7 | The hole becomes a parameter. | `@p0 = "%o%"` |
| 8 | LINQ on top of your SQL: EF wraps your statement as a sub-query and adds this around it. | `SELECT ... FROM ( your SQL ) AS [m]`<br>`WHERE [m].[DiscontinuedAt] IS NULL` |
| 9 | Also added by EF. | `ORDER BY [m].[Name]` |
| 10 | Read-only entities. |  |
| 11 | One statement is sent. Old Manual matched the LIKE and was removed by the Where. | `[Ebook, Keyboard, Monitor, Mouse]` |

**Why it is written this way**

- `FromSql` takes a `FormattableString`. The compiler passes the format text and the arguments separately, and EF turns every argument into a `DbParameter`. That is why it must be written directly inside the call.
- The `%` signs belong to the VALUE. Writing `LIKE '%{term}%'` would put a parameter inside a SQL string literal, where it is just the text `@p0`.
- Because the result is `IQueryable<ProductEntity>`, the handwritten SQL is only the starting point. Filtering, sorting and paging can still be added in LINQ, and all of it runs in the database.
- `FromSqlRaw` exists for SQL that is assembled dynamically, for example a table name from a whitelist. With user input in it, it is the injection hole of exercise 2 again.

### GetBigSpendersAsync

*Traced with minimum = 100*

![Line-by-line walkthrough of GetBigSpendersAsync](../media/sol9b.gif)

<sub>[Open as a video](../media/sol9b.mp4) to pause on any step.</sub>

```csharp
public static async Task<List<CustomerTotal>> GetBigSpendersAsync(ShopContext db, decimal minimum,
    CancellationToken ct = default)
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Not db.Products: the result is not an entity, so start from the database itself. |  |
| 5 | SqlQuery<T> maps result columns to any type by property name. | `Name, Orders, Total -> CustomerTotal` |
| 10–11 | Inner joins this time: a customer without orders cannot be a big spender. | `Ada x3, Linus x1` |
| 12 | One row per customer again. | `Ada 166.00, Linus 329.99` |
| 13 | HAVING filters GROUPS, after the sums exist. The hole is a parameter. | `@p0 = 100`<br>`both pass` |
| 14 | Biggest spender first. | `Linus, Ada` |
| 16 | Run it. | `[Linus 1 329.99, Ada 2 166.00]` |

**Why it is written this way**

- `WHERE` filters rows before grouping, `HAVING` filters groups afterwards. A condition on `SUM(...)` can only go in `HAVING`.
- `Database.SqlQuery<T>` needs no `DbSet` and no configuration for `T`. It is EF Core's answer to Dapper's `QueryAsync<T>`, on the context's own connection and inside its transaction if one is open.
- The `$"""` raw string keeps the SQL readable over many lines, and the `{minimum}` hole is still a parameter.
- This particular query could be written in LINQ. Reports are where teams most often choose SQL anyway, because the SQL is what gets reviewed and tuned.

### DiscontinueCategoryAsync

*Traced with category = "Hardware", at = 15 January 2026 09:30*

![Line-by-line walkthrough of DiscontinueCategoryAsync](../media/sol9c.gif)

<sub>[Open as a video](../media/sol9c.mp4) to pause on any step.</sub>

```csharp
public static async Task<int> DiscontinueCategoryAsync(ShopContext db, string category, DateTime at,
    CancellationToken ct = default)
{
    return await db.Database.ExecuteSqlAsync(
        $"UPDATE dbo.Products SET DiscontinuedAt = {at} WHERE Category = {category} AND DiscontinuedAt IS NULL",
        ct);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | For statements that return no rows. The answer is the number of rows affected. |  |
| 5 | Two holes, two parameters. A DateTime is sent as a real date, not as text. | `@p0 = 2026-01-15 09:30:00`<br>`@p1 = Hardware` |
| 5 | Only products that are not discontinued yet, so running it twice changes nothing more. | `Keyboard, Mouse, Monitor` |
| 2 | The cancellation token is passed after the SQL. | `returns 3` |

**Why it is written this way**

- Sending the date as a parameter avoids every question about date formats. Dates written as text into SQL are read differently depending on the server's language setting.
- `AND DiscontinuedAt IS NULL` makes the statement safe to repeat, and keeps the original date of products that were discontinued earlier.
- The same could be done without SQL: `Where(...).ExecuteUpdateAsync(...)`, shown in the examples. Raw SQL is for the cases that method cannot express.
- The statement bypasses the change tracker. Entities of that category that this context loaded earlier still show the old value.
