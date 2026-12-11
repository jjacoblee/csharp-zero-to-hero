from lib import *


class S21E1a(Sol):
    title = "21 · Solution 1 · BuildConnectionString"
    goal = 'Traced twice: with no user, and with user "course" and password "p;ss=w\'ord"'
    module, anchor = "21", "BuildConnectionString("
    steps = [
        ("new SqlConnectionStringBuilder", "The builder is an object with one property per setting. No text yet.", "builder: empty"),
        ("DataSource", "Where is the server? On LocalDB this is (localdb)\\MSSQLLocalDB.", "Data Source = (localdb)\\MSSQLLocalDB"),
        ("InitialCatalog", "Which database on that server. 'Initial Catalog' is the old name for 'Database'.", "Initial Catalog = Shop"),
        (("Encrypt", "TrustServerCertificate"), "Encrypt the traffic. A developer machine has no real certificate, so accept the one it has.", "Encrypt = True\nTrust Server Certificate = True"),
        (("ApplicationName", "ConnectTimeout"), "The name shows up in the server's monitoring. Give up connecting after 5 seconds.", "Application Name = CSharpCourse\nConnect Timeout = 5"),
        ("user is null", "No user given? Then sign in as the Windows account that runs the program.", "user = null"),
        ("IntegratedSecurity", "No password anywhere. This is the preferred way inside a company network.", "Integrated Security = True"),
        (("builder.UserID", "builder.Password"), "Second call: a SQL login. The builder stores the password exactly as given.", 'User ID = course\nPassword = p;ss=w\'ord'),
        ("return", "Only now is the text produced, with awkward values quoted correctly.", "...;Password=\"p;ss=w'ord\";..."),
    ]
    why = [
        "A connection string is a list of `key=value` pairs separated by `;`. A value that itself contains `;`, `=` or a quote must be escaped. The builder knows the rules; hand-written string gluing gets them wrong the day someone picks such a password.",
        "The builder also validates: a misspelled key is a compile error on a property instead of a runtime surprise.",
        "`TrustServerCertificate = true` belongs to development only. In production the server presents a real certificate and you want the check.",
        "In an application the finished string comes from configuration (module 05), not from code. The builder is still useful to change one part of it, as the test fixture of this module does to switch the database.",
    ]


class S21E1b(Sol):
    title = "21 · Solution 1 · GetDatabaseNameAsync"
    goal = "The smallest possible round trip: open, ask for one value, close"
    module, anchor = "21", "GetDatabaseNameAsync("
    steps = [
        ("new SqlConnection", "Creating the object does not connect. It only remembers the connection string.", "connection: closed"),
        ("OpenAsync", "Now a connection is taken from the pool, or a new one is made (sign-in happens here).", "connection: open"),
        ("new SqlCommand", "A command is SQL text plus the connection to run it on.", "SELECT DB_NAME();"),
        ("ExecuteScalarAsync", "Run it and take the first column of the first row. The type is object.", 'name = "CSharpCourse_M21" (object)'),
        ("return", "Cast to the type you know it is. The ! says: this is not null.", 'returns "CSharpCourse_M21"'),
        (9, "End of the method: 'await using' disposes the command and gives the connection back to the pool.", "connection: back in the pool"),
    ]
    why = [
        "`await using` guarantees the connection is returned even when an exception is thrown. A connection that is never disposed is lost to the pool, and after 100 of those the application stops with a timeout.",
        "`ExecuteScalarAsync` fits a query with exactly one value. It returns `object?`: `null` when there is no row at all, `DBNull.Value` when the value is a database NULL.",
        "Every database call is `async` with a `CancellationToken`. The thread is free while the server works, and a request that was abandoned can stop its query.",
    ]


