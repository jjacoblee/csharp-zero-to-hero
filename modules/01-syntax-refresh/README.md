# 01 · Syntax refresh

**Level:** refresher · **Time:** 1–2 hours · **Prerequisites:** none

<!-- real-world:start -->
## Real-world example

**The situation.** You inherit the last contractor's data collector: one `Program.cs`, 3,000 lines,
written in a newer C# than the one you learned. Switch expressions, `?.`, `??=`, records, tuples and
`var` on every line. The plant manager needs one timeout changed by Friday.

**What goes wrong.** You read it like C# from 2012, guess what `x is { Length: > 0 }` means, and
change the wrong branch. Or you rewrite the parts you do not understand "in a style you know", and
the change is so big that nobody can review it.

**The solved pattern.** **Real code uses a small set of constructs over and over.** Learn to read
about twenty of them on sight (interpolated strings, pattern matching, tuples, records, `?.` and
`??`, collection expressions, local functions) and the 3,000 lines become ordinary code. Each
exercise drills a few of them on a task you meet every week: counting words, parsing a value safely,
keeping the last N readings.

**Interview version:** "Reverse a string without using any built-in functions."
**Job version:** read someone else's modern C# fast enough to change one line safely, and write new
code the next person can read.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

C# (say "see sharp") is a programming language. .NET is the toolbox and engine that runs it. You
write text files ending in `.cs`, the `dotnet` tool translates them into a program, and .NET runs
that program on Windows, macOS or Linux.

Three ideas carry most of this module:

- **Every value has a type, and the type is checked before the program runs.** A type says what
  kind of thing a value is: a whole number (`int`), text (`string`), true/false (`bool`). If you
  try to put text where a number is expected, the compiler refuses and tells you the line. Think
  of types as labelled boxes: a box labelled "number" only accepts numbers.
- **Code lives inside classes, and does its work in methods.** A *class* is a blueprint for a
  thing (a stock item, a customer). A *method* is a named action the thing can do (`Add`,
  `Remove`). Calling a method looks like `item.Add(5)`.
- **The compiler is on your side.** Most mistakes are caught when you build, with a message and a
  line number. Read the first error, fix it, build again.

```mermaid
flowchart LR
    A["You write<br/>Basics.cs"] --> B["dotnet build<br/>(the compiler checks types)"]
    B -- "errors: fix and retry" --> A
    B --> C["A program<br/>(.dll file)"]
    C --> D["dotnet test<br/>runs it and checks the answers"]
    D -- "red: read the message" --> A
    D --> E["Green ✓"]
```

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **variable** | a named place that holds a value: `var count = 3;` |
| **type** | what kind of value something is: `int`, `string`, `bool`, `List<int>` |
| **method** | a named block of code you can call, with inputs (parameters) and one output (return value) |
| **class** | a blueprint that bundles data (properties) with the methods that work on it |
| **property** | a named value on an object, like `item.Quantity`. It can be read-only from outside |
| **`static`** | belongs to the class itself, not to one object. You call it as `Basics.FizzBuzz(3)` |
| **`null`** | "no value here". Using it as if it were a value crashes, so C# makes you check |
| **exception** | an error object that is *thrown*; it stops the current work until some code *catches* it |
| **array / `List<T>`** | an ordered row of values. An array has a fixed length, a list can grow |
| **`Dictionary<K, V>`** | a lookup table: give it a key, get the value back, like a phone book |
| **tuple** | a few values travelling together: `(3, -4)` |

### How to read a line of C#

```csharp
public static string FizzBuzz(int n)
//  │      │      │      │      └─ input: one whole number, called n
//  │      │      │      └──────── the method's name
//  │      │      └─────────────── output: it gives back text
//  │      └────────────────────── belongs to the class, no object needed
//  └───────────────────────────── other code is allowed to call it
```

Statements end with `;`. Blocks are wrapped in `{ }`. Text goes in `"double quotes"`. `//` starts
a comment that the compiler ignores.

> The next section maps C# to TypeScript for readers who know it. If you do not, skip to
> **The four real differences**: everything you need is explained without it.
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> Most of this module works as shown: `var`, string interpolation, `?.` and `??`, LINQ, lambdas,
> tuples, `out var`. Not available in C# 7.3, the Framework's language level: file-scoped
> namespaces, global and implicit usings, top-level statements, raw string literals, collection
> expressions (`[1, 2, 3]`), `new()`, switch expressions, ranges (`a[1..^1]`). You write `namespace
> X { ... }` with braces, a `Main` method, and the usings at the top of every file.
>
> More: [module 22, .NET Framework for modern .NET developers](../22-dotnet-framework/README.md).

## The short version, for experienced developers

You already know how to program. This module only rebuilds the muscle memory: the same ideas you
use daily in TypeScript, spelled the C# way, plus the handful of places where the two languages
genuinely think differently.

