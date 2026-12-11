using System.Data;
using Microsoft.Data.SqlClient;

namespace M21.SqlServer.Solutions;

/// <summary>
/// Part A: ADO.NET, the layer everything else is built on. You write the SQL, you send the
/// parameters, you read the rows. Dapper and EF Core do these same steps for you.
/// </summary>
public static class AdoNetQueries
{
    // EXERCISE 1a: Build a connection string with SqlConnectionStringBuilder (never by gluing text):
    //   - DataSource = server, InitialCatalog = database
    //   - user is null  -> Windows sign-in (IntegratedSecurity = true)
    //     otherwise     -> SQL sign-in (UserID and Password)
    //   - Encrypt = true, TrustServerCertificate = true (a developer machine has no real certificate)
    //   - ApplicationName = "CSharpCourse", ConnectTimeout = 5 (seconds)
    public static string BuildConnectionString(string server, string database, string? user = null, string? password = null)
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

    // EXERCISE 1b: Open a connection and ask the server for the name of the database you are
    //   connected to: SELECT DB_NAME(). One value comes back, so use ExecuteScalarAsync.
    public static async Task<string> GetDatabaseNameAsync(string connectionString, CancellationToken ct = default)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);

        await using var command = new SqlCommand("SELECT DB_NAME();", connection);
        var name = await command.ExecuteScalarAsync(ct);
        return (string)name!;
    }

    // EXERCISE 2: Read rows. Return the products of one category that cost at most maxPrice,
    //   cheapest first. Include discontinued ones; their DiscontinuedAt is a date, otherwise null.
    //   The two values MUST travel as parameters (@category, @maxPrice), never inside the SQL text.
    public static async Task<List<Product>> FindProductsAsync(string connectionString, string category, decimal maxPrice, CancellationToken ct = default)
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

    // EXERCISE 3a: Insert a product and return the Id the server gave it.
    //   Hint: INSERT ... OUTPUT INSERTED.Id VALUES (...) returns the new Id as a one-value result.
    public static async Task<int> InsertProductAsync(string connectionString, NewProduct product, CancellationToken ct = default)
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

    // EXERCISE 3b: Change the price of one product. Return true when a row was changed and false
    //   when no product has that id. Hint: ExecuteNonQueryAsync returns the number of rows affected.
    public static async Task<bool> SetPriceAsync(string connectionString, int productId, decimal price, CancellationToken ct = default)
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

    // EXERCISE 4: A transaction. Place an order for `quantity` pieces of one product:
    //   1. take the pieces out of stock, but only if enough are there and the product is on sale
    //   2. insert the order (PlacedAt = SYSUTCDATETIME())
    //   3. insert its one order line, with the product's current price as UnitPrice
    //   All three happen, or none. Return the new order id, or null when step 1 changed no row.
    //   If anything throws (for example: the customer does not exist), nothing may stay changed.
    public static async Task<int?> PlaceOrderAsync(string connectionString, int customerId, int productId, int quantity, CancellationToken ct = default)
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
    }

    // EXERCISE 5: Call the stored procedure dbo.RestockProduct (read it in Support/SqlServerDb.cs).
    //   It takes @ProductId and @Quantity, and gives the new stock back through the OUTPUT
    //   parameter @NewStock. Return that number, or null when the product does not exist
    //   (the procedure then leaves @NewStock as NULL).
    public static async Task<int?> RestockAsync(string connectionString, int productId, int quantity, CancellationToken ct = default)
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

    // EXERCISE 6: Insert MANY products in one go with SqlBulkCopy and return how many were written.
    //   Fill a DataTable with the columns Name, Category, Price, Stock, map each column by name,
    //   and send the whole table to dbo.Products.
    public static async Task<int> BulkInsertProductsAsync(string connectionString, IEnumerable<NewProduct> products, CancellationToken ct = default)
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
}
