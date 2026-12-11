namespace M02.Types.Exercises;

// EXERCISE 1: A value object. Money is a positional record with two operations:
//   - Add(other) and the + operator return a new Money with the summed amount
//   - adding different currencies throws InvalidOperationException
//   - static Money.Zero(currency) returns an amount of 0
public record Money(decimal Amount, string Currency)
{
    public static Money Zero(string currency)
    {
        throw new NotImplementedException("TODO");
    }

    public Money Add(Money other)
    {
        throw new NotImplementedException("TODO");
    }

    public static Money operator +(Money left, Money right)
    {
        throw new NotImplementedException("TODO");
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
        throw new NotImplementedException("TODO");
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
        throw new NotImplementedException("TODO");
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
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 5: Return the lengths of all non-null, non-blank names, in order.
    //   The input is a list that may contain nulls (string?[]). The output must not.
    public static List<int> NameLengths(IEnumerable<string?> names)
    {
        throw new NotImplementedException("TODO");
    }
}

public record Employee(string Name, int Level, decimal Salary);

public static class Hr
{
    // EXERCISE 6: Non-destructive update. Return a COPY with Level + 1 and Salary raised by 10%.
    //   The original must be unchanged. Hint: `with`.
    public static Employee Promote(Employee employee)
    {
        throw new NotImplementedException("TODO");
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
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 7b: Return `current` without the flags in `toRevoke`.
    public static Permissions Revoke(Permissions current, Permissions toRevoke)
    {
        throw new NotImplementedException("TODO");
    }
}