## The 60-second map

| TypeScript | C# | Notes |
| --- | --- | --- |
| `const x = 1` / `let x = 1` | `var x = 1;` | `var` is inferred **and fixed**. `const` exists but only for compile-time constants. |
| `number` | `int`, `long`, `double`, `decimal` | `7 / 2 == 3`. Use `decimal` for money. |
| `string` template `` `${a}` `` | `$"{a}"` | Format inline: `$"{price:N2}"`. Raw strings: `"""..."""`. |
| `===` | `==` | No coercion exists, so there is only one equality operator. |
| `T[]` / `Array<T>` | `List<T>` (growable), `T[]` (fixed) | Literal for both: `[1, 2, 3]`. |
| `Map<K, V>` / object as map | `Dictionary<K, V>` | Indexer throws on a missing key. Use `TryGetValue`. |
| `Set<T>` | `HashSet<T>` | |
| `[...a, ...b]` | `[.. a, .. b]` | Two dots. |
| `arr.at(-1)`, `arr.slice(1, 3)` | `arr[^1]`, `arr[1..3]` | |
| `[a, b] as const` tuple | `(int A, string B)` | Real value type with named fields. |
| `x?.y ?? z` | `x?.y ?? z` | Identical. |
| `function f(a = 1)` | `void F(int a = 1)` | Named arguments too: `F(a: 2)`. |
| arrow `(x) => x * 2` | `x => x * 2` | Typed as `Func<int, int>`. |
| `interface` (structural) | `interface` (nominal) | A class must **declare** that it implements it. |
| getter/setter | property `{ get; set; }` | Properties are everywhere. Public fields are a smell. |
| `undefined` | does not exist | Only `null`, and the compiler tracks it (module 02). |
| `npm` / `package.json` | NuGet / `.csproj` | `dotnet add package X`. |
| `tsc` + `node` | `dotnet build` / `dotnet run` | Compiles to IL, JIT-compiled at runtime. |

## The four real differences

**1. Types are nominal, not structural.** In TS anything with the right shape fits. In C# a type
fits only if it says so:

```ts
interface Named { name: string }
const p = { name: "Ada", age: 36 };
const n: Named = p; // fine: shape matches
```

```csharp
interface INamed { string Name { get; } }
class Person { public string Name { get; set; } = ""; }
INamed n = new Person(); // CS0266: Person never said ": INamed"
```

**2. Types exist at runtime.** TS types are erased. C# types are real objects: `x is string`,
`typeof(T)`, `List<int>` and `List<string>` are different runtime types, and reflection can inspect
all of it. This is what makes dependency injection containers, serializers and EF Core possible
without decorators-plus-metadata tricks.

**3. Value types vs reference types.** A `class` behaves like a JS object: variables hold a
reference. A `struct` (and `int`, `bool`, `DateTime`, tuples...) is copied on assignment and lives
inline. You choose per type. See `Value_types_copy_reference_types_share` in the examples.

**4. Everything lives in a type.** No free functions, no module-level variables. Helpers go in a
`static class`. Namespaces group types; they are not files and not modules (`namespace A.B;` at the
top of a file applies to the whole file).

## Modern C# you may have missed in five years

