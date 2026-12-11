from lib import *


class S01E1(Sol):
    title = "01 · Solution 1 · FizzBuzz"
    goal = "Traced with n = 9, then n = 15"
    module, anchor = "01", "FizzBuzz("
    steps = [
        (2, "Build a pair of two remainders, then let switch pick the first pattern that matches it.", "n = 9\nn % 3 = 0\nn % 5 = 4\npair = (0, 4)"),
        (4, "(0, 0) needs BOTH remainders to be zero. For 9 the second is 4: no match.", "pair = (0, 4)\n(0, 0)?  no"),
        (5, "(0, _): first is 0, and _ means 'anything'. Match. The result is \"Fizz\".", "pair = (0, 4)\n(0, _)?  yes\nresult = \"Fizz\""),
        (4, "Now n = 15: both remainders are 0, so the very first arm wins.", "n = 15\npair = (0, 0)\nresult = \"FizzBuzz\""),
        (6, "(_, 0) catches numbers divisible by 5 only, such as 10.", "n = 10\npair = (1, 0)\nresult = \"Buzz\""),
        (7, "The final _ matches everything else. The number becomes text.", "n = 7\npair = (1, 2)\nresult = \"7\""),
    ]
    why = [
        "Arms are tried **top to bottom**, so the most specific case `(0, 0)` must come first. Put it last and 15 would answer \"Fizz\".",
        "A `switch` **expression** produces a value, so the whole method is a single `return`. There is no way to forget a `break` or a `return` in one branch.",
        "The compiler warns when the arms do not cover every possible input. The final `_` arm is what makes it complete.",
    ]


class S01E2(Sol):
    title = "01 · Solution 2 · WordFrequency"
    goal = 'Traced with the input  "The cat the"'
    module, anchor = "01", "WordFrequency("
    steps = [
        (2, "Start with an empty dictionary: it will map each word to how often it was seen.", "counts = { }"),
        (3, "Split cuts the text at spaces. RemoveEmptyEntries drops the empty pieces that double spaces would create.", 'words = ["The", "cat", "the"]'),
        (5, "Lower-case the word so that \"The\" and \"the\" become the same key.", 'word = "The"\nkey = "the"'),
        (6, "GetValueOrDefault gives the current count, or 0 if the key is new. Add 1 and store it.", 'key = "the"\ncounts = { the: 1 }'),
        (6, "Second word, \"cat\": not in the dictionary yet, so 0 + 1.", 'key = "cat"\ncounts = { the: 1, cat: 1 }'),
        (6, "Third word, \"the\": already there with 1, so it becomes 2.", 'key = "the"\ncounts = { the: 2, cat: 1 }'),
        (8, "Return the finished dictionary.", "counts = { the: 2, cat: 1 }"),
    ]
    why = [
        "`counts[key]` on a missing key **throws** when you read it. `GetValueOrDefault(key)` returns 0 instead, which removes the need for an `if (counts.ContainsKey(key))` branch.",
        "`ToLowerInvariant` ignores the computer's language settings, so the result is the same on every machine.",
        "An empty text gives an empty array from `Split`, the loop never runs, and the empty dictionary is returned. No special case needed.",
    ]


class S01E3(Sol):
    title = "01 · Solution 3 · TryParsePoint"
    goal = 'Traced with the input  "3, -4"'
    module, anchor = "01", "TryParsePoint("
    steps = [
        (0, "The Try pattern: the return value says whether it worked, the result leaves through the out parameter.", 'input = "3, -4"'),
        (2, "An out parameter MUST be assigned on every path. Assign the default first, then every early return is legal.", "point = (0, 0)"),
        (3, "No text at all? That is an expected failure: return false, do not throw.", "input is null?  no"),
        ((5, 6), "Split at the comma. Anything other than exactly two parts cannot be a point.", 'parts = ["3", " -4"]\nparts.Length = 2'),
        (7, "int.TryParse is itself a Try method. It accepts spaces around the number. If either part fails, we fail.", "x = 3\ny = -4"),
        ((9, 10), "Both parsed: build the tuple, assign it to the out parameter, report success.", "point = (3, -4)\nreturns true"),
    ]
    why = [
        "Bad input from a user is normal, not exceptional. A `Try...` method lets the caller write `if (TryParsePoint(text, out var p))` instead of a `try`/`catch`.",
        "`||` stops at the first true condition. If the first number is invalid, the second `TryParse` is never called.",
        "`out var x` declares the variable right where it is filled, and it stays usable on the lines below.",
    ]