class S21E2(Sol):
    title = "21 · Solution 2 · FindProductsAsync"
    goal = 'Traced with category = "Books", maxPrice = 1000'
    module, anchor = "21", "FindProductsAsync("
    steps = [
        (("const string sql", "ORDER BY"), "The SQL is a constant. @category and @maxPrice are placeholders, not values.", "sql never changes"),
        (("new SqlConnection", "OpenAsync"), "Open a connection.", "connection: open"),
        ("new SqlCommand", "The command holds the text. The values are still missing.", ""),
        ('"@category"', "A parameter: name, SQL type, maximum size, and the value. Sent separately from the text.", '@category nvarchar(50) = "Books"'),
        ('"@maxPrice"', "The second parameter.", "@maxPrice decimal = 1000"),
        ("ExecuteReaderAsync", "Send it. The server answers with a stream of rows; the reader stands before the first.", "reader: before row 1"),
        ("while", "ReadAsync moves to the next row. It returns false when there are no more.", "row 1: 5, Old Manual, Books, 5.00, 0, 2025-06-01"),
        (("reader.GetInt32(0)", "reader.GetInt32(4)"), "Read each column by position, with the type it has in the database.", "Id = 5\nName = Old Manual\nPrice = 5.00\nStock = 0"),
        ("IsDBNull", "Column 5 may be NULL. Here it holds a date.", "DiscontinuedAt = 2025-06-01"),
        ("while", "Next row.", "row 2: 4, Ebook, Books, 15.00, 1000, NULL"),
        ("IsDBNull", "This time the column IS NULL, so the product gets a C# null.", "DiscontinuedAt = null"),
        ("while", "No third row: ReadAsync returns false and the loop ends.", "products: 2 items"),
        ("return products", "Cheapest first, because the database sorted them.", "[Old Manual, Ebook]"),
    ]
    why = [
        "The values never touch the SQL text. Whatever the caller passes as `category`, including `' OR 1=1; DROP TABLE ...`, the server compares it with the column as a piece of text and nothing more.",
        "`Parameters.Add(name, type, size)` instead of `AddWithValue`: with an explicit type and size the server sees the identical query every time and reuses its plan, and no implicit conversion can switch off an index.",
        "Columns are listed by name in the `SELECT`, so the positions 0 to 5 are fixed by this method and not by the table definition.",
        "The reader streams. Only one row is in memory at a time; the list is what keeps them. For a million rows you would process each row inside the loop instead of collecting them.",
        "Sorting is done by `ORDER BY`, not in C#. The database can use an index for it.",
    ]


class S21E3a(Sol):
    title = "21 · Solution 3 · InsertProductAsync"
    goal = "Traced with a new product: Webcam, Hardware, 59.90, stock 7"
    module, anchor = "21", "InsertProductAsync("
    steps = [
        ("INSERT INTO", "The column list leaves out Id. The server numbers the row itself.", ""),
        ("OUTPUT INSERTED.Id", "OUTPUT makes the INSERT return a value from the row it just wrote.", "result: one row, one column"),
        ("VALUES", "Four placeholders for the four values.", ""),
        (("new SqlConnection", "new SqlCommand"), "Open a connection and create the command.", "connection: open"),
        (('"@name"', '"@stock"'), "One parameter per placeholder, each with its SQL type.", "@name = Webcam\n@category = Hardware\n@price = 59.90\n@stock = 7"),
        ("ExecuteScalarAsync", "Run it. The one value that comes back is the new Id.", "returns 6"),
    ]
    why = [
        "`OUTPUT INSERTED.Id` returns the generated id in the same statement that created it. There is no gap in which another user's insert could be confused with yours.",
        "`SCOPE_IDENTITY()` in a second statement is the older way and also correct. `SELECT MAX(Id)` and `@@IDENTITY` are the classic bugs.",
        "`OUTPUT` can return any column of the new row, for example a default date the server filled in, and it works for many rows at once.",
    ]


class S21E3b(Sol):
    title = "21 · Solution 3 · SetPriceAsync"
    goal = "Traced with productId = 2, price = 27.00, then with productId = 999"
    module, anchor = "21", "SetPriceAsync("
    steps = [
        ("const string sql", "An UPDATE with a WHERE. Without the WHERE it would change every product.", ""),
        (("new SqlConnection", "new SqlCommand"), "Connection and command, as always.", "connection: open"),
        (('"@price"', '"@id"'), "The two values travel as parameters.", "@price = 27.00\n@id = 2"),
        ("ExecuteNonQueryAsync", "No rows come back from an UPDATE. The answer is how many rows it changed.", "rows = 1"),
        ("return", "Exactly one row changed: the product exists and has its new price.", "returns true"),
        ("ExecuteNonQueryAsync", "Second call with id 999: the WHERE matches nothing. That is not an error.", "rows = 0"),
        ("return", "Zero rows: tell the caller that nothing was changed.", "returns false"),
    ]
    why = [
        "The row count is free information. Using it avoids a separate \"does this product exist?\" query, and avoids the gap between that check and the update.",
        "Returning `bool` lets the caller decide what \"not found\" means. In a web API that is usually a 404.",
        "`rows == 1` and not `rows > 0`: `Id` is the primary key, so more than one would mean something is badly wrong.",
    ]


