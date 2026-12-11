namespace M01.SyntaxRefresh.Examples;

/// <summary>
/// Runnable tour. Each [Fact] is a tiny experiment: read it, predict the result, run it.
///   dotnet test modules/01-syntax-refresh --filter "FullyQualifiedName~Examples"
/// </summary>
public class SyntaxTour(ITestOutputHelper output)
{
    [Fact]
    public void Var_is_inferred_but_still_statically_typed()
    {
        var count = 42;            // int, forever. Like `const count = 42` minus the const-ness.
        const double Pi = 3.14159; // compile-time constant
        // count = "hello";        // CS0029: unlike `let`, the type never widens.

        Assert.IsType<int>(count);
        Assert.Equal(3.14159, Pi);
    }

    [Fact]
    public void Numbers_are_not_all_the_same_type()
    {
        // TS has one `number`. C# has int, long, double, decimal... and the type picks the operator.
        Assert.Equal(3, 7 / 2);        // int / int = int (truncates!)
        Assert.Equal(3.5, 7 / 2.0);    // double division
        Assert.Equal(0.3m, 0.1m + 0.2m); // decimal: base-10, use for money
        Assert.NotEqual(0.3, 0.1 + 0.2); // double: same IEEE-754 surprise as JS

        // Overflow wraps silently by default; `checked` makes it throw.
        var max = int.MaxValue;
        Assert.Equal(int.MinValue, unchecked(max + 1));
        Assert.Throws<OverflowException>(() => checked(max + 1));
    }

    [Fact]
    public void Strings_interpolation_and_raw_literals()
    {
        var name = "Ada";
        var age = 36;

        Assert.Equal("Ada is 36", $"{name} is {age}");              // `${}` -> {}
        Assert.Equal("Price: 1,234.50", FormattableString.Invariant($"Price: {1234.5:N2}")); // format specifiers
        Assert.Equal("  Ada", $"{name,5}");                         // alignment

        // Raw string literal: no escaping, indentation is trimmed to the closing quotes.
        var json = """
            { "name": "Ada", "path": "C:\temp" }
            """;
        Assert.StartsWith("{ \"name\"", json);

        // Strings are immutable reference types, but == compares VALUE (no === needed).
        var a = "hello";
        var b = string.Concat("hel", "lo");
        Assert.True(a == b);
        Assert.Equal("HELLO", a.ToUpperInvariant());
        output.WriteLine(json);
    }

    [Fact]
    public void Collections_and_collection_expressions()
    {
        int[] array = [1, 2, 3];                 // fixed size
        List<int> list = [1, 2, 3];              // growable: the closest thing to a JS array
        Dictionary<string, int> ages = new() { ["ada"] = 36, ["linus"] = 54 }; // Map<string, number>
        HashSet<string> tags = ["a", "b", "a"];  // Set<string>

        list.Add(4);
        int[] combined = [0, .. array, .. list]; // spread is `..`, not `...`

        Assert.Equal([0, 1, 2, 3, 1, 2, 3, 4], combined);
        Assert.Equal(2, tags.Count);
        Assert.True(ages.TryGetValue("ada", out var adaAge)); // no `undefined`: you ask, then read
        Assert.Equal(36, adaAge);
        Assert.Throws<KeyNotFoundException>(() => ages["nobody"]); // indexer throws on a missing key
    }

    [Fact]
    public void Indices_and_ranges()
    {
        int[] xs = [10, 20, 30, 40, 50];

        Assert.Equal(50, xs[^1]);              // xs.at(-1)
        Assert.Equal([20, 30], xs[1..3]);      // xs.slice(1, 3)
        Assert.Equal([40, 50], xs[^2..]);      // xs.slice(-2)
        Assert.Equal("ell", "hello"[1..4]);
    }

    private struct PointStruct { public int X; }
    private class PointClass { public int X; }

    [Fact]
    public void Value_types_copy_reference_types_share()
    {
        // THE big mental-model difference from TS: you choose copy-vs-share per TYPE (struct vs class).
        var s1 = new PointStruct { X = 1 };
        var s2 = s1;   // full copy
        s2.X = 99;

        var c1 = new PointClass { X = 1 };
        var c2 = c1;   // same object
        c2.X = 99;

        Assert.Equal(1, s1.X);
        Assert.Equal(99, c1.X);
    }

    [Fact]
    public void Tuples_and_deconstruction()
    {
        (string Name, int Age) person = ("Ada", 36);   // named tuple, a real value type
        var (name, age) = person;                       // const [name, age] = ...

        Assert.Equal("Ada", person.Name);
        Assert.Equal(36, age);
        Assert.Equal(("Ada", 36), (name, age));         // tuples compare by value

        (int min, int max) = MinMax([3, 1, 4]);
        Assert.Equal((1, 4), (min, max));

        static (int Min, int Max) MinMax(int[] xs) => (xs.Min(), xs.Max()); // local function
    }

    [Fact]
    public void Switch_expressions_replace_most_if_chains()
    {
        static string Classify(int n) => n switch
        {
            < 0 => "negative",
            0 => "zero",
            > 0 and < 10 => "small",
            _ => "large",   // `_` is the default arm; the compiler warns if you miss cases
        };

        Assert.Equal("small", Classify(5));
        Assert.Equal("large", Classify(50));
    }

    [Fact]
    public void Out_parameters_and_the_Try_pattern()
    {
        // No `number | undefined` return. The idiom is bool + out.
        Assert.True(int.TryParse("123", out var n));
        Assert.Equal(123, n);
        Assert.False(int.TryParse("12x", out _)); // `_` discards
    }

    [Fact]
    public void Null_operators_are_the_same_as_typescript()
    {
        string? maybe = null;

        Assert.Null(maybe?.Length);                 // optional chaining
        Assert.Equal("fallback", maybe ?? "fallback"); // nullish coalescing
        maybe ??= "assigned";                        // nullish assignment
        Assert.Equal("assigned", maybe);
    }

    [Fact]
    public void Properties_are_not_fields()
    {
        var account = new Account("ada") { Nickname = "The Countess" };
        account.Deposit(50);

        Assert.Equal(50, account.Balance);
        // account.Balance = 1_000_000; // CS0272: setter is private
        // account.Owner = "x";         // CS0200: get-only
        Assert.Equal("ada (The Countess)", account.Display);
    }

    private class Account(string owner) // primary constructor (C# 12)
    {
        public string Owner { get; } = owner;              // readonly
        public decimal Balance { get; private set; }       // public get, private set
        public string? Nickname { get; init; }             // settable only in an initializer
        public string Display => Nickname is null ? Owner : $"{Owner} ({Nickname})"; // computed getter

        public void Deposit(decimal amount) => Balance += amount;
    }
}

/// <summary>Extension methods must live in a top-level static class.</summary>
public static class StringExtensions
{
    public static bool IsBlank(this string? s) => string.IsNullOrWhiteSpace(s);
}

public class ExtensionTour
{
    [Fact]
    public void Extension_methods_add_methods_without_touching_the_type()
    {
        // TS would monkey-patch String.prototype. C# resolves this at COMPILE time: it is
        // just sugar for StringExtensions.IsBlank("  "), nothing is modified at runtime.
        Assert.True("  ".IsBlank());
        Assert.True(((string?)null).IsBlank()); // works on null: there is no real `this`
    }
}
