using Dapper;
using Microsoft.Data.SqlClient;

namespace M21.SqlServer.Solutions;

/// <summary>
/// Part B: Dapper. You still write the SQL, but Dapper sends the parameters and turns each row
/// into an object. It adds methods such as QueryAsync to the connection itself.
/// </summary>
public static class DapperQueries
{
    // EXERCISE 7a: One row per customer, by name: the name, the number of orders and the total
    //   money (Quantity * UnitPrice over all their order lines). Customers without orders must
    //   appear with 0 and 0. Write it as ONE SQL statement and let Dapper build the records.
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

    // EXERCISE 7b: The products with the given ids, ordered by Id. Ids that do not exist are
    //   simply missing from the result. Hint: Dapper expands "WHERE Id IN @ids" for a list.
    public static async Task<List<Product>> GetProductsByIdsAsync(string connectionString, IReadOnlyCollection<int> ids)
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

    // EXERCISE 7c: Raise the price of every product on sale in a category by `percent` percent,
    //   rounded to 2 decimals. Return the number of rows changed. Hint: ExecuteAsync.
    public static async Task<int> RaisePricesAsync(string connectionString, string category, decimal percent)
    {
        const string sql = """
            UPDATE dbo.Products
            SET Price = ROUND(Price * (1 + @percent / 100), 2)
            WHERE Category = @category AND DiscontinuedAt IS NULL;
            """;

        await using var connection = new SqlConnection(connectionString);
        return await connection.ExecuteAsync(sql, new { category, percent });
    }
}
