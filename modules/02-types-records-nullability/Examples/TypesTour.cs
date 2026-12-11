namespace M02.Types.Examples;

public class RecordsTour
{
    // One line gives you: constructor, init-only properties, value equality, ToString, Deconstruct, `with`.
    public record Point(int X, int Y);

    public class PointClass(int x, int y) { public int X => x; public int Y => y; }

    [Fact]
    public void Records_compare_by_value_classes_by_reference()
    {
        Assert.Equal(new Point(1, 2), new Point(1, 2));
        Assert.True(new Point(1, 2) == new Point(1, 2));
        Assert.NotEqual(new PointClass(1, 2), new PointClass(1, 2)); // two objects, two identities
        Assert.Equal("Point { X = 1, Y = 2 }", new Point(1, 2).ToString());
    }

    [Fact]
    public void With_makes_a_modified_copy()
    {
        var a = new Point(1, 2);
        var b = a with { Y = 99 };   // { ...a, y: 99 }

        Assert.Equal(new Point(1, 2), a); // untouched
        Assert.Equal(new Point(1, 99), b);

        var (x, y) = b;              // positional records deconstruct
        Assert.Equal((1, 99), (x, y));
    }

    [Fact]
    public void Record_equality_is_shallow_for_collections()
    {
        // Gotcha: a List inside a record still compares by REFERENCE.
        var a = new Team("core", ["ada"]);
        var b = new Team("core", ["ada"]);
        Assert.NotEqual(a, b);
    }

    public record Team(string Name, List<string> Members);

    // `readonly record struct`: value semantics AND no heap allocation. Great for small ids and money.
    public readonly record struct UserId(Guid Value);

    public class Config
    {
        public required string Name { get; init; }   // must be set in the initializer
        public int Retries { get; init; } = 3;       // optional, immutable afterwards
    }

    [Fact]
    public void Required_and_init_give_you_immutable_object_literals()
    {
        var config = new Config { Name = "api" };
        // new Config();            // CS9035: required member 'Name' must be set
        // config.Retries = 5;      // CS8852: init-only

        Assert.Equal(("api", 3), (config.Name, config.Retries));
    }
}

public class NullabilityTour
{
    [Fact]
    public void Nullable_reference_types_are_compile_time_only()
    {
        // `string?` is like `string | null` under strictNullChecks: flow analysis, WARNINGS not errors,
        // and nothing is enforced at runtime. A null can still sneak in from JSON, reflection or old code.
        string? maybe = Environment.GetEnvironmentVariable("SURELY_NOT_SET_12345");

        // int bad = maybe.Length;      // CS8602 warning: possible null dereference
        var length = maybe?.Length ?? 0; // narrowed safely
        Assert.Equal(0, length);

        if (maybe is not null)
        {
            _ = maybe.Length;            // the compiler knows it is non-null here
        }
    }

    [Fact]
    public void Nullable_value_types_are_a_real_runtime_wrapper()
    {
        int? age = null;                 // Nullable<int>, a struct with HasValue/Value

        Assert.False(age.HasValue);
        Assert.Equal(18, age ?? 18);
        Assert.Throws<InvalidOperationException>(() => age!.Value); // `!` silences the compiler, not the runtime
    }
}

public class PatternMatchingTour
{
    public abstract record PaymentResult;
    public sealed record Paid(string Reference) : PaymentResult;
    public sealed record Declined(string Reason, bool CanRetry) : PaymentResult;
    public sealed record Pending(DateTimeOffset Since) : PaymentResult;

    // C# has no union types (yet). A sealed record hierarchy + switch is the standard stand-in for
    //   type Result = { kind: "paid", ... } | { kind: "declined", ... }
    private static string Describe(PaymentResult result) => result switch
    {
        Paid { Reference: var r } => $"paid:{r}",
        Declined { CanRetry: true } => "declined, try again",
        Declined d => $"declined for good: {d.Reason}",
        Pending => "pending",
        _ => throw new InvalidOperationException("unknown result"),
    };

    [Fact]
    public void Type_and_property_patterns()
    {
        Assert.Equal("paid:abc", Describe(new Paid("abc")));
        Assert.Equal("declined, try again", Describe(new Declined("timeout", CanRetry: true)));
        Assert.Equal("declined for good: fraud", Describe(new Declined("fraud", CanRetry: false)));
    }

    [Fact]
    public void Relational_logical_and_list_patterns()
    {
        static string Grade(int score) => score switch
        {
            >= 90 => "A",
            >= 80 and < 90 => "B",
            < 0 or > 100 => throw new ArgumentOutOfRangeException(nameof(score)),
            _ => "C",
        };

        static string Shape(int[] xs) => xs switch
        {
            [] => "empty",
            [var only] => $"one({only})",
            [var first, .., var last] => $"{first}..{last}",
        };

        Assert.Equal("B", Grade(85));
        Assert.Equal("empty", Shape([]));
        Assert.Equal("one(7)", Shape([7]));
        Assert.Equal("1..4", Shape([1, 2, 3, 4]));
    }

    [Fact]
    public void Is_patterns_declare_variables_inline()
    {
        object value = "hello";

        if (value is string { Length: > 3 } s)   // type test + property test + new variable
        {
            Assert.Equal("HELLO", s.ToUpperInvariant());
        }
        else
        {
            Assert.Fail("should have matched");
        }
    }
}

public class EnumsTour
{
    public enum Status { Draft, Published, Archived }   // ints underneath: 0, 1, 2

    [Flags]
    public enum Access { None = 0, Read = 1, Write = 2, Delete = 4, All = Read | Write | Delete }

    [Fact]
    public void Enums_are_named_integers_not_string_unions()
    {
        Assert.Equal(1, (int)Status.Published);
        Assert.Equal("Published", Status.Published.ToString());
        Assert.True(Enum.TryParse<Status>("archived", ignoreCase: true, out var parsed));
        Assert.Equal(Status.Archived, parsed);

        // Gotcha: any int casts to an enum without complaint.
        var bogus = (Status)42;
        Assert.False(Enum.IsDefined(bogus));
    }

    [Fact]
    public void Flags_enums_are_bit_sets()
    {
        var access = Access.Read | Access.Write;

        Assert.True(access.HasFlag(Access.Read));
        Assert.False(access.HasFlag(Access.Delete));
        Assert.Equal("Read, Write", access.ToString());
        Assert.Equal(Access.Read, access & ~Access.Write);
    }
}