class S21E4a(Sol):
    title = "21 · Solution 4 · PlaceOrderAsync, part 1: take the stock"
    goal = "Traced with customerId = 2, productId = 3 (Monitor, stock 3), quantity = 2"
    module, anchor = "21", "PlaceOrderAsync("
    rows = (0, 15)
    steps = [
        (("new SqlConnection", "OpenAsync"), "A transaction lives on ONE connection, so open that first.", "connection: open"),
        ("BeginTransactionAsync", "From here on, changes are provisional until the commit.", "transaction: open"),
        ("connection, transaction", "The command is told which transaction it belongs to.", ""),
        ("SET Stock", "Take the pieces off the shelf...", "Stock 3 -> 1"),
        ("WHERE Id", "...but only if enough are there and the product is still sold. Check and change are ONE step.", "3 >= 2: the row matches"),
        ("OUTPUT INSERTED.Price", "And hand back the price of that row, saving a second query.", "result: 329.99"),
        (('"@quantity"', '"@productId"'), "The values, as parameters.", "@quantity = 2\n@productId = 3"),
        ("ExecuteScalarAsync", "One value if a row was changed. null if the WHERE matched nothing.", "price = 329.99"),
        ("price is null", "With quantity = 4 no row would match: return null. Leaving without commit rolls back.", "price is not null: go on"),
    ]
    why = [
        "\"Read the stock, compare in C#, then write\" has a gap between read and write in which another buyer can take the last piece. Putting the condition in the `WHERE` makes the database do both under one lock.",
        "\"Not enough stock\" is an expected outcome, so it is reported with `null` and not with an exception.",
        "There is no `try`/`catch` with `Rollback`. `await using` disposes the transaction on every way out of the method, and disposing an uncommitted transaction rolls it back.",
    ]


class S21E4b(Sol):
    title = "21 · Solution 4 · PlaceOrderAsync, part 2: order, line, commit"
    goal = "Continues: price = 329.99, the stock is already (provisionally) 1"
    module, anchor = "21", "PlaceOrderAsync("
    rows = (17, 36)
    steps = [
        (("await using var order", "connection, transaction"), "Second statement, same connection, same transaction.", "transaction: open"),
        ("OUTPUT INSERTED.Id", "Insert the order and get its new id back, as in exercise 3.", ""),
        ('"@customerId"', "If this customer does not exist, the foreign key makes the INSERT throw.", "@customerId = 2"),
        ("var orderId", "The exception would leave the method: no commit, the stock goes back to 3.", "orderId = 4"),
        (("await using var line", "connection, transaction"), "Third statement: the order line.", ""),
        (('"@orderId"', '"@unitPrice"'), "It uses the id from statement 2 and the price from statement 1.", "@orderId = 4\n@productId = 3\n@quantity = 2\n@unitPrice = 329.99"),
        ("ExecuteNonQueryAsync", "Written, still provisional. Other connections do not see any of it yet.", "3 changes pending"),
        ("CommitAsync", "Commit: all three changes become permanent together.", "transaction: committed"),
        ("return orderId", "Only now is it safe to tell the caller about the order.", "returns 4"),
    ]
    why = [
        "The price is copied into the order line. An order must keep the price the customer saw, even when the product's price changes tomorrow.",
        "Every command gets the transaction in its constructor. SqlClient refuses to run a command without it on a connection that has an open transaction, which protects you from silently doing work outside it.",
        "`CommitAsync` is the last thing before `return`. Anything that fails before it leaves the database exactly as it was.",
        "Nothing slow happens inside: no HTTP call, no waiting for input. The row of the product is locked until the commit, and other buyers of that product wait.",
        "With EF Core the same guarantee comes from a single `SaveChangesAsync`, which wraps all its statements in one transaction.",
    ]


