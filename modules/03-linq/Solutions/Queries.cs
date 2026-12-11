namespace M03.Linq.Solutions;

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
        return orders.SelectMany(o => o.Lines).Sum(l => l.Quantity * l.UnitPrice);
    }

    // EXERCISE 2: The `count` customers who spent the most, highest first.
    //   Ties are broken by customer name A-Z. Customers with no orders are not listed.
    //   Hint: Join (or a dictionary), GroupBy, OrderByDescending, ThenBy, Take.
    public static List<CustomerSpend> TopCustomers(IEnumerable<Customer> customers, IEnumerable<Order> orders, int count)
    {
        return orders
            .Join(customers, o => o.CustomerId, c => c.Id, (o, c) => new { c.Name, o.Total })
            .GroupBy(x => x.Name)
            .Select(g => new CustomerSpend(g.Key, g.Sum(x => x.Total)))
            .OrderByDescending(x => x.Total)
            .ThenBy(x => x.Customer)
            .Take(count)
            .ToList();
    }

    // EXERCISE 3: Units sold per SKU, as a dictionary.
    public static Dictionary<string, int> UnitsPerSku(IEnumerable<Order> orders)
    {
        return orders
            .SelectMany(o => o.Lines)
            .GroupBy(l => l.Sku)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));
    }

    // EXERCISE 4: Names of customers who have never ordered, A-Z.
    //   Hint: a left join (LeftJoin is new in .NET 10; GroupJoin or `!orders.Any(...)` also work).
    public static List<string> CustomersWithoutOrders(IEnumerable<Customer> customers, IEnumerable<Order> orders)
    {
        return customers
            .LeftJoin(orders, c => c.Id, o => o.CustomerId, (c, o) => new { c.Name, Order = o })
            .Where(x => x.Order is null)
            .Select(x => x.Name)
            .Order()
            .ToList();
    }

    // EXERCISE 5: For each customer id, their FIRST order (earliest date).
    public static Dictionary<int, Order> FirstOrderPerCustomer(IEnumerable<Order> orders)
    {
        return orders
            .GroupBy(o => o.CustomerId)
            .ToDictionary(g => g.Key, g => g.MinBy(o => o.Date)!);
    }

    // EXERCISE 6: Revenue per country per month, ordered by country then month.
    //   Month is formatted "yyyy-MM". Hint: group by a tuple or anonymous type.
    public static List<(string Country, string Month, decimal Revenue)> RevenueByCountryAndMonth(
        IEnumerable<Customer> customers, IEnumerable<Order> orders)
    {
        var countryById = customers.ToDictionary(c => c.Id, c => c.Country);

        return orders
            .GroupBy(o => (Country: countryById[o.CustomerId], Month: o.Date.ToString("yyyy-MM")))
            .Select(g => (g.Key.Country, g.Key.Month, Revenue: g.Sum(o => o.Total)))
            .OrderBy(x => x.Country)
            .ThenBy(x => x.Month)
            .ToList();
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
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);
        return Iterate(source, size);

        // The split matters: an iterator method runs NOTHING until enumerated, so argument checks
        // placed in the same method as `yield` would be deferred too.
        static IEnumerable<T[]> Iterate(IEnumerable<T> source, int size)
        {
            var buffer = new Queue<T>(size);
            foreach (var item in source)
            {
                buffer.Enqueue(item);
                if (buffer.Count == size)
                {
                    yield return buffer.ToArray();
                    buffer.Dequeue();
                }
            }
        }
    }
}