class S01E4(Sol):
    title = "01 · Solution 4 · LastN"
    goal = "Traced with xs = [10, 20, 30, 40, 50] and n = 2"
    module, anchor = "01", "LastN("
    steps = [
        (2, "Zero or negative n: return an empty array. [] is a collection expression.", "n = 2\nn <= 0?  no"),
        (3, "Asking for more items than exist? Then the whole array is the answer.", "xs.Length = 5\nn >= 5?  no"),
        (3, "Otherwise slice. ^n counts from the END, and .. means 'up to the end'.", "xs[^2..]\n= xs[3..5]\n= [40, 50]"),
    ]
    why = [
        "`xs[^n..]` with `n` larger than the array would throw. The check `n >= xs.Length` in front of it is what makes the range safe.",
        "A range on an array creates a **new** array with copies of those items. The caller can change it without affecting the original.",
    ]


class S01E5(Sol):
    title = "01 · Solution 5 · Swap"
    goal = "Traced with a = 1 and b = 2"
    module, anchor = "01", "Swap<T>("
    steps = [
        (0, "ref means: a and b are not copies. They ARE the caller's variables.", "caller: x = 1, y = 2\na is x,  b is y"),
        (2, "The right side is evaluated first, into a temporary pair.", "(b, a) = (2, 1)"),
        (2, "Then the pair is unpacked into a and b. Because they are refs, the caller's variables change.", "a = 2,  b = 1\ncaller: x = 2, y = 1"),
    ]
    why = [
        "Without `ref`, the method would swap two local copies and the caller would see nothing.",
        "The tuple assignment replaces the classic three lines with a temporary variable. The compiler generates the same thing.",
        "`<T>` makes it work for any type: the caller writes `Swap(ref x, ref y)` and `T` is worked out automatically.",
    ]


class S01E6(Sol):
    title = "01 · Solution 6 · Truncate"
    goal = 'Traced with  "Hello world".Truncate(6)'
    module, anchor = "01", "Truncate("
    steps = [
        (0, "'this string value' makes it an extension method: it is called as if string had a Truncate method.", 'value = "Hello world"\nmaxLength = 6'),
        (2, "Guard: a maximum below 1 makes no sense. Throw immediately, with a clear message.", "maxLength < 1?  no"),
        (3, "Short enough already? Return the text unchanged.", "value.Length = 11\n11 <= 6?  no"),
        (3, "Otherwise keep maxLength - 1 characters and add the ellipsis, so the total is exactly maxLength.", 'value[..5] = "Hello"\nresult = "Hello…"\nresult.Length = 6'),
    ]
    why = [
        "The ellipsis `…` is **one** character, so cutting at `maxLength - 1` keeps the result within the limit. Cutting at `maxLength` and then adding it is the classic off-by-one.",
        "`ArgumentOutOfRangeException.ThrowIfLessThan` is a one-line guard that produces a standard message including the parameter name.",
    ]


class S01E7a(Sol):
    title = "01 · Solution 7 · StockItem, part 1: creating it"
    goal = 'Traced with  new StockItem("Mug")'
    module, anchor, rows = "01", "class StockItem", (0, 11)
    steps = [
        ((2, 6), "The constructor refuses a missing name. An object that exists is therefore always valid.", 'name = "Mug"\nName = "Mug"'),
        (8, "Name has only 'get': it is set in the constructor and fixed for life.", 'Name = "Mug"'),
        (9, "Quantity can be read by anyone, but 'private set' means only code INSIDE this class can change it.", 'Name = "Mug"\nQuantity = 0'),
        (11, "A computed property: no stored value. It is recalculated from Quantity on every read.", "Quantity = 0\nIsInStock = false"),
    ]
    why = [
        "`private set` is the heart of it: outside code cannot write `item.Quantity = -5`. Every change goes through `Add` or `Remove`, where the rules are checked.",
        "`IsInStock` cannot get out of step with `Quantity`, because it is not stored anywhere.",
    ]


class S01E7b(Sol):
    title = "01 · Solution 7 · StockItem, part 2: changing it"
    goal = "Traced with  Add(5), Remove(8), Remove(2)"
    module, anchor, rows = "01", "class StockItem", (13, 24)
    steps = [
        ((0, 4), "Add(5): the guard on the first line rejects zero and negative amounts. Then the quantity grows.", "n = 5\nQuantity = 5\nIsInStock = true"),
        (8, "Remove(8): the same guard first. 8 is a positive number, so it passes.", "n = 8\nQuantity = 5"),
        (9, "But 8 is more than we have. Throw, and leave the object exactly as it was.", "n = 8\nQuantity = 5\nthrows InvalidOperationException"),
        ((8, 10), "Remove(2): passes both checks, so subtract.", "n = 2\nQuantity = 3\nIsInStock = true"),
    ]
    why = [
        "Two different exceptions on purpose: `ArgumentOutOfRangeException` says *the caller passed nonsense*; `InvalidOperationException` says *the request is fine in general, but not in the current state*.",
        "The check comes **before** the change. If a method throws, the object must still be in a valid state.",
    ]