class S21E5(Sol):
    title = "21 · Solution 5 · RestockAsync"
    goal = "Traced with productId = 3 (stock 3), quantity = 5"
    module, anchor = "21", "RestockAsync("
    steps = [
        (("new SqlConnection", "OpenAsync"), "Open a connection.", "connection: open"),
        ('"dbo.RestockProduct"', "The command text is only the NAME of the procedure.", ""),
        ("CommandType", "This tells SqlClient to call it as a procedure instead of running it as SQL text.", "CommandType = StoredProcedure"),
        (('"@ProductId"', '"@Quantity"'), "Input parameters. The names must match the procedure's definition.", "@ProductId = 3\n@Quantity = 5"),
        ('"@NewStock"', "A third parameter without a value...", "@NewStock = (nothing yet)"),
        ("ParameterDirection.Output", "...marked as OUTPUT: the procedure will write into it.", "direction: Output"),
        ("ExecuteNonQueryAsync", "Call the procedure. Inside the database it updates the row and sets @NewStock.", "Stock 3 -> 8"),
        ("return", "After the call the parameter holds the answer. For an unknown product it is DBNull.", "newStock.Value = 8\nreturns 8"),
    ]
    why = [
        "With `CommandType.StoredProcedure`, parameters are matched by name and output parameters are wired up for you. Writing `EXEC dbo.RestockProduct @ProductId, ...` as text works too, but then you must declare the output yourself.",
        "A database NULL arrives as `DBNull.Value`, never as C# `null`. `is DBNull` is the explicit test for it.",
        "Procedures can answer in three ways: result rows (read them with a reader), output parameters (as here), and a return code (a parameter with `ParameterDirection.ReturnValue`). You will meet all three in older systems.",
        "Dapper can do the same with `DynamicParameters`, and EF Core with `ExecuteSqlAsync` and a `SqlParameter`. The mechanism underneath is the one shown here.",
    ]


class S21E6(Sol):
    title = "21 · Solution 6 · BulkInsertProductsAsync"
    goal = "Traced with 2000 new products"
    module, anchor = "21", "BulkInsertProductsAsync("
    steps = [
        ("new DataTable", "An empty table in memory.", "table: 0 columns, 0 rows"),
        (('"Name"', '"Stock"'), "Give it the four columns to be written, with their .NET types.", "columns: Name, Category, Price, Stock"),
        (("foreach (var product", "table.Rows.Add"), "One row per product. Still nothing has been sent anywhere.", "table: 2000 rows"),
        (("new SqlConnection", "OpenAsync"), "Now open the connection, as late as possible.", "connection: open"),
        ("new SqlBulkCopy", "The bulk copier and its target table.", "destination: dbo.Products"),
        (("foreach (DataColumn", "ColumnMappings.Add"), "Map every source column to the table column with the same name.", "Name -> Name\nCategory -> Category\nPrice -> Price\nStock -> Stock"),
        ("WriteToServerAsync", "All rows are streamed to the server in one operation.", "2000 rows written, 1 round trip"),
        ("return", "The number of rows sent.", "returns 2000"),
    ]
    why = [
        "2000 separate `INSERT` statements are 2000 network round trips and 2000 log writes. Bulk copy uses the same fast path as SQL Server's own import tools.",
        "Without column mappings, bulk copy matches by position: the first source column would go into `Id`. Mapping by name makes it independent of the column order of the table, and lets the server fill `Id` and `DiscontinuedAt` itself.",
        "The `DataTable` is built before the connection is opened, so the connection is held only for the actual copy.",
        "For really large imports, pass an `IDataReader` instead of a `DataTable` so the rows are streamed and never all in memory, and set `BatchSize`.",
        "`SqlBulkCopy` only has a synchronous `Dispose`, which is why this line says `using` and not `await using`.",
    ]


