using System.Buffers;

namespace M15.Performance.Exercises;

public static class SpanOps
{
    // EXERCISE 1: Count the words in a text WITHOUT allocating. A word is a maximal run of
    //   non-whitespace characters (char.IsWhiteSpace). No Split, no LINQ, no strings: walk the span.
    public static int CountWords(ReadOnlySpan<char> text)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 2: Parse "1, 22,333" into the caller's buffer, without allocating.
    //   - values are separated by commas; whitespace around a value is ignored
    //   - `written` = how many ints were stored
    //   - return false (written = 0) if any value is not an int, or `destination` is too small
    //   - an empty or all-whitespace line is valid and writes nothing
    //   Hints: line.Split(',') enumerates Ranges; span.Trim(); int.TryParse(ReadOnlySpan<char>, out int).
    public static bool TryParseCsvInts(ReadOnlySpan<char> line, Span<int> destination, out int written)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 3: Bytes to lower-case hex ("00ff1a"), allocating ONLY the result string.
    //   No StringBuilder, no intermediate char[]. Hint: string.Create(length, state, (span, state) => ...)
    //   lets you write directly into the new string's memory.
    //   (The BCL has Convert.ToHexStringLower. Writing it yourself is the exercise.)
    public static string ToHex(ReadOnlySpan<byte> bytes)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 4: Trim the input and collapse every run of whitespace into ONE space:
    //   "  hello \t\n  world  " -> "hello world". Allocate only the result string.
    //   You need a temporary char buffer as long as the input:
    //     - up to 256 chars: stackalloc
    //     - longer: rent from ArrayPool<char>.Shared and RETURN it in a finally
    public static string NormalizeWhitespace(ReadOnlySpan<char> input)
    {
        throw new NotImplementedException("TODO");
    }

    // TODO (exercise 5): a static readonly SearchValues<char>

    // EXERCISE 5: A URL slug is valid when it is non-empty, contains only a-z, 0-9 and '-',
    //   and neither starts nor ends with '-'. No allocations, no regex.
    //   Hint: SearchValues.Create("...") once in a static field, then span.ContainsAnyExcept(values).
    public static bool IsValidSlug(ReadOnlySpan<char> slug)
    {
        throw new NotImplementedException("TODO");
    }
}
