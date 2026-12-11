# Solutions explained · 01 · Syntax refresh

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### FizzBuzz

*Traced with n = 9, then n = 15*

![Line-by-line walkthrough of FizzBuzz](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Build a pair of two remainders, then let switch pick the first pattern that matches it. | `n = 9`<br>`n % 3 = 0`<br>`n % 5 = 4`<br>`pair = (0, 4)` |
| 5 | (0, 0) needs BOTH remainders to be zero. For 9 the second is 4: no match. | `pair = (0, 4)`<br>`(0, 0)?  no` |
| 6 | (0, _): first is 0, and _ means 'anything'. Match. The result is "Fizz". | `pair = (0, 4)`<br>`(0, _)?  yes`<br>`result = "Fizz"` |
| 5 | Now n = 15: both remainders are 0, so the very first arm wins. | `n = 15`<br>`pair = (0, 0)`<br>`result = "FizzBuzz"` |
| 7 | (_, 0) catches numbers divisible by 5 only, such as 10. | `n = 10`<br>`pair = (1, 0)`<br>`result = "Buzz"` |
| 8 | The final _ matches everything else. The number becomes text. | `n = 7`<br>`pair = (1, 2)`<br>`result = "7"` |

**Why it is written this way**

- Arms are tried **top to bottom**, so the most specific case `(0, 0)` must come first. Put it last and 15 would answer "Fizz".
- A `switch` **expression** produces a value, so the whole method is a single `return`. There is no way to forget a `break` or a `return` in one branch.
- The compiler warns when the arms do not cover every possible input. The final `_` arm is what makes it complete.

## Exercise 2

### WordFrequency

*Traced with the input  "The cat the"*

![Line-by-line walkthrough of WordFrequency](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Start with an empty dictionary: it will map each word to how often it was seen. | `counts = { }` |
| 4 | Split cuts the text at spaces. RemoveEmptyEntries drops the empty pieces that double spaces would create. | `words = ["The", "cat", "the"]` |
| 6 | Lower-case the word so that "The" and "the" become the same key. | `word = "The"`<br>`key = "the"` |
| 7 | GetValueOrDefault gives the current count, or 0 if the key is new. Add 1 and store it. | `key = "the"`<br>`counts = { the: 1 }` |
| 7 | Second word, "cat": not in the dictionary yet, so 0 + 1. | `key = "cat"`<br>`counts = { the: 1, cat: 1 }` |
| 7 | Third word, "the": already there with 1, so it becomes 2. | `key = "the"`<br>`counts = { the: 2, cat: 1 }` |
| 9 | Return the finished dictionary. | `counts = { the: 2, cat: 1 }` |

**Why it is written this way**

- `counts[key]` on a missing key **throws** when you read it. `GetValueOrDefault(key)` returns 0 instead, which removes the need for an `if (counts.ContainsKey(key))` branch.
- `ToLowerInvariant` ignores the computer's language settings, so the result is the same on every machine.
- An empty text gives an empty array from `Split`, the loop never runs, and the empty dictionary is returned. No special case needed.

## Exercise 3

### TryParsePoint

*Traced with the input  "3, -4"*

![Line-by-line walkthrough of TryParsePoint](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The Try pattern: the return value says whether it worked, the result leaves through the out parameter. | `input = "3, -4"` |
| 3 | An out parameter MUST be assigned on every path. Assign the default first, then every early return is legal. | `point = (0, 0)` |
| 4 | No text at all? That is an expected failure: return false, do not throw. | `input is null?  no` |
| 6–7 | Split at the comma. Anything other than exactly two parts cannot be a point. | `parts = ["3", " -4"]`<br>`parts.Length = 2` |
| 8 | int.TryParse is itself a Try method. It accepts spaces around the number. If either part fails, we fail. | `x = 3`<br>`y = -4` |
| 10–11 | Both parsed: build the tuple, assign it to the out parameter, report success. | `point = (3, -4)`<br>`returns true` |

**Why it is written this way**

- Bad input from a user is normal, not exceptional. A `Try...` method lets the caller write `if (TryParsePoint(text, out var p))` instead of a `try`/`catch`.
- `||` stops at the first true condition. If the first number is invalid, the second `TryParse` is never called.
- `out var x` declares the variable right where it is filled, and it stays usable on the lines below.

## Exercise 4

### LastN

*Traced with xs = [10, 20, 30, 40, 50] and n = 2*

![Line-by-line walkthrough of LastN](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public static int[] LastN(int[] xs, int n)
{
    if (n <= 0) return [];
    return n >= xs.Length ? xs : xs[^n..];
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Zero or negative n: return an empty array. [] is a collection expression. | `n = 2`<br>`n <= 0?  no` |
| 4 | Asking for more items than exist? Then the whole array is the answer. | `xs.Length = 5`<br>`n >= 5?  no` |
| 4 | Otherwise slice. ^n counts from the END, and .. means 'up to the end'. | `xs[^2..]`<br>`= xs[3..5]`<br>`= [40, 50]` |

**Why it is written this way**

- `xs[^n..]` with `n` larger than the array would throw. The check `n >= xs.Length` in front of it is what makes the range safe.
- A range on an array creates a **new** array with copies of those items. The caller can change it without affecting the original.

## Exercise 5

### Swap

*Traced with a = 1 and b = 2*

![Line-by-line walkthrough of Swap](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public static void Swap<T>(ref T a, ref T b)
{
    (a, b) = (b, a);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | ref means: a and b are not copies. They ARE the caller's variables. | `caller: x = 1, y = 2`<br>`a is x,  b is y` |
| 3 | The right side is evaluated first, into a temporary pair. | `(b, a) = (2, 1)` |
| 3 | Then the pair is unpacked into a and b. Because they are refs, the caller's variables change. | `a = 2,  b = 1`<br>`caller: x = 2, y = 1` |

**Why it is written this way**

- Without `ref`, the method would swap two local copies and the caller would see nothing.
- The tuple assignment replaces the classic three lines with a temporary variable. The compiler generates the same thing.
- `<T>` makes it work for any type: the caller writes `Swap(ref x, ref y)` and `T` is worked out automatically.

## Exercise 6

### Truncate

*Traced with  "Hello world".Truncate(6)*

![Line-by-line walkthrough of Truncate](../media/sol6.gif)

<sub>[Open as a video](../media/sol6.mp4) to pause on any step.</sub>

```csharp
public static string Truncate(this string value, int maxLength)
{
    ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, 1);
    return value.Length <= maxLength ? value : value[..(maxLength - 1)] + "…";
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | 'this string value' makes it an extension method: it is called as if string had a Truncate method. | `value = "Hello world"`<br>`maxLength = 6` |
| 3 | Guard: a maximum below 1 makes no sense. Throw immediately, with a clear message. | `maxLength < 1?  no` |
| 4 | Short enough already? Return the text unchanged. | `value.Length = 11`<br>`11 <= 6?  no` |
| 4 | Otherwise keep maxLength - 1 characters and add the ellipsis, so the total is exactly maxLength. | `value[..5] = "Hello"`<br>`result = "Hello…"`<br>`result.Length = 6` |

**Why it is written this way**

- The ellipsis `…` is **one** character, so cutting at `maxLength - 1` keeps the result within the limit. Cutting at `maxLength` and then adding it is the classic off-by-one.
- `ArgumentOutOfRangeException.ThrowIfLessThan` is a one-line guard that produces a standard message including the parameter name.

## Exercise 7

### StockItem, part 1: creating it

*Traced with  new StockItem("Mug")*

![Line-by-line walkthrough of StockItem, part 1: creating it](../media/sol7a.gif)

<sub>[Open as a video](../media/sol7a.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3–7 | The constructor refuses a missing name. An object that exists is therefore always valid. | `name = "Mug"`<br>`Name = "Mug"` |
| 9 | Name has only 'get': it is set in the constructor and fixed for life. | `Name = "Mug"` |
| 10 | Quantity can be read by anyone, but 'private set' means only code INSIDE this class can change it. | `Name = "Mug"`<br>`Quantity = 0` |
| 12 | A computed property: no stored value. It is recalculated from Quantity on every read. | `Quantity = 0`<br>`IsInStock = false` |

**Why it is written this way**

- `private set` is the heart of it: outside code cannot write `item.Quantity = -5`. Every change goes through `Add` or `Remove`, where the rules are checked.
- `IsInStock` cannot get out of step with `Quantity`, because it is not stored anywhere.

### StockItem, part 2: changing it

*Traced with  Add(5), Remove(8), Remove(2)*

![Line-by-line walkthrough of StockItem, part 2: changing it](../media/sol7b.gif)

<sub>[Open as a video](../media/sol7b.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1–5 | Add(5): the guard on the first line rejects zero and negative amounts. Then the quantity grows. | `n = 5`<br>`Quantity = 5`<br>`IsInStock = true` |
| 9 | Remove(8): the same guard first. 8 is a positive number, so it passes. | `n = 8`<br>`Quantity = 5` |
| 10 | But 8 is more than we have. Throw, and leave the object exactly as it was. | `n = 8`<br>`Quantity = 5`<br>`throws InvalidOperationException` |
| 9–11 | Remove(2): passes both checks, so subtract. | `n = 2`<br>`Quantity = 3`<br>`IsInStock = true` |

**Why it is written this way**

- Two different exceptions on purpose: `ArgumentOutOfRangeException` says *the caller passed nonsense*; `InvalidOperationException` says *the request is fine in general, but not in the current state*.
- The check comes **before** the change. If a method throws, the object must still be in a valid state.