class S21E7a(Sol):
    title = "21 · Solution 7 · GetCustomerTotalsAsync"
    goal = "Traced with the seed data: Ada (2 orders, 3 lines), Grace (none), Linus (1 order)"
    module, anchor = "21", "GetCustomerTotalsAsync("
    steps = [
        ("FROM dbo.Customers", "Start from the customers: every one of them must appear in the result.", "Ada, Grace, Linus"),
        ("LEFT JOIN dbo.Orders", "Attach the orders. LEFT keeps Grace, with empty order columns.", "Ada #1, Ada #2, Grace -, Linus #3"),
        ("LEFT JOIN dbo.OrderLines", "Attach the lines. Ada's order #1 has two lines, so it is now there twice.", "5 rows: Ada x3, Grace x1, Linus x1"),
        ("GROUP BY", "Fold the rows back into one per customer.", "3 groups"),
        ("COUNT(DISTINCT", "Count different order ids. Ada: #1, #1, #2 is 2. Grace: only NULL, which is not counted.", "Ada 2, Grace 0, Linus 1"),
        ("COALESCE", "Add up quantity times price. Grace's sum over nothing is NULL; COALESCE turns it into 0.", "Ada 166.00, Grace 0, Linus 329.99"),
        ("ORDER BY", "Sorted by the database.", ""),
        ("new SqlConnection", "A connection, not opened. Dapper opens it for the query and closes it again.", "connection: closed"),
        ("QueryAsync", "Dapper runs the SQL and builds one CustomerTotal per row, matching columns by name.", "Name, Orders, Total -> CustomerTotal"),
        ("ToList", "QueryAsync gives an IEnumerable; the method promises a List.", "[Ada 2 166.00, Grace 0 0, Linus 1 329.99]"),
    ]
    why = [
        "The whole report is one statement. The alternative, loading customers and then querying orders for each, is the N+1 problem of module 10.",
        "`COUNT(DISTINCT o.Id)` because the join to the lines repeats each order once per line. `COUNT(*)` would give Ada 3 and Grace 1.",
        "The column aliases `Orders` and `Total` are chosen to equal the property names of the record. That is the entire mapping configuration.",
        "Grouping by `c.Id` as well as `c.Name` keeps two customers who happen to share a name apart.",
        "The SQL is a `const`. Nothing is ever concatenated into it.",
    ]


class S21E7b(Sol):
    title = "21 · Solution 7 · GetProductsByIdsAsync"
    goal = "Traced with ids = [4, 1, 999, 5]"
    module, anchor = "21", "GetProductsByIdsAsync("
    steps = [
        ("WHERE Id IN @ids", "Not valid T-SQL as it stands: a parameter cannot be a list. This is a Dapper feature.", ""),
        ("new SqlConnection", "The connection. Dapper will open it.", ""),
        ("new { ids }", "An anonymous object: its property 'ids' fills the placeholder @ids.", "ids = [4, 1, 999, 5]"),
        ("QueryAsync", "Dapper rewrites the SQL to one parameter per item before sending it.", "WHERE Id IN (@ids1, @ids2, @ids3, @ids4)"),
        ("QueryAsync", "Each row becomes a Product through its constructor. NULL becomes null by itself.", "rows: 1, 4, 5"),
        ("ToList", "999 matched nothing and is simply absent. The order comes from ORDER BY, not from the input.", "[Keyboard, Ebook, Old Manual]"),
    ]
    why = [
        "Each id is still a real parameter. Building `IN (4, 1, 999, 5)` by joining the numbers into the string would work for integers and be an injection hole for strings; the habit is what counts.",
        "Compare with exercise 2: the reader loop, the `GetInt32(0)` calls and the `IsDBNull` check are gone. Dapper generates that code once per query shape and caches it.",
        "For thousands of ids an `IN` list is the wrong tool (SQL Server allows at most 2100 parameters). Then you pass a table-valued parameter or join against a temporary table.",
    ]


class S21E7c(Sol):
    title = "21 · Solution 7 · RaisePricesAsync"
    goal = 'Traced with category = "Books", percent = 10'
    module, anchor = "21", "RaisePricesAsync("
    steps = [
        ("SET Price", "The new price is calculated by the database from the old one.", "15.00 * (1 + 10 / 100) = 16.50"),
        ("WHERE Category", "Only this category, and only products still on sale.", "Ebook matches, Old Manual does not"),
        ("new SqlConnection", "The connection.", ""),
        ("new { category, percent }", "Two properties, two parameters. The names match @category and @percent.", "@category = Books\n@percent = 10"),
        ("ExecuteAsync", "ExecuteAsync is Dapper's ExecuteNonQuery: it returns the rows affected.", "returns 1"),
    ]
    why = [
        "One `UPDATE` changes all matching rows inside the database. Loading the products, changing them in C# and writing them back one by one would be slower and could overwrite somebody else's change.",
        "`@percent` is a `decimal`, so `@percent / 100` is a decimal division. With an `int` parameter, `10 / 100` would be 0 in T-SQL, exactly as in C#.",
        "`ROUND(..., 2)` keeps the stored value at two decimals instead of relying on the column to cut it off.",
    ]


