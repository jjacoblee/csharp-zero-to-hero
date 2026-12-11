# Solutions explained · 15 · Performance: spans, allocations and benchmarks

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### CountWords

*Traced with the input  "hi  big world"*

![Line-by-line walkthrough of CountWords](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The parameter is a ReadOnlySpan<char>: a view of the caller's text. Nothing is copied. | `text = "hi  big world"` |
| 3–4 | Two local variables are the only state. Locals live on the stack: no allocation. | `count = 0`<br>`inWord = false` |
| 6 | foreach walks the characters one by one, in place. | `c = 'h'`<br>`count = 0`<br>`inWord = false` |
| 12–16 | 'h' is not whitespace and we are not in a word: a word starts here. Count it. | `c = 'h'`<br>`count = 1`<br>`inWord = true` |
| 12 | 'i' is not whitespace either, but inWord is already true, so nothing happens. | `c = 'i'`<br>`count = 1`<br>`inWord = true` |
| 8–11 | A space ends the word. The second space finds inWord already false: no harm done. | `c = ' '`<br>`count = 1`<br>`inWord = false` |
| 12–16 | 'b' starts the second word, and later 'w' the third. | `c = 'b'`<br>`count = 2`<br>`inWord = true` |
| 19 | After the last character the answer is simply the counter. | `count = 3` |

**Why it is written this way**

- Counting word **starts** avoids every special case: several spaces in a row, leading or trailing whitespace and empty text all work without extra code.
- `text.Split(' ').Length` would allocate an array and one string per word, and would count empty entries for double spaces.
- Taking `ReadOnlySpan<char>` lets callers pass a `string`, a slice of one, or a stack buffer, all without copying.

## Exercise 2

### TryParseCsvInts

*Traced with line = "1, 22,333" and a destination of 4 slots*

![Line-by-line walkthrough of TryParseCsvInts](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The CALLER owns the buffer for the results. This method only fills it. | `destination = [_, _, _, _]` |
| 3 | An 'out' parameter must be assigned on every path, so set it first. | `written = 0` |
| 4 | Empty or blank input is valid: zero numbers. | `blank?  no` |
| 7 | Split on a span yields RANGES (start..end positions), not strings. Nothing is allocated. | `ranges: 0..1, 2..5, 6..9` |
| 9 | line[range] is a slice of the original text. Trim and parse it in place. | `" 22" -> "22" -> 22` |
| 14 | Store the number and move on. | `destination = [1, 22, 333, _]`<br>`count = 3` |
| 11 | If the buffer is full, or a piece is not a number, give up: false. | `(on bad input) false, written = 0` |
| 17 | Only on success is 'written' set. | `written = 3`<br>`returns true` |

**Why it is written this way**

- `string.Split` would allocate an array plus one string per number. Here the only memory used is the caller's buffer.
- The `TryXxx(..., out result)` shape is the .NET convention for "may fail, and failing is normal": no exception cost.
- Leaving `written` at 0 on failure means a caller cannot accidentally use half-filled data.

## Exercise 3

### ToHex

*Traced with bytes = [0x00, 0xFF, 0x1A]*

![Line-by-line walkthrough of ToHex](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | string.Create allocates the final string ONCE and lets you fill its characters directly. | `length = 3 * 2 = 6`<br>`chars = ______` |
| 3 | The lambda is 'static': it captures nothing, so no hidden allocation. The bytes come in as 'source'. |  |
| 6 | One byte becomes two hex digits. | `i = 1, source[1] = 0xFF` |
| 8 | Shift right by 4: the upper half of the byte picks the first digit. | `0xFF >> 4 = 15  -> 'f'` |
| 9 | Mask with 0xF: the lower half picks the second digit. | `0xFF & 0xF = 15 -> 'f'`<br>`chars = 00ff__` |
| 6 | Last byte. | `i = 2, 0x1A -> "1a"`<br>`chars = 00ff1a` |

**Why it is written this way**

- Strings are immutable, so building one normally needs a temporary buffer or a `StringBuilder` plus a final copy. `string.Create` is the one sanctioned way to write into a new string's memory.
- A lookup string indexed by 4 bits is branch-free and far faster than `b.ToString("x2")` per byte, which allocates a string every time.
- In real code call `Convert.ToHexStringLower`. The exercise is to see how such a method can be built.

## Exercise 4

### NormalizeWhitespace

*Traced with input = "  a   b "*

![Line-by-line walkthrough of NormalizeWhitespace](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Where does the scratch buffer live? Small input: on the stack. That costs nothing. | `input.Length = 8  -> stackalloc` |
| 6 | Large input: borrow an array from the shared pool instead of allocating a new one. | `(large input) rented array` |
| 17 | Leading spaces: nothing has been written yet, so no space is owed. | `c = ' '`<br>`length = 0, pendingSpace = false` |
| 27 | 'a' is copied. | `buffer = "a"`<br>`length = 1` |
| 17 | Three spaces after 'a': each one just says 'a space is owed'. Once. | `pendingSpace = true` |
| 23 | 'b' arrives: pay the owed space first... | `buffer = "a "` |
| 27 | ...then copy 'b'. | `buffer = "a b"`<br>`length = 3` |
| 30 | The trailing space is owed but never paid. One string is allocated: the result. | `returns "a b"` |
| 32 | Whatever happens, a rented array goes back to the pool. | `(large input) array returned` |

**Why it is written this way**

- The "owed space" trick handles leading, trailing and repeated whitespace with one flag and no special cases.
- `stackalloc` must stay small and bounded: the stack is about 1 MB and overflowing it kills the process. Hence the 256 limit and the pool for the rest.
- `try/finally` around a rented array is not optional: an array that is never returned drains the pool.

## Exercise 5

### IsValidSlug

*Traced with  "my-post-2"  and  "My Post"*

![Line-by-line walkthrough of IsValidSlug](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public static bool IsValidSlug(ReadOnlySpan<char> slug)
{
    return !slug.IsEmpty
        && slug[0] != '-'
        && slug[^1] != '-'
        && !slug.ContainsAnyExcept(SlugChars);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Checks run left to right and stop at the first false. An empty slug fails here, which also protects slug[0]. | `"my-post-2": not empty` |
| 4 | Must not start with a dash. | `'m': ok` |
| 5 | '^1' is the last character. Must not end with a dash. | `'2': ok` |
| 6 | Is there any character OUTSIDE the allowed set? One vectorised scan answers that. | `"my-post-2": none  -> true` |
| 6 | 'M' and the space are not in the set. | `"My Post": found  -> false` |

**Why it is written this way**

- `SearchValues<char>` is created **once** (a static field) and pre-computes the fastest search strategy for that set, using SIMD instructions that examine many characters per step.
- A regular expression would work but is heavier for such a simple rule; a manual loop with `if` chains is slower and longer.
- The order of the `&&` checks matters: `slug[0]` on an empty span would throw.
