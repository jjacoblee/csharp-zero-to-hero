from lib import *


class S15E1(Sol):
    title = "15 · Solution 1 · CountWords"
    goal = 'Traced with the input  "hi  big world"'
    module, anchor = "15", "CountWords("
    steps = [
        (0, "The parameter is a ReadOnlySpan<char>: a view of the caller's text. Nothing is copied.", 'text = "hi  big world"'),
        ((2, 3), "Two local variables are the only state. Locals live on the stack: no allocation.", "count = 0\ninWord = false"),
        (5, "foreach walks the characters one by one, in place.", "c = 'h'\ncount = 0\ninWord = false"),
        ((11, 15), "'h' is not whitespace and we are not in a word: a word starts here. Count it.", "c = 'h'\ncount = 1\ninWord = true"),
        (11, "'i' is not whitespace either, but inWord is already true, so nothing happens.", "c = 'i'\ncount = 1\ninWord = true"),
        ((7, 10), "A space ends the word. The second space finds inWord already false: no harm done.", "c = ' '\ncount = 1\ninWord = false"),
        ((11, 15), "'b' starts the second word, and later 'w' the third.", "c = 'b'\ncount = 2\ninWord = true"),
        (18, "After the last character the answer is simply the counter.", "count = 3"),
    ]
    why = [
        "Counting word **starts** avoids every special case: several spaces in a row, leading or trailing whitespace and empty text all work without extra code.",
        "`text.Split(' ').Length` would allocate an array and one string per word, and would count empty entries for double spaces.",
        "Taking `ReadOnlySpan<char>` lets callers pass a `string`, a slice of one, or a stack buffer, all without copying.",
    ]


class S15E2(Sol):
    title = "15 · Solution 2 · TryParseCsvInts"
    goal = 'Traced with line = "1, 22,333" and a destination of 4 slots'
    module, anchor = "15", "TryParseCsvInts("
    steps = [
        ("Span<int> destination", "The CALLER owns the buffer for the results. This method only fills it.", "destination = [_, _, _, _]"),
        ("written = 0", "An 'out' parameter must be assigned on every path, so set it first.", "written = 0"),
        ("IsWhiteSpace", "Empty or blank input is valid: zero numbers.", "blank?  no"),
        ("line.Split(',')", "Split on a span yields RANGES (start..end positions), not strings. Nothing is allocated.", 'ranges: 0..1, 2..5, 6..9'),
        ("int.TryParse", "line[range] is a slice of the original text. Trim and parse it in place.", '" 22" -> "22" -> 22'),
        ("destination[count++]", "Store the number and move on.", "destination = [1, 22, 333, _]\ncount = 3"),
        ("return false", "If the buffer is full, or a piece is not a number, give up: false.", "(on bad input) false, written = 0"),
        ("written = count", "Only on success is 'written' set.", "written = 3\nreturns true"),
    ]
    why = [
        "`string.Split` would allocate an array plus one string per number. Here the only memory used is the caller's buffer.",
        "The `TryXxx(..., out result)` shape is the .NET convention for \"may fail, and failing is normal\": no exception cost.",
        "Leaving `written` at 0 on failure means a caller cannot accidentally use half-filled data.",
    ]


class S15E3(Sol):
    title = "15 · Solution 3 · ToHex"
    goal = "Traced with bytes = [0x00, 0xFF, 0x1A]"
    module, anchor = "15", "ToHex("
    steps = [
        ("string.Create", "string.Create allocates the final string ONCE and lets you fill its characters directly.", "length = 3 * 2 = 6\nchars = ______"),
        ("static (chars, source)", "The lambda is 'static': it captures nothing, so no hidden allocation. The bytes come in as 'source'.", ""),
        ("for (var i", "One byte becomes two hex digits.", "i = 1, source[1] = 0xFF"),
        (">> 4", "Shift right by 4: the upper half of the byte picks the first digit.", "0xFF >> 4 = 15  -> 'f'"),
        ("& 0xF", "Mask with 0xF: the lower half picks the second digit.", "0xFF & 0xF = 15 -> 'f'\nchars = 00ff__"),
        ("for (var i", "Last byte.", 'i = 2, 0x1A -> "1a"\nchars = 00ff1a'),
    ]
    why = [
        "Strings are immutable, so building one normally needs a temporary buffer or a `StringBuilder` plus a final copy. `string.Create` is the one sanctioned way to write into a new string's memory.",
        "A lookup string indexed by 4 bits is branch-free and far faster than `b.ToString(\"x2\")` per byte, which allocates a string every time.",
        "In real code call `Convert.ToHexStringLower`. The exercise is to see how such a method can be built.",
    ]


class S15E4(Sol):
    title = "15 · Solution 4 · NormalizeWhitespace"
    goal = 'Traced with input = "  a   b "'
    module, anchor = "15", "NormalizeWhitespace("
    steps = [
        ("input.Length <= 256", "Where does the scratch buffer live? Small input: on the stack. That costs nothing.", "input.Length = 8  -> stackalloc"),
        ("ArrayPool<char>.Shared.Rent", "Large input: borrow an array from the shared pool instead of allocating a new one.", "(large input) rented array"),
        ("pendingSpace = length > 0", "Leading spaces: nothing has been written yet, so no space is owed.", "c = ' '\nlength = 0, pendingSpace = false"),
        ("buffer[length++] = c", "'a' is copied.", 'buffer = "a"\nlength = 1'),
        ("pendingSpace = length > 0", "Three spaces after 'a': each one just says 'a space is owed'. Once.", "pendingSpace = true"),
        ("buffer[length++] = ' '", "'b' arrives: pay the owed space first...", 'buffer = "a "'),
        ("buffer[length++] = c", "...then copy 'b'.", 'buffer = "a b"\nlength = 3'),
        ("new string(buffer[..length])", "The trailing space is owed but never paid. One string is allocated: the result.", 'returns "a b"'),
        ("finally", "Whatever happens, a rented array goes back to the pool.", "(large input) array returned"),
    ]
    why = [
        "The \"owed space\" trick handles leading, trailing and repeated whitespace with one flag and no special cases.",
        "`stackalloc` must stay small and bounded: the stack is about 1 MB and overflowing it kills the process. Hence the 256 limit and the pool for the rest.",
        "`try/finally` around a rented array is not optional: an array that is never returned drains the pool.",
    ]


class S15E5(Sol):
    title = "15 · Solution 5 · IsValidSlug"
    goal = 'Traced with  "my-post-2"  and  "My Post"'
    module, anchor = "15", "IsValidSlug("
    steps = [
        ("!slug.IsEmpty", "Checks run left to right and stop at the first false. An empty slug fails here, which also protects slug[0].", '"my-post-2": not empty'),
        ("slug[0] != '-'", "Must not start with a dash.", "'m': ok"),
        ("slug[^1] != '-'", "'^1' is the last character. Must not end with a dash.", "'2': ok"),
        ("ContainsAnyExcept", "Is there any character OUTSIDE the allowed set? One vectorised scan answers that.", '"my-post-2": none  -> true'),
        ("ContainsAnyExcept", "'M' and the space are not in the set.", '"My Post": found  -> false'),
    ]
    why = [
        "`SearchValues<char>` is created **once** (a static field) and pre-computes the fastest search strategy for that set, using SIMD instructions that examine many characters per step.",
        "A regular expression would work but is heavier for such a simple rule; a manual loop with `if` chains is slower and longer.",
        "The order of the `&&` checks matters: `slug[0]` on an empty span would throw.",
    ]