- **Top-level statements** (C# 9): `Program.cs` can be just code, no `class Program { static void Main }`.
- **File-scoped namespaces** (C# 10): `namespace X;` instead of a wrapping block.
- **Global and implicit usings** (C# 10): `System`, `System.Linq`, `System.Collections.Generic`... are imported for you.
- **Records** (C# 9), **`init`** and **`required`** members (C# 9/11): module 02.
- **Raw string literals** (C# 11): `"""..."""`.
- **Primary constructors on classes** (C# 12): `class Service(ILogger log) { }`. You will see them all over DI code.
- **Collection expressions** (C# 12): `[1, 2, .. rest]` for arrays, lists, spans.
- **`params` collections** (C# 13), **`field` keyword** and **extension members** (C# 14).
- **`.slnx`**: the solution file at the repo root is now small readable XML.

## Run it

```bash
# The tour: small experiments, all green
dotnet test --project modules/01-syntax-refresh --filter-namespace "*.Examples"

# Your exercises (red until you implement them)
dotnet test --project modules/01-syntax-refresh --filter-namespace "*.Tests"
```

## Exercises, step by step

Open `Exercises/Basics.cs` and replace every `throw new NotImplementedException("TODO")` with working code. That line is a placeholder that fails on purpose.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `FizzBuzz`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Given one whole number, return a piece of text. If the number divides evenly by 3 return `"Fizz"`, by 5 return `"Buzz"`, by both return `"FizzBuzz"`, and otherwise return the number itself as text.

**New ideas you will use**

- `%` is the remainder operator: `10 % 3` is `1`, and `9 % 3` is `0`. A remainder of 0 means "divides evenly".
- A **switch expression** picks one result from a list of patterns. `_` is the wildcard that matches anything.
- A **tuple** `(a, b)` lets you test two values in one go.

**A plan in plain words**

1. Work out the two remainders, `n % 3` and `n % 5`.
2. Decide which of the four cases you are in.
3. Return the text for that case. For the last case turn the number into text with `n.ToString()`.

<details>
<summary>Hint 1</summary>

You can do it with plain `if` statements first. Check "both" before "only 3" and "only 5", or 15 will wrongly answer `"Fizz"`.

</details>

<details>
<summary>Hint 2</summary>

The switch version: `return (n % 3, n % 5) switch { (0, 0) => "FizzBuzz", (0, _) => ..., (_, 0) => ..., _ => ... };`

</details>

**Common mistakes**

- Putting the `(0, _)` row above `(0, 0)`. Rows are tried from the top and the first match wins.
- Returning `n` where text is expected. An `int` is not a `string`; convert it.

**Check it:** `make test M=01 EX=1` &nbsp;·&nbsp; Windows: `.\course test 01 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `WordFrequency`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Given a sentence, return a lookup table that says how many times each word appears. `"The cat the hat"` gives `the → 2`, `cat → 1`, `hat → 1`. Upper and lower case count as the same word.

**New ideas you will use**

- `text.Split(' ', StringSplitOptions.RemoveEmptyEntries)` cuts text into words and drops the empty pieces that double spaces would create.
- `word.ToLowerInvariant()` gives the lower-case version.
- `Dictionary<string, int>` maps a word to its count.

**A plan in plain words**

1. Create an empty dictionary.
2. Loop over the words with `foreach`.
3. For each word, make it lower-case, look up its current count (0 if it is new), and store that count plus one.
4. Return the dictionary.

<details>
<summary>Hint 1</summary>

Reading a missing key with `counts[key]` throws an exception. Use `counts.GetValueOrDefault(key)`, which gives `0` when the key is not there.

</details>

<details>
<summary>Hint 2</summary>

The whole loop body can be `counts[key] = counts.GetValueOrDefault(key) + 1;`

</details>

**Common mistakes**

- Forgetting `RemoveEmptyEntries`, which makes `""` show up as a word when the text has extra spaces.
- Lower-casing when you read but not when you write, so `"The"` and `"the"` end up as two keys.

**Check it:** `make test M=01 EX=2` &nbsp;·&nbsp; Windows: `.\course test 01 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · `TryParsePoint`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Turn text like `"3,-4"` into a pair of numbers `(3, -4)`. The input may be wrong (`null`, `"hello"`, `"1,2,3"`), and wrong input is normal here, so the method must not crash. It returns `true` and the point when it worked, or `false` when it did not.

**New ideas you will use**

- The **Try pattern**: the return value is a `bool` for "did it work?", and the real result comes back through an `out` parameter.
- An `out` parameter is an extra output. The method **must** assign it before returning.
- `int.TryParse(text, out var number)` is the built-in version of the same pattern for one number.

**A plan in plain words**

1. Set `point = default;` first, so it has a value on every path.
2. If the input is `null`, return `false`.
3. Split on `','`. If you do not get exactly two parts, return `false`.
4. Try to parse both parts as `int`. If either fails, return `false`.
5. Assign `point = (x, y);` and return `true`.

<details>
<summary>Hint 1</summary>

`int.TryParse` already ignores spaces around the number, so `" 3 , -4 "` works without trimming.

</details>

<details>
<summary>Hint 2</summary>

You can chain the two parses: `if (!int.TryParse(parts[0], out var x) || !int.TryParse(parts[1], out var y)) return false;`

</details>

**Common mistakes**

- Using `int.Parse`, which throws on bad input. The tests expect `false`, not an exception.
- Forgetting the `null` case. `string?` (with the question mark) means the caller is allowed to pass `null`.

**Check it:** `make test M=01 EX=3` &nbsp;·&nbsp; Windows: `.\course test 01 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · `LastN`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Return the last `n` items of an array. `LastN([10, 20, 30, 40, 50], 2)` gives `[40, 50]`. Asking for more than there are gives everything, and asking for zero or fewer gives an empty array.

**New ideas you will use**

- **Indexes from the end**: `xs[^1]` is the last item, `xs[^2]` the one before it.
- **Ranges**: `xs[1..3]` takes items 1 and 2 (the end is not included). `xs[^2..]` means "from 2 before the end, to the end".
- `[]` is an empty array.

**A plan in plain words**

1. If `n` is zero or negative, return an empty array.
2. If `n` is at least the array's length, return the whole array.
3. Otherwise return the range that starts `n` from the end.

<details>
<summary>Hint 1</summary>

The range you need is `xs[^n..]`.

</details>

**Common mistakes**

- Skipping the edge cases. `xs[^6..]` on a five-item array throws `ArgumentOutOfRangeException`.

**Check it:** `make test M=01 EX=4` &nbsp;·&nbsp; Windows: `.\course test 01 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · `Swap<T>`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Exchange the values of two variables that belong to the caller. After `Swap(ref a, ref b)`, `a` holds what `b` had and the other way round.

**New ideas you will use**

- Normally a method receives a **copy** of each argument, so changing it inside the method changes nothing outside. `ref` passes the variable itself.
- `<T>` makes the method **generic**: it works for any type, as long as both variables have the same one.
- Tuple assignment swaps in one line.

**A plan in plain words**

1. Assign both variables at once from a tuple with the two values in the opposite order.

<details>
<summary>Hint 1</summary>

`(a, b) = (b, a);`

</details>

**Common mistakes**

- Writing `a = b; b = a;`. After the first statement the old value of `a` is gone, so both end up equal. (The classic fix is a temporary variable. The tuple does it for you.)

**Check it:** `make test M=01 EX=5` &nbsp;·&nbsp; Windows: `.\course test 01 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · `Truncate`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

Shorten text to at most `maxLength` characters. When something had to be cut, the last character becomes an ellipsis `…` so the reader can see it. `"hello world".Truncate(8)` gives `"hello w…"`, and short text comes back unchanged.

**New ideas you will use**

- An **extension method** is a `static` method whose first parameter is marked `this`. You can then call it as if it belonged to the type: `text.Truncate(8)`.
- `value[..5]` is the first five characters (a range on a string).
- A **guard clause** rejects impossible input at the top of the method by throwing an exception.

**A plan in plain words**

1. If `maxLength` is less than 1, throw `ArgumentOutOfRangeException`.
2. If the text already fits, return it as it is.
3. Otherwise take the first `maxLength - 1` characters and add `"…"`.

<details>
<summary>Hint 1</summary>

The guard is one line: `ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, 1);`

</details>

<details>
<summary>Hint 2</summary>

`value.Length <= maxLength ? value : value[..(maxLength - 1)] + "…"`

</details>

**Common mistakes**

- Cutting at `maxLength` and then adding the ellipsis, which makes the result one character too long.
- Typing three dots `...` where the test expects the single character `…`. Copy it from the exercise comment.

**Check it:** `make test M=01 EX=6` &nbsp;·&nbsp; Windows: `.\course test 01 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

### Exercise 7 · `StockItem`

![Animated explanation of exercise 7](media/ex7.gif)

<sub>Too fast? [Open the same clip as a video](media/ex7.mp4) that you can pause and step through.</sub>

Write a small class that tracks how many of a product are in stock. The important part is that the object can never get into an impossible state: no blank name, no negative quantity, no removing more than there is.

**New ideas you will use**

- A **constructor** runs when the object is created with `new StockItem("Widget")`. It is where you check the starting values.
- `{ get; }` is a property that can only be set in the constructor. `{ get; private set; }` can be read by anyone but changed only inside the class.
- `public bool IsInStock => Quantity > 0;` is a **computed** property: it has no storage, it is worked out each time.

**A plan in plain words**

1. In the constructor, reject a blank name, then store it.
2. `Add(n)`: reject `n` that is zero or negative, then increase `Quantity`.
3. `Remove(n)`: reject `n` that is zero or negative, reject `n` larger than `Quantity`, then decrease it.

<details>
<summary>Hint 1</summary>

The framework has ready-made guards: `ArgumentException.ThrowIfNullOrWhiteSpace(name);` and `ArgumentOutOfRangeException.ThrowIfNegativeOrZero(n);`

</details>

<details>
<summary>Hint 2</summary>

The "not enough stock" case is not a bad argument, it is a wrong moment to ask: `throw new InvalidOperationException($"Only {Quantity} in stock.");`

</details>

**Common mistakes**

- Changing `Quantity` before checking. Check first, change last, so a rejected call leaves the object untouched.
- Making the setter `public`. Then any code can write `item.Quantity = -5` and your rules mean nothing.

**Check it:** `make test M=01 EX=7` &nbsp;·&nbsp; Windows: `.\course test 01 7`

**Solution explained:** passed, or truly stuck? [Watch exercise 7 solved line by line](Solutions/README.md#exercise-7).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- `int` overflow wraps silently. Financial or counter code near limits needs `checked` or `long`.
- `string` concatenation in a loop allocates a new string each time. Use `StringBuilder` or `string.Join`.
- Culture matters: `1234.5.ToString()` prints `1234,5` on a German server. Use
  `CultureInfo.InvariantCulture` (or `ToUpperInvariant`, `StringComparison.Ordinal`) for anything
  that is not shown to a human.
- Prefer `IReadOnlyList<T>` / `IEnumerable<T>` in public signatures, concrete `List<T>` inside.
