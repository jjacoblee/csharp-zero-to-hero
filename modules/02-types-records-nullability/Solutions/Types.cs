namespace M02.Types.Solutions;

// EXERCISE 1: A value object. Money is a positional record with two operations:
//   - Add(other) and the + operator return a new Money with the summed amount
//   - adding different currencies throws InvalidOperationException
//   - static Money.Zero(currency) returns an amount of 0
public record Money(decimal Amount, string Currency)
{
    public static Money Zero(string currency)
    {
        return new Money(0m, currency);
    }

    public Money Add(Money other)
    {
        if (other.Currency != Currency)
            throw new InvalidOperationException($"Cannot add {other.Currency} to {Currency}.");
        return this with { Amount = Amount + other.Amount };
    }

    public static Money operator +(Money left, Money right)
    {
        return left.Add(right);
    }
}

// EXERCISE 2: A closed hierarchy standing in for a discriminated union.
//   Implement Geometry.Area with ONE switch expression (no if/else, no virtual methods):
//     Circle -> pi * r^2      Rectangle -> w * h      Triangle -> base * height / 2
//   Any other shape -> ArgumentException.
public abstract record Shape;
public sealed record Circle(double Radius) : Shape;
public sealed record Rectangle(double Width, double Height) : Shape;
public sealed record Triangle(double Base, double Height) : Shape;

public static class Geometry
{
    public static double Area(Shape shape)
    {
        return shape switch
        {
            Circle c => Math.PI * c.Radius * c.Radius,
            Rectangle(var w, var h) => w * h,
            Triangle t => t.Base * t.Height / 2,
            _ => throw new ArgumentException($"Unknown shape {shape.GetType().Name}", nameof(shape)),
        };
    }
}

public static class Patterns
{
    // EXERCISE 3: Describe any value with a single switch expression. First match wins:
    //   null                         -> "null"
    //   int greater than 0           -> "positive int"
    //   any other int                -> "non-positive int"
    //   string of length 0           -> "empty string"
    //   any other string             -> "string(N)" where N is its length
    //   int[] with no items          -> "empty list"
    //   int[] with exactly one item  -> "single:X"
    //   int[] with more items        -> "list:FIRST..LAST"
    //   anything else                -> "unknown"
    public static string Describe(object? value)
    {
        return value switch
        {
            null => "null",
            int and > 0 => "positive int",
            int => "non-positive int",
            string { Length: 0 } => "empty string",
            string s => $"string({s.Length})",
            int[] and [] => "empty list",
            int[] and [var x] => $"single:{x}",
            int[] and [var first, .., var last] => $"list:{first}..{last}",
            _ => "unknown",
        };
    }
}

public record Address(string Street, string? City);
public record Person(string Name, Address? Address);

public static class Nulls
{
    // EXERCISE 4: Return the person's city, or "Unknown" when the person, the address or the city
    //   is missing. One expression, no `if`.
    public static string CityOf(Person? person)
    {
        return person?.Address?.City ?? "Unknown";
    }

    // EXERCISE 5: Return the lengths of all non-null, non-blank names, in order.
    //   The input is a list that may contain nulls (string?[]). The output must not.
    public static List<int> NameLengths(IEnumerable<string?> names)
    {
        var result = new List<int>();
        foreach (var name in names)
        {
            if (!string.IsNullOrWhiteSpace(name)) result.Add(name.Length);
        }
        return result;
    }
}

public record Employee(string Name, int Level, decimal Salary);

public static class Hr
{
    // EXERCISE 6: Non-destructive update. Return a COPY with Level + 1 and Salary raised by 10%.
    //   The original must be unchanged. Hint: `with`.
    public static Employee Promote(Employee employee)
    {
        return employee with { Level = employee.Level + 1, Salary = employee.Salary * 1.10m };
    }
}

[Flags]
public enum Permissions
{
    None = 0,
    Read = 1,
    Write = 2,
    Delete = 4,
    Admin = 8,
}

public static class Access
{
    // EXERCISE 7a: True when `granted` contains EVERY flag in `required`.
    public static bool HasAll(Permissions granted, Permissions required)
    {
        return (granted & required) == required;
    }

    // EXERCISE 7b: Return `current` without the flags in `toRevoke`.
    public static Permissions Revoke(Permissions current, Permissions toRevoke)
    {
        return current & ~toRevoke;
    }
}
