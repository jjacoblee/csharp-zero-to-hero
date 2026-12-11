namespace M03.Linq.Exercises;

public record Customer(int Id, string Name, string Country);
public record OrderLine(string Sku, int Quantity, decimal UnitPrice);
public record Order(int Id, int CustomerId, DateOnly Date, IReadOnlyList<OrderLine> Lines)
{
    public decimal Total => Lines.Sum(l => l.Quantity * l.UnitPrice);
}

public record CustomerSpend(string Customer, decimal Total);

public static class Queries
{
    // EXERCISE 1: Total revenue across all orders (quantity * unit price over every line).
    public static decimal TotalRevenue(IEnumerable<Order> orders)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 2: The `count` customers who spent the most, highest first.
    //   Ties are broken by customer name A-Z. Customers with no orders are not listed.
    //   Hint: Join (or a dictionary), GroupBy, OrderByDescending, ThenBy, Take.
    public static List<CustomerSpend> TopCustomers(IEnumerable<Customer> customers, IEnumerable<Order> orders, int count)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 3: Units sold per SKU, as a dictionary.
    public static Dictionary<string, int> UnitsPerSku(IEnumerable<Order> orders)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 4: Names of customers who have never ordered, A-Z.
    //   Hint: a left join (LeftJoin is new in .NET 10; GroupJoin or `!orders.Any(...)` also work).
    public static List<string> CustomersWithoutOrders(IEnumerable<Customer> customers, IEnumerable<Order> orders)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 5: For each customer id, their FIRST order (earliest date).
    public static Dictionary<int, Order> FirstOrderPerCustomer(IEnumerable<Order> orders)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 6: Revenue per country per month, ordered by country then month.
    //   Month is formatted "yyyy-MM". Hint: group by a tuple or anonymous type.
    public static List<(string Country, string Month, decimal Revenue)> RevenueByCountryAndMonth(
        IEnumerable<Customer> customers, IEnumerable<Order> orders)
    {
        throw new NotImplementedException("TODO");
    }
}

public static class SequenceExtensions
{
    // EXERCISE 7: Write your own LINQ operator with `yield return`.
    //   Window(3) over [1,2,3,4,5] yields [1,2,3], [2,3,4], [3,4,5]. Fewer items than `size` yields nothing.
    //   Requirements:
    //     - LAZY: must work on an infinite source (so no ToList() on the source)
    //     - each window is its own array (callers may keep them)
    //     - size < 1 throws ArgumentOutOfRangeException
    public static IEnumerable<T[]> Window<T>(this IEnumerable<T> source, int size)
    {
        throw new NotImplementedException("TODO");
    }
}
