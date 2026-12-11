namespace M03.Linq.Tests;

public class QueriesTests
{
    private static readonly Customer[] Customers =
    [
        new(1, "Ada", "UK"), new(2, "Linus", "FI"), new(3, "Grace", "US"), new(4, "Alan", "UK"), new(5, "Barbara", "US"),
    ];

    private static readonly Order[] Orders =
    [
        new(100, 1, new DateOnly(2026, 1, 10), [new("KB", 1, 100m), new("MS", 2, 25m)]),  // Ada   150
        new(101, 2, new DateOnly(2026, 1, 15), [new("KB", 2, 100m)]),                     // Linus 200
        new(102, 1, new DateOnly(2026, 2, 1), [new("MN", 1, 300m)]),                      // Ada   300
        new(103, 3, new DateOnly(2026, 2, 3), [new("MS", 4, 25m), new("KB", 1, 100m)]),   // Grace 200
        new(104, 4, new DateOnly(2026, 1, 5), [new("MS", 1, 25m)]),                       // Alan   25
        new(105, 2, new DateOnly(2026, 1, 2), [new("MS", 0, 25m)]),                       // Linus   0
    ];

    [Fact]
    public void Ex1_TotalRevenue() => Assert.Equal(875m, Queries.TotalRevenue(Orders));

    [Fact]
    public void Ex1_TotalRevenue_of_nothing_is_zero() => Assert.Equal(0m, Queries.TotalRevenue([]));

    [Fact]
    public void Ex2_TopCustomers()
    {
        var top = Queries.TopCustomers(Customers, Orders, 3);

        Assert.Equal(
            [new CustomerSpend("Ada", 450m), new CustomerSpend("Grace", 200m), new CustomerSpend("Linus", 200m)],
            top);
    }

    [Fact]
    public void Ex2_TopCustomers_never_lists_people_without_orders() =>
        Assert.DoesNotContain(Queries.TopCustomers(Customers, Orders, 99), x => x.Customer == "Barbara");

    [Fact]
    public void Ex3_UnitsPerSku()
    {
        var units = Queries.UnitsPerSku(Orders);

        Assert.Equal(3, units.Count);
        Assert.Equal(4, units["KB"]);
        Assert.Equal(7, units["MS"]);
        Assert.Equal(1, units["MN"]);
    }

    [Fact]
    public void Ex4_CustomersWithoutOrders() =>
        Assert.Equal(["Barbara"], Queries.CustomersWithoutOrders(Customers, Orders));

    [Fact]
    public void Ex5_FirstOrderPerCustomer()
    {
        var first = Queries.FirstOrderPerCustomer(Orders);

        Assert.Equal(4, first.Count);
        Assert.Equal(100, first[1].Id);
        Assert.Equal(105, first[2].Id);
    }

    [Fact]
    public void Ex6_RevenueByCountryAndMonth()
    {
        var rows = Queries.RevenueByCountryAndMonth(Customers, Orders);

        Assert.Equal(
            [("FI", "2026-01", 200m), ("UK", "2026-01", 175m), ("UK", "2026-02", 300m), ("US", "2026-02", 200m)],
            rows);
    }

    [Fact]
    public void Ex7_Window_slides()
    {
        int[] source = [1, 2, 3, 4, 5];

        Assert.Equal([[1, 2, 3], [2, 3, 4], [3, 4, 5]], source.Window(3));
        Assert.Equal([[1], [2], [3], [4], [5]], source.Window(1));
        Assert.Empty(source.Window(6));
    }

    [Fact]
    public void Ex7_Window_is_lazy_enough_for_an_infinite_source()
    {
        static IEnumerable<int> Naturals() { for (var i = 1; ; i++) yield return i; }

        var second = Naturals().Window(2).Skip(1).First();

        Assert.Equal([2, 3], second);
    }

    [Fact]
    public void Ex7_Window_validates_eagerly()
    {
        // No enumeration here: the exception must come from the call itself.
        Assert.Throws<ArgumentOutOfRangeException>(() => new[] { 1 }.Window(0));
    }
}
