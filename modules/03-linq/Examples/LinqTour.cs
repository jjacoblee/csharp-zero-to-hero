using System.Linq.Expressions;

namespace M03.Linq.Examples;

public class LinqTour
{
    private static readonly int[] Numbers = [5, 3, 8, 1, 9, 2];

    [Fact]
    public void The_array_method_translation_table()
    {
        Assert.Equal([10, 6, 16, 2, 18, 4], Numbers.Select(n => n * 2));       // map
        Assert.Equal([8, 9], Numbers.Where(n => n > 5));                       // filter
        Assert.Equal(28, Numbers.Sum());                                       // reduce((a, b) => a + b)
        Assert.Equal(28, Numbers.Aggregate(0, (acc, n) => acc + n));           // reduce, spelled out
        Assert.True(Numbers.Any(n => n > 8));                                  // some
        Assert.False(Numbers.All(n => n > 1));                                 // every
        Assert.Equal(8, Numbers.First(n => n > 5));                            // find (throws if none!)
        Assert.Equal(0, Numbers.FirstOrDefault(n => n > 100));                 // find, default(T) if none
        Assert.Equal([1, 2, 3, 5, 8, 9], Numbers.Order());                     // toSorted
        Assert.Equal([9, 8, 5], Numbers.OrderDescending().Take(3));            // slice(0, 3)
        Assert.Equal([1, 2, 3], new[] { 1, 2, 2, 3, 1 }.Distinct());           // [...new Set(xs)]
        Assert.Equal([1, 2, 3, 4], new[] { new[] { 1, 2 }, new[] { 3, 4 } }.SelectMany(x => x)); // flatMap
        Assert.Contains(8, Numbers);                                           // includes
    }

    [Fact]
    public void Queries_are_lazy_until_you_enumerate()
    {
        // BIGGEST difference from JS: array.map() runs now and returns an array.
        // Select() returns a RECIPE. Nothing runs until someone iterates.
        var calls = 0;
        var query = Numbers.Select(n => { calls++; return n * 2; });

        Assert.Equal(0, calls);          // nothing happened yet

        _ = query.First();
        Assert.Equal(1, calls);          // only as much as needed (short-circuits)

        _ = query.ToList();
        _ = query.ToList();
        Assert.Equal(1 + 6 + 6, calls);  // and it RE-RUNS on every enumeration
    }

    [Fact]
    public void Materialize_once_with_ToList_or_ToArray()
    {
        var calls = 0;
        var list = Numbers.Select(n => { calls++; return n * 2; }).ToList(); // runs here, once

        _ = list.Count;
        _ = list.Sum();
        Assert.Equal(6, calls);
    }

    [Fact]
    public void Lazy_queries_see_later_changes_to_the_source()
    {
        var source = new List<int> { 1, 2, 3 };
        var evens = source.Where(n => n % 2 == 0);

        source.Add(4);

        Assert.Equal([2, 4], evens); // surprised? the query ran at this line, not above
    }

    private record Employee(string Name, string Dept, decimal Salary);

    private static readonly Employee[] Staff =
    [
        new("Ada", "Eng", 120), new("Linus", "Eng", 110), new("Grace", "Ops", 100), new("Alan", "Ops", 90),
    ];

    [Fact]
    public void Grouping_and_dictionaries()
    {
        var byDept = Staff
            .GroupBy(e => e.Dept)
            .Select(g => new { Dept = g.Key, Count = g.Count(), Top = g.MaxBy(e => e.Salary)!.Name }) // anonymous type
            .OrderBy(x => x.Dept)
            .ToList();

        Assert.Equal("Eng", byDept[0].Dept);
        Assert.Equal("Ada", byDept[0].Top);

        var lookup = Staff.ToDictionary(e => e.Name);            // throws on duplicate keys
        var multi = Staff.ToLookup(e => e.Dept);                 // one key -> many values
        var counts = Staff.CountBy(e => e.Dept).ToDictionary();  // .NET 9
        var payroll = Staff.AggregateBy(e => e.Dept, 0m, (sum, e) => sum + e.Salary).ToDictionary(); // .NET 9

        Assert.Equal(110, lookup["Linus"].Salary);
        Assert.Equal(2, multi["Ops"].Count());
        Assert.Equal(2, counts["Eng"]);
        Assert.Equal(230, payroll["Eng"]);
    }

    [Fact]
    public void Handy_operators_you_may_not_know()
    {
        Assert.Equal([[1, 2], [3, 4], [5]], new[] { 1, 2, 3, 4, 5 }.Chunk(2));
        Assert.Equal([(0, "a"), (1, "b")], new[] { "a", "b" }.Index());            // entries()
        Assert.Equal([(1, "a"), (2, "b")], new[] { 1, 2 }.Zip(["a", "b"]));
        Assert.Equal([1, 2, 3, 4], new[] { 1, 2 }.Union([2, 3, 4]));
        Assert.Equal([1], new[] { 1, 2 }.Except([2, 3]));
        Assert.Equal("Ada", Staff.MaxBy(e => e.Salary)!.Name);
        Assert.Equal([0, 1, 2], Enumerable.Range(0, 3));
    }

    [Fact]
    public void Query_syntax_is_the_same_thing_in_sql_clothing()
    {
        var names = from e in Staff
                    where e.Dept == "Eng"
                    orderby e.Name descending
                    select e.Name;

        Assert.Equal(["Linus", "Ada"], names);
    }

    [Fact]
    public void Yield_return_writes_a_lazy_sequence_for_you()
    {
        static IEnumerable<int> Fibonacci()   // function* fibonacci()
        {
            var (a, b) = (0, 1);
            while (true)
            {
                yield return a;
                (a, b) = (b, a + b);
            }
        }

        Assert.Equal([0, 1, 1, 2, 3, 5, 8], Fibonacci().Take(7)); // infinite, but lazy
    }

    [Fact]
    public void IQueryable_is_code_as_data()
    {
        // IEnumerable<T> takes a Func (compiled code). IQueryable<T> takes an Expression (a syntax
        // tree) that a provider such as EF Core translates to SQL. Same lambda syntax, different fate.
        Func<int, bool> compiled = n => n > 5;
        Expression<Func<int, bool>> tree = n => n > 5;

        Assert.True(compiled(8));
        Assert.Equal("n => (n > 5)", tree.ToString());
        Assert.Equal(ExpressionType.GreaterThan, tree.Body.NodeType);
        Assert.True(tree.Compile()(8));
    }
}
