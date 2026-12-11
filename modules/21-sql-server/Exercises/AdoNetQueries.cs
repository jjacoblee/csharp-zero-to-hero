using System.Data;
using Microsoft.Data.SqlClient;

namespace M21.SqlServer.Exercises;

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
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 1b: Open a connection and ask the server for the name of the database you are
    //   connected to: SELECT DB_NAME(). One value comes back, so use ExecuteScalarAsync.
    public static async Task<string> GetDatabaseNameAsync(string connectionString, CancellationToken ct = default)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 2: Read rows. Return the products of one category that cost at most maxPrice,
    //   cheapest first. Include discontinued ones; their DiscontinuedAt is a date, otherwise null.
    //   The two values MUST travel as parameters (@category, @maxPrice), never inside the SQL text.
    public static async Task<List<Product>> FindProductsAsync(string connectionString, string category, decimal maxPrice, CancellationToken ct = default)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 3a: Insert a product and return the Id the server gave it.
    //   Hint: INSERT ... OUTPUT INSERTED.Id VALUES (...) returns the new Id as a one-value result.
    public static async Task<int> InsertProductAsync(string connectionString, NewProduct product, CancellationToken ct = default)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 3b: Change the price of one product. Return true when a row was changed and false
    //   when no product has that id. Hint: ExecuteNonQueryAsync returns the number of rows affected.
    public static async Task<bool> SetPriceAsync(string connectionString, int productId, decimal price, CancellationToken ct = default)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 4: A transaction. Place an order for `quantity` pieces of one product:
    //   1. take the pieces out of stock, but only if enough are there and the product is on sale
    //   2. insert the order (PlacedAt = SYSUTCDATETIME())
    //   3. insert its one order line, with the product's current price as UnitPrice
    //   All three happen, or none. Return the new order id, or null when step 1 changed no row.
    //   If anything throws (for example: the customer does not exist), nothing may stay changed.
    public static async Task<int?> PlaceOrderAsync(string connectionString, int customerId, int productId, int quantity, CancellationToken ct = default)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 5: Call the stored procedure dbo.RestockProduct (read it in Support/SqlServerDb.cs).
    //   It takes @ProductId and @Quantity, and gives the new stock back through the OUTPUT
    //   parameter @NewStock. Return that number, or null when the product does not exist
    //   (the procedure then leaves @NewStock as NULL).
    public static async Task<int?> RestockAsync(string connectionString, int productId, int quantity, CancellationToken ct = default)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 6: Insert MANY products in one go with SqlBulkCopy and return how many were written.
    //   Fill a DataTable with the columns Name, Category, Price, Stock, map each column by name,
    //   and send the whole table to dbo.Products.
    public static async Task<int> BulkInsertProductsAsync(string connectionString, IEnumerable<NewProduct> products, CancellationToken ct = default)
    {
        throw new NotImplementedException("TODO");
    }
}
