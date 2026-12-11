namespace M02.Types.Tests;

public class TypesTests
{
    [Fact]
    public void Ex1_Money_adds_same_currency()
    {
        var sum = new Money(10.50m, "EUR") + new Money(4.50m, "EUR");

        Assert.Equal(new Money(15m, "EUR"), sum);
        Assert.Equal(new Money(0m, "USD"), Money.Zero("USD"));
        Assert.Equal(new Money(3m, "USD"), Money.Zero("USD").Add(new Money(3m, "USD")));
    }

    [Fact]
    public void Ex1_Money_refuses_mixed_currencies() =>
        Assert.Throws<InvalidOperationException>(() => new Money(1m, "EUR") + new Money(1m, "USD"));

    [Fact]
    public void Ex2_Area()
    {
        Assert.Equal(Math.PI * 4, Geometry.Area(new Circle(2)), precision: 10);
        Assert.Equal(12, Geometry.Area(new Rectangle(3, 4)));
        Assert.Equal(6, Geometry.Area(new Triangle(3, 4)));
    }

    private sealed record Blob : Shape;

    [Fact]
    public void Ex2_Area_rejects_unknown_shapes() =>
        Assert.Throws<ArgumentException>(() => Geometry.Area(new Blob()));

    public static TheoryData<object?, string> DescribeCases => new()
    {
        { null, "null" },
        { 5, "positive int" },
        { 0, "non-positive int" },
        { -3, "non-positive int" },
        { "", "empty string" },
        { "hello", "string(5)" },
        { Array.Empty<int>(), "empty list" },
        { new[] { 7 }, "single:7" },
        { new[] { 1, 2, 3 }, "list:1..3" },
        { 3.14, "unknown" },
    };

    [Theory]
    [MemberData(nameof(DescribeCases))]
    public void Ex3_Describe(object? value, string expected) => Assert.Equal(expected, Patterns.Describe(value));

    [Fact]
    public void Ex4_CityOf()
    {
        Assert.Equal("Paris", Nulls.CityOf(new Person("Ada", new Address("1 Rue", "Paris"))));
        Assert.Equal("Unknown", Nulls.CityOf(new Person("Ada", new Address("1 Rue", null))));
        Assert.Equal("Unknown", Nulls.CityOf(new Person("Ada", null)));
        Assert.Equal("Unknown", Nulls.CityOf(null));
    }

    [Fact]
    public void Ex5_NameLengths_skips_null_and_blank() =>
        Assert.Equal([3, 5], Nulls.NameLengths(["Ada", null, "  ", "Linus", ""]));

    [Fact]
    public void Ex6_Promote_returns_a_modified_copy()
    {
        var before = new Employee("Ada", 2, 1000m);

        var after = Hr.Promote(before);

        Assert.Equal(new Employee("Ada", 3, 1100m), after);
        Assert.Equal(new Employee("Ada", 2, 1000m), before);
        Assert.NotSame(before, after);
    }

    [Fact]
    public void Ex7_Flags()
    {
        var editor = Permissions.Read | Permissions.Write;

        Assert.True(Access.HasAll(editor, Permissions.Read));
        Assert.True(Access.HasAll(editor, Permissions.Read | Permissions.Write));
        Assert.False(Access.HasAll(editor, Permissions.Read | Permissions.Delete));
        Assert.True(Access.HasAll(editor, Permissions.None));

        Assert.Equal(Permissions.Read, Access.Revoke(editor, Permissions.Write));
        Assert.Equal(editor, Access.Revoke(editor, Permissions.Admin));
    }
}
