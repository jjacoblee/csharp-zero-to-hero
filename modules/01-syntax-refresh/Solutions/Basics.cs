namespace M01.SyntaxRefresh.Solutions;

public static class Basics
{
    // EXERCISE 1: Classic FizzBuzz for a single number.
    //   divisible by 15 -> "FizzBuzz", by 3 -> "Fizz", by 5 -> "Buzz", otherwise the number as text.
    //   Try a switch expression over the tuple (n % 3, n % 5).
    public static string FizzBuzz(int n)
    {
        return (n % 3, n % 5) switch
        {
            (0, 0) => "FizzBuzz",
            (0, _) => "Fizz",
            (_, 0) => "Buzz",
            _ => n.ToString(),
        };
    }

    // EXERCISE 2: Count how often each word appears. Words are separated by spaces, counting is
    //   case-insensitive ("The" and "the" are one word) and keys are lower-case.
    //   Hints: Split with StringSplitOptions.RemoveEmptyEntries, ToLowerInvariant,
    //   and either TryGetValue or CollectionExtensions.GetValueOrDefault.
    public static Dictionary<string, int> WordFrequency(string text)
    {
        var counts = new Dictionary<string, int>();
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var key = word.ToLowerInvariant();
            counts[key] = counts.GetValueOrDefault(key) + 1;
        }
        return counts;
    }

    // EXERCISE 3: The Try pattern. Parse "x,y" (for example "3,-4", whitespace around numbers allowed)
    //   into a tuple. Return false, and leave point as default, for anything else.
    public static bool TryParsePoint(string? input, out (int X, int Y) point)
    {
        point = default;
        if (input is null) return false;

        var parts = input.Split(',');
        if (parts.Length != 2) return false;
        if (!int.TryParse(parts[0], out var x) || !int.TryParse(parts[1], out var y)) return false;

        point = (x, y);
        return true;
    }

    // EXERCISE 4: Return the last n items of the array (all of them if n >= Length, none if n <= 0).
    //   Hint: ranges, xs[^n..].
    public static int[] LastN(int[] xs, int n)
    {
        if (n <= 0) return [];
        return n >= xs.Length ? xs : xs[^n..];
    }

    // EXERCISE 5: Swap two variables in place. `ref` passes the variable itself, not its value.
    //   Hint: tuple assignment does it in one line.
    public static void Swap<T>(ref T a, ref T b)
    {
        (a, b) = (b, a);
    }
}

public static class TextExtensions
{
    // EXERCISE 6: An extension method. Shorten value to at most maxLength characters, and when it
    //   had to be cut, make the last character an ellipsis '…'.
    //     "hello world".Truncate(8) == "hello w…"     "hi".Truncate(8) == "hi"
    //   Throw ArgumentOutOfRangeException when maxLength < 1.
    public static string Truncate(this string value, int maxLength)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, 1);
        return value.Length <= maxLength ? value : value[..(maxLength - 1)] + "…";
    }
}

// EXERCISE 7: A small class with real properties.
//   - Name: get-only, set from the constructor; reject null/whitespace with ArgumentException.
//   - Quantity: public get, private set, starts at 0.
//   - IsInStock: computed, true when Quantity > 0.
//   - Add(n) / Remove(n): n must be > 0 (ArgumentOutOfRangeException);
//     removing more than you have throws InvalidOperationException.
public class StockItem
{
    public StockItem(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
    }

    public string Name { get; }
    public int Quantity { get; private set; }

    public bool IsInStock => Quantity > 0;

    public void Add(int n)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(n);
        Quantity += n;
    }

    public void Remove(int n)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(n);
        if (n > Quantity) throw new InvalidOperationException($"Only {Quantity} in stock.");
        Quantity -= n;
    }
}