class S21E8a(Sol):
    title = "21 · Solution 8 · GetCategoryStatsAsync"
    goal = "Traced with the seed data: 3 hardware products and 1 book on sale"
    module, anchor = "21", "GetCategoryStatsAsync("
    steps = [
        ("db.Products", "Start describing a query. Nothing is sent yet.", "FROM [dbo].[Products] AS [p]"),
        ("Where", "Only products on sale. '== null' becomes IS NULL.", "WHERE [p].[DiscontinuedAt] IS NULL"),
        ("GroupBy", "One group per category.", "GROUP BY [p].[Category]"),
        ("OrderBy", "Sort the groups by their key, the category.", "ORDER BY [p].[Category]"),
        (("Select", "g.Sum"), "What to calculate for each group. Each call becomes an aggregate function in SQL.", "SELECT [p].[Category], COUNT(*),\n  AVG([p].[Price]), SUM([p].[Stock])"),
        ("ToListAsync", "Now the statement is sent, and each result row becomes a CategoryStats.", "Books     1   15.00  1000\nHardware  3  151.83    63"),
    ]
    why = [
        "The whole chain is translated to a single `SELECT ... GROUP BY`. The server reads the table once and sends back two rows.",
        "Everything before `ToListAsync` only builds the description. Put a `ToListAsync` or `AsEnumerable` earlier and the rest silently runs in C# on all rows.",
        "You can check the translation without a server: `query.ToQueryString()` returns the T-SQL. The first example class of this module does exactly that.",
        "The projection goes straight into a record. No entities are created, so nothing is tracked.",
    ]


class S21E8b(Sol):
    title = "21 · Solution 8 · GetProductPageAsync"
    goal = "Traced with page = 2, pageSize = 2 (five products)"
    module, anchor = "21", "GetProductPageAsync("
    steps = [
        ("AsNoTracking", "A list for display: do not keep these objects in the change tracker.", "tracking: off"),
        ("OrderBy", "Paging needs a defined order. SQL Server even refuses OFFSET without ORDER BY.", "Ebook, Keyboard, Monitor, Mouse, Old Manual"),
        ("Skip", "Skip the pages before the wanted one: (2 - 1) * 2.", "OFFSET 2 ROWS"),
        ("Take", "Then take one page.", "FETCH NEXT 2 ROWS ONLY"),
        ("ToListAsync", "The database skips and takes. Only two rows travel.", "[Monitor, Mouse]"),
    ]
    why = [
        "`Skip` and `Take` become `OFFSET ... ROWS FETCH NEXT ... ROWS ONLY`, with both numbers as parameters.",
        "`(page - 1) * pageSize` because pages are numbered from 1 for humans and offsets from 0 for the database.",
        "Offset paging gets slower the deeper you go, because the server still has to walk past the skipped rows. For endless scrolling, keyset paging (`WHERE Name > @last`) stays fast.",
        "If two products could share a name, add a second sort key such as `ThenBy(p => p.Id)`, otherwise a row could show up on two pages.",
    ]


