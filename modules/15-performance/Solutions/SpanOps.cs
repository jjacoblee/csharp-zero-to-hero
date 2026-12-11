using System.Buffers;

namespace M15.Performance.Solutions;

public static class SpanOps
{
    // EXERCISE 1: Count the words in a text WITHOUT allocating. A word is a maximal run of
    //   non-whitespace characters (char.IsWhiteSpace). No Split, no LINQ, no strings: walk the span.
    public static int CountWords(ReadOnlySpan<char> text)
    {
        var count = 0;
        var inWord = false;

        foreach (var c in text)
        {
            if (char.IsWhiteSpace(c))
            {
                inWord = false;
            }
            else if (!inWord)
            {
                inWord = true;
                count++;
            }
        }

        return count;
    }

    // EXERCISE 2: Parse "1, 22,333" into the caller's buffer, without allocating.
    //   - values are separated by commas; whitespace around a value is ignored
    //   - `written` = how many ints were stored
    //   - return false (written = 0) if any value is not an int, or `destination` is too small
    //   - an empty or all-whitespace line is valid and writes nothing
    //   Hints: line.Split(',') enumerates Ranges; span.Trim(); int.TryParse(ReadOnlySpan<char>, out int).
    public static bool TryParseCsvInts(ReadOnlySpan<char> line, Span<int> destination, out int written)
    {
        written = 0;
        if (line.IsWhiteSpace()) return true;

        var count = 0;
        foreach (var range in line.Split(','))
        {
            if (count == destination.Length || !int.TryParse(line[range].Trim(), out var value))
            {
                return false;
            }

            destination[count++] = value;
        }

        written = count;
        return true;
    }

    // EXERCISE 3: Bytes to lower-case hex ("00ff1a"), allocating ONLY the result string.
    //   No StringBuilder, no intermediate char[]. Hint: string.Create(length, state, (span, state) => ...)
    //   lets you write directly into the new string's memory.
    //   (The BCL has Convert.ToHexStringLower. Writing it yourself is the exercise.)
    public static string ToHex(ReadOnlySpan<byte> bytes)
    {
        return string.Create(bytes.Length * 2, bytes, static (chars, source) =>
        {
            const string Digits = "0123456789abcdef";
            for (var i = 0; i < source.Length; i++)
            {
                chars[i * 2] = Digits[source[i] >> 4];
                chars[i * 2 + 1] = Digits[source[i] & 0xF];
            }
        });
    }

    // EXERCISE 4: Trim the input and collapse every run of whitespace into ONE space:
    //   "  hello \t\n  world  " -> "hello world". Allocate only the result string.
    //   You need a temporary char buffer as long as the input:
    //     - up to 256 chars: stackalloc
    //     - longer: rent from ArrayPool<char>.Shared and RETURN it in a finally
    public static string NormalizeWhitespace(ReadOnlySpan<char> input)
    {
        char[]? rented = null;
        Span<char> buffer = input.Length <= 256
            ? stackalloc char[256]
            : (rented = ArrayPool<char>.Shared.Rent(input.Length));

        try
        {
            var length = 0;
            var pendingSpace = false;

            foreach (var c in input)
            {
                if (char.IsWhiteSpace(c))
                {
                    pendingSpace = length > 0;   // leading whitespace never produces a space
                    continue;
                }

                if (pendingSpace)
                {
                    buffer[length++] = ' ';
                    pendingSpace = false;
                }

                buffer[length++] = c;
            }

            return new string(buffer[..length]);   // trailing whitespace left pendingSpace set, unused
        }
        finally
        {
            if (rented is not null) ArrayPool<char>.Shared.Return(rented);
        }
    }

    private static readonly SearchValues<char> SlugChars = SearchValues.Create("abcdefghijklmnopqrstuvwxyz0123456789-");

    // EXERCISE 5: A URL slug is valid when it is non-empty, contains only a-z, 0-9 and '-',
    //   and neither starts nor ends with '-'. No allocations, no regex.
    //   Hint: SearchValues.Create("...") once in a static field, then span.ContainsAnyExcept(values).
    public static bool IsValidSlug(ReadOnlySpan<char> slug)
    {
        return !slug.IsEmpty
            && slug[0] != '-'
            && slug[^1] != '-'
            && !slug.ContainsAnyExcept(SlugChars);
    }
}
