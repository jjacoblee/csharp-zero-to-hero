using Dapper;
using Microsoft.Data.SqlClient;

namespace M21.SqlServer.Exercises;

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
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 7b: The products with the given ids, ordered by Id. Ids that do not exist are
    //   simply missing from the result. Hint: Dapper expands "WHERE Id IN @ids" for a list.
    public static async Task<List<Product>> GetProductsByIdsAsync(string connectionString, IReadOnlyCollection<int> ids)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 7c: Raise the price of every product on sale in a category by `percent` percent,
    //   rounded to 2 decimals. Return the number of rows changed. Hint: ExecuteAsync.
    public static async Task<int> RaisePricesAsync(string connectionString, string category, decimal percent)
    {
        throw new NotImplementedException("TODO");
    }
}
