namespace M01.SyntaxRefresh.Tests;

public class BasicsTests
{
    [Theory]
    [InlineData(1, "1")]
    [InlineData(3, "Fizz")]
    [InlineData(5, "Buzz")]
    [InlineData(15, "FizzBuzz")]
    [InlineData(30, "FizzBuzz")]
    [InlineData(98, "98")]
    public void Ex1_FizzBuzz(int n, string expected) => Assert.Equal(expected, Basics.FizzBuzz(n));

    [Fact]
    public void Ex2_WordFrequency_counts_case_insensitively()
    {
        var result = Basics.WordFrequency("the quick  brown The fox THE");

        Assert.Equal(4, result.Count);
        Assert.Equal(3, result["the"]);
        Assert.Equal(1, result["quick"]);
        Assert.Equal(1, result["fox"]);
    }

    [Fact]
    public void Ex2_WordFrequency_of_empty_text_is_empty() => Assert.Empty(Basics.WordFrequency("   "));

    [Theory]
    [InlineData("3,4", 3, 4)]
    [InlineData(" 10 , -2 ", 10, -2)]
    public void Ex3_TryParsePoint_accepts_valid_input(string input, int x, int y)
    {
        Assert.True(Basics.TryParsePoint(input, out var point));
        Assert.Equal((x, y), point);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("3")]
    [InlineData("3,4,5")]
    [InlineData("a,b")]
    public void Ex3_TryParsePoint_rejects_invalid_input(string? input)
    {
        Assert.False(Basics.TryParsePoint(input, out var point));
        Assert.Equal(default, point);
    }

    [Fact]
    public void Ex4_LastN()
    {
        int[] xs = [1, 2, 3, 4, 5];

        Assert.Equal([4, 5], Basics.LastN(xs, 2));
        Assert.Equal(xs, Basics.LastN(xs, 99));
        Assert.Empty(Basics.LastN(xs, 0));
        Assert.Empty(Basics.LastN(xs, -3));
    }

    [Fact]
    public void Ex5_Swap_works_for_any_type()
    {
        int a = 1, b = 2;
        Basics.Swap(ref a, ref b);
        Assert.Equal((2, 1), (a, b));

        string s = "left", t = "right";
        Basics.Swap(ref s, ref t);
        Assert.Equal(("right", "left"), (s, t));
    }

    [Fact]
    public void Ex6_Truncate()
    {
        Assert.Equal("hello w…", "hello world".Truncate(8));
        Assert.Equal("hi", "hi".Truncate(8));
        Assert.Equal("exact", "exact".Truncate(5));
        Assert.Equal("…", "abc".Truncate(1));
        Assert.Throws<ArgumentOutOfRangeException>(() => "abc".Truncate(0));
    }

    [Fact]
    public void Ex7_StockItem_tracks_quantity()
    {
        var item = new StockItem("widget");
        Assert.Equal("widget", item.Name);
        Assert.False(item.IsInStock);

        item.Add(5);
        item.Remove(2);

        Assert.Equal(3, item.Quantity);
        Assert.True(item.IsInStock);
    }

    [Fact]
    public void Ex7_StockItem_guards_its_invariants()
    {
        Assert.Throws<ArgumentException>(() => new StockItem(" "));

        var item = new StockItem("widget");
        item.Add(1);

        Assert.Throws<ArgumentOutOfRangeException>(() => item.Add(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => item.Remove(-1));
        Assert.Throws<InvalidOperationException>(() => item.Remove(2));
        Assert.Equal(1, item.Quantity);
    }
}