class S21E9a(Sol):
    title = "21 · Solution 9 · SearchProductsAsync"
    goal = 'Traced with term = "o"'
    module, anchor = "21", "SearchProductsAsync("
    steps = [
        ("var pattern", "Build the LIKE pattern in C#. This is an ordinary string.", 'pattern = "%o%"'),
        ("FromSql", "This $\"...\" is NOT turned into a string. EF receives the text and the hole separately.", "SELECT * FROM dbo.Products\nWHERE Name LIKE @p0"),
        ("FromSql", "The hole becomes a parameter.", '@p0 = "%o%"'),
        ("Where", "LINQ on top of your SQL: EF wraps your statement as a sub-query and adds this around it.", "SELECT ... FROM ( your SQL ) AS [m]\nWHERE [m].[DiscontinuedAt] IS NULL"),
        ("OrderBy", "Also added by EF.", "ORDER BY [m].[Name]"),
        ("AsNoTracking", "Read-only entities.", ""),
        ("ToListAsync", "One statement is sent. Old Manual matched the LIKE and was removed by the Where.", "[Ebook, Keyboard, Monitor, Mouse]"),
    ]
    why = [
        "`FromSql` takes a `FormattableString`. The compiler passes the format text and the arguments separately, and EF turns every argument into a `DbParameter`. That is why it must be written directly inside the call.",
        "The `%` signs belong to the VALUE. Writing `LIKE '%{term}%'` would put a parameter inside a SQL string literal, where it is just the text `@p0`.",
        "Because the result is `IQueryable<ProductEntity>`, the handwritten SQL is only the starting point. Filtering, sorting and paging can still be added in LINQ, and all of it runs in the database.",
        "`FromSqlRaw` exists for SQL that is assembled dynamically, for example a table name from a whitelist. With user input in it, it is the injection hole of exercise 2 again.",
    ]


class S21E9b(Sol):
    title = "21 · Solution 9 · GetBigSpendersAsync"
    goal = "Traced with minimum = 100"
    module, anchor = "21", "GetBigSpendersAsync("
    steps = [
        ("db.Database", "Not db.Products: the result is not an entity, so start from the database itself.", ""),
        ("SqlQuery<CustomerTotal>", "SqlQuery<T> maps result columns to any type by property name.", "Name, Orders, Total -> CustomerTotal"),
        (("JOIN dbo.Orders", "JOIN dbo.OrderLines"), "Inner joins this time: a customer without orders cannot be a big spender.", "Ada x3, Linus x1"),
        ("GROUP BY", "One row per customer again.", "Ada 166.00, Linus 329.99"),
        ("HAVING", "HAVING filters GROUPS, after the sums exist. The hole is a parameter.", "@p0 = 100\nboth pass"),
        ("ORDER BY", "Biggest spender first.", "Linus, Ada"),
        ("ToListAsync", "Run it.", "[Linus 1 329.99, Ada 2 166.00]"),
    ]
    why = [
        "`WHERE` filters rows before grouping, `HAVING` filters groups afterwards. A condition on `SUM(...)` can only go in `HAVING`.",
        "`Database.SqlQuery<T>` needs no `DbSet` and no configuration for `T`. It is EF Core's answer to Dapper's `QueryAsync<T>`, on the context's own connection and inside its transaction if one is open.",
        "The `$\"\"\"` raw string keeps the SQL readable over many lines, and the `{minimum}` hole is still a parameter.",
        "This particular query could be written in LINQ. Reports are where teams most often choose SQL anyway, because the SQL is what gets reviewed and tuned.",
    ]


class S21E9c(Sol):
    title = "21 · Solution 9 · DiscontinueCategoryAsync"
    goal = 'Traced with category = "Hardware", at = 15 January 2026 09:30'
    module, anchor = "21", "DiscontinueCategoryAsync("
    steps = [
        ("ExecuteSqlAsync", "For statements that return no rows. The answer is the number of rows affected.", ""),
        ("UPDATE dbo.Products", "Two holes, two parameters. A DateTime is sent as a real date, not as text.", "@p0 = 2026-01-15 09:30:00\n@p1 = Hardware"),
        ("UPDATE dbo.Products", "Only products that are not discontinued yet, so running it twice changes nothing more.", "Keyboard, Mouse, Monitor"),
        ("ct", "The cancellation token is passed after the SQL.", "returns 3"),
    ]
    why = [
        "Sending the date as a parameter avoids every question about date formats. Dates written as text into SQL are read differently depending on the server's language setting.",
        "`AND DiscontinuedAt IS NULL` makes the statement safe to repeat, and keeps the original date of products that were discontinued earlier.",
        "The same could be done without SQL: `Where(...).ExecuteUpdateAsync(...)`, shown in the examples. Raw SQL is for the cases that method cannot express.",
        "The statement bypasses the change tracker. Entities of that category that this context loaded earlier still show the old value.",
    ]
