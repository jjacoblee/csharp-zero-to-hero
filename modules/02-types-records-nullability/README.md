# 02 · Types, records, nullability and pattern matching

**Level:** refresher → intermediate · **Time:** 2 hours · **Prerequisites:** 01

<!-- real-world:start -->
## Real-world example

**The situation.** At 2 a.m. the label printing service stops with a `NullReferenceException` in
`PrintJob.Build`. The order had no customer row yet, because the ERP sync was ten minutes behind.
The null travelled through four methods before anything touched it.

**What goes wrong.** In old C# any reference can be null, and nothing tells you which ones are meant
to be. So people add `if (x != null)` everywhere, or nowhere. Money kept in a `double` drifts by a
cent. A status kept in a string arrives as `"Relased"`.

**The solved pattern.** **Make the type say what is allowed.** Nullable reference types mark what
may be missing, so the compiler warns you in the editor instead of the printer stopping at night.
Records give values that cannot change halfway through a job. `decimal` holds money exactly. Pattern
matching makes you handle every shape. Exercises 1 and 6 build records, 3 is pattern matching, 4 and
5 handle missing values, and 7 is the flags enum that PLC status words use too.

**Interview version:** "What is the difference between a struct and a class?"
**Job version:** design your types so a missing customer is a warning on your screen, not a stopped
printer at 2 a.m.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

A **type** is a description of a kind of value: what data it holds and what you can do with it.
This module is about designing your own types well, so that wrong programs do not compile.

Four ideas:

- **Records are for data.** A `record` is a type whose whole job is to carry values, like a row
  on a form. Two records with the same values are equal, the way two 10-euro notes are worth the
  same even though they are different pieces of paper.
- **Classes are for things with identity and behaviour.** Two customers named "Ada" are still two
  different customers. A class instance is equal only to itself unless you say otherwise.
- **`null` means "nothing here".** `string?` (with a question mark) says "text, or nothing".
  Plain `string` says "always text". The compiler follows every path through your code and warns
  you where "nothing" could sneak in and crash.
- **Pattern matching asks questions about a value's shape.** "Is it a circle? Is it a positive
  number? Is it a list with exactly one item?" and gives you the answer and the parts in one step.

```mermaid
flowchart TD
    Q{"What are you modelling?"}
    Q -- "plain data: a price, a point, a DTO" --> R["record<br/>equal by value, copy with 'with'"]
    Q -- "a thing with identity and rules" --> C["class<br/>equal by reference, guards its state"]
    Q -- "a tiny value, millions of them" --> S["readonly record struct<br/>stored inline, copied on assignment"]
    Q -- "a fixed set of named choices" --> E["enum<br/>([Flags] when choices combine)"]
```

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **record** | a type for data; equality compares the values inside |
| **immutable** | cannot be changed after it is created. To "change" it you make a new copy |
| **`with`** | makes a copy of a record with a few fields replaced |
| **value type / reference type** | a value type (`int`, `struct`) is copied when assigned; a reference type (`class`) is shared, both variables point at the same object |
| **nullable (`T?`)** | "a `T`, or nothing". The compiler makes you handle the "nothing" case |
| **`?.`** | "if the left side is null, stop and give null; otherwise carry on" |
| **`??`** | "use the left side, unless it is null, then use the right side" |
| **pattern** | a shape to test a value against: a type, a comparison, a property, a list layout |
| **switch expression** | picks one result by trying patterns from top to bottom |
| **enum** | a named set of constants, e.g. `Priority.High` |
| **flags enum** | an enum where each member is one bit, so several can be combined in one value |

How nullability flows through a method:

```mermaid
flowchart LR
    A["string? name<br/>(maybe null)"] --> B{"name is null?"}
    B -- yes --> C["handle it:<br/>return, default, throw"]
    B -- no --> D["from here on the compiler<br/>treats name as string"]
```
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> This module changes the most at the language level. Records, `init`, `with`, `required`, nullable
> reference types (`string?`), switch expressions and property patterns all came after C# 7.3. On
> Framework you write immutable classes with value equality by hand and use the `switch` statement
> with type patterns. [Module 22](../22-dotnet-framework/README.md), exercises 1 and 2, does exactly
> that. Null safety is discipline plus guard clauses, since the compiler does not help.

## The short version, for experienced developers

Most of what changed in C# while you were away is in this module. Modern C# code is built from
small immutable records, tracked nullability and `switch` expressions, and it reads much closer to
the TypeScript you write today than to the C# you left.

## TypeScript → C#

| TypeScript | C# |
| --- | --- |
| `type Point = Readonly<{ x: number; y: number }>` | `record Point(int X, int Y);` |
| `{ ...p, y: 9 }` | `p with { Y = 9 }` |
| deep-equal helper | records have value equality built in |
| `string \| null` with `strictNullChecks` | `string?` with `<Nullable>enable</Nullable>` |
| `x!` non-null assertion | `x!` (same, and just as dangerous) |
| discriminated union + `switch (x.kind)` | sealed record hierarchy + `switch` expression |
| type guard `typeof x === "string"` | `x is string s` |
| string literal union `"draft" \| "published"` | `enum Status { Draft, Published }` |
| required vs optional props (`name: string`, `age?: number`) | `required string Name { get; init; }` vs a defaulted property |

## Choosing a kind of type

| You want | Use | Why |
| --- | --- | --- |
| A DTO, message, value object, event | `record` | Immutable, value equality, `with`, free `ToString` |
| A tiny value (id, money, coordinate) on a hot path | `readonly record struct` | Same, without a heap allocation |
| An entity with identity and behaviour (EF entity, service) | `class` | Reference identity is what you mean |
| A contract | `interface` | Nominal: implementers must declare it |

## Nullable reference types

`string` means "never null", `string?` means "may be null", and the compiler does flow analysis
exactly like `strictNullChecks`. Two things are different from TypeScript:

1. Violations are **warnings**, not errors (many teams add `<TreatWarningsAsErrors>` or at least
   `<WarningsAsErrors>nullable</WarningsAsErrors>`).
2. It is **compile-time only**. Data coming from JSON, a database or an older library can still
   put `null` in a `string`. Validate at the boundaries.

`int?` is something else entirely: `Nullable<int>`, a runtime struct with `HasValue` and `Value`.

## Pattern matching cheat sheet

```csharp
x is null                         // null check that ignores overloaded ==
x is not null
x is string s                     // type test + variable
x is { Length: > 3 }              // property pattern
x is > 0 and < 10                 // relational + logical
x is [var first, .., var last]    // list pattern
x is Order { Customer.Tier: Tier.Gold, Total: > 100 } // nested

var label = order switch
{
    { Status: Status.Paid, Total: > 1000 } => "big spender",
    { Status: Status.Paid }                => "paid",
    { Status: Status.Cancelled }           => "cancelled",
    _                                      => "open",
};
```

## The missing feature: union types

C# still has no `A | B`. The idiom is an `abstract record` base with `sealed` derived records, and a
`switch` with a `_ =>` arm that throws. The compiler cannot prove exhaustiveness for class
hierarchies the way TS does for unions, so that default arm is your safety net. (It can for enums
and `bool`.) Module 06 builds a `Result<T>` on this idea.

## Run it

```bash
dotnet test --project modules/02-types-records-nullability --filter-namespace "*.Examples"
dotnet test --project modules/02-types-records-nullability --filter-namespace "*.Tests"
```

## Exercises, step by step

Open `Exercises/Types.cs`. The records and enums are already declared; you fill in the method bodies.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `Money`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Money is an amount plus a currency, for example 10.00 EUR. You add the ability to add two amounts, the rule that you cannot add different currencies, and a shortcut for "zero of this currency".

**New ideas you will use**

- A **positional record** `record Money(decimal Amount, string Currency)` gives you a constructor, properties and value equality in one line.
- `decimal` is the number type for money. `0m` is a decimal zero (the `m` suffix means "money").
- An **operator** is a static method with a special name, so that `a + b` works on your own type.

**A plan in plain words**

1. `Zero(currency)`: return a new `Money` with amount `0m`.
2. `Add(other)`: if the currencies differ, throw `InvalidOperationException`. Otherwise return a new `Money` with the two amounts added.
3. `operator +`: call `Add`.

<details>
<summary>Hint 1</summary>

`return this with { Amount = Amount + other.Amount };` copies this record and replaces only the amount.

</details>

<details>
<summary>Hint 2</summary>

The operator is one line: `return left.Add(right);`

</details>

**Common mistakes**

- Changing `Amount` in place. Records declared this way are immutable, and the tests check the original is unchanged.
- Using `double` for money. `0.1 + 0.2` is not exactly `0.3` in `double`. It is in `decimal`.

**Check it:** `make test M=02 EX=1` &nbsp;·&nbsp; Windows: `.\course test 02 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `Geometry.Area`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Work out the area of a shape. There are three kinds (circle, rectangle, triangle) and each has its own formula. You pick the formula by asking which kind you were given.

**New ideas you will use**

- A **type pattern** `Circle c` asks "is this a Circle?" and, if so, gives you the value as `c`.
- `abstract record Shape` cannot be created itself. It exists so the three real shapes share a common name.
- `Math.PI` is the constant π.

**A plan in plain words**

1. Start with `return shape switch { ... };`
2. Add one row per shape with its formula.
3. Add a last row `_ =>` that throws `ArgumentException` for anything unexpected.

<details>
<summary>Hint 1</summary>

`Circle c => Math.PI * c.Radius * c.Radius,`

</details>

<details>
<summary>Hint 2</summary>

You can also pull the parts out directly: `Rectangle(var w, var h) => w * h,`

</details>

**Common mistakes**

- Returning `0` for an unknown shape. A wrong number travels silently through a program. An exception stops at the cause.

**Check it:** `make test M=02 EX=2` &nbsp;·&nbsp; Windows: `.\course test 02 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · `Patterns.Describe`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Given absolutely any value, return a short description of it. This is a tour of the kinds of pattern C# has, in one expression. The exercise comment lists the nine cases in order.

**New ideas you will use**

- **Constant pattern**: `null`.
- **Relational pattern**: `> 0`. Combine with `and`: `int and > 0`.
- **Property pattern**: `string { Length: 0 }` matches a string whose `Length` is 0.
- **List pattern**: `[]` is empty, `[var x]` has exactly one item, `[var first, .., var last]` has two or more with anything in between.

**A plan in plain words**

1. Write one row per case, in the order the comment gives them.
2. End with `_ => "unknown"`.

<details>
<summary>Hint 1</summary>

The first rows: `null => "null", int and > 0 => "positive int", int => "non-positive int",`

</details>

<details>
<summary>Hint 2</summary>

The list rows need the type too, because the input is `object?`: `int[] and [var x] => $"single:{x}",`

</details>

**Common mistakes**

- Putting a general row above a specific one (`int` above `int and > 0`). The compiler often warns that the lower row can never match. Read that warning.

**Check it:** `make test M=02 EX=3` &nbsp;·&nbsp; Windows: `.\course test 02 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · `Nulls.CityOf`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

A person may have an address, and an address may have a city. Return the city, or the text `"Unknown"` if anything along the way is missing, including the person.

**New ideas you will use**

- `?.` (null-conditional): `person?.Address` is `null` when `person` is `null`, with no crash.
- `??` (null-coalescing): `a ?? b` is `a` unless it is `null`, then `b`.

**A plan in plain words**

1. Chain from person to address to city with `?.`.
2. Put `?? "Unknown"` at the end.

<details>
<summary>Hint 1</summary>

`return person?.Address?.City ?? "Unknown";`

</details>

**Common mistakes**

- Writing `person.Address.City`. It compiles with a warning and crashes with `NullReferenceException` at runtime. The warning was the compiler telling you.

**Check it:** `make test M=02 EX=4` &nbsp;·&nbsp; Windows: `.\course test 02 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · `Nulls.NameLengths`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

You get a list of names where some entries are missing (`null`) or blank. Return the length of each real name, in the same order.

**New ideas you will use**

- `IEnumerable<string?>` is "a sequence of text-or-null".
- `string.IsNullOrWhiteSpace(name)` is `true` for `null`, `""` and `"   "`. After you test it, the compiler knows `name` is not null on the other branch.

**A plan in plain words**

1. Make an empty `List<int>`.
2. Loop over the names. Skip the null or blank ones.
3. Add the length of each remaining name and return the list.

<details>
<summary>Hint 1</summary>

`if (!string.IsNullOrWhiteSpace(name)) result.Add(name.Length);`

</details>

<details>
<summary>Hint 2</summary>

The LINQ version (module 03): `names.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n!.Length).ToList()`

</details>

**Common mistakes**

- Silencing the warning with `name!.Length` without checking. `!` tells the compiler "trust me". It does not make the value non-null.

**Check it:** `make test M=02 EX=5` &nbsp;·&nbsp; Windows: `.\course test 02 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · `Hr.Promote`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

Promote an employee: level up by one, salary up by 10%. Return a new `Employee` and leave the one you were given exactly as it was.

**New ideas you will use**

- `with` creates a copy of a record and replaces the properties you list.
- `1.10m` is a decimal literal. Multiplying a `decimal` by a `double` (`1.10`) does not compile.

**A plan in plain words**

1. Return `employee with { ... }` naming the two properties that change.

<details>
<summary>Hint 1</summary>

`return employee with { Level = employee.Level + 1, Salary = employee.Salary * 1.10m };`

</details>

**Common mistakes**

- Forgetting the `m` on `1.10m` and then "fixing" the compile error by casting to `double`, which brings rounding errors into salaries.

**Check it:** `make test M=02 EX=6` &nbsp;·&nbsp; Windows: `.\course test 02 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

### Exercise 7 · `Access.HasAll` and `Revoke`

![Animated explanation of exercise 7](media/ex7.gif)

<sub>Too fast? [Open the same clip as a video](media/ex7.mp4) that you can pause and step through.</sub>

Permissions are stored as flags: `Read = 1`, `Write = 2`, `Delete = 4`, `Admin = 8`. Each is one bit, so a single number can hold any combination. Write a check for "has all of these" and a way to remove some.

**New ideas you will use**

- `|` (OR) combines flags: `Read | Write` is `3`.
- `&` (AND) keeps only the bits set on both sides.
- `~` (NOT) flips every bit.

**A plan in plain words**

1. `HasAll`: AND the granted flags with the required ones. If nothing was lost, the result equals `required`.
2. `Revoke`: AND the current flags with the flipped `toRevoke`.

<details>
<summary>Hint 1</summary>

`return (granted & required) == required;`

</details>

<details>
<summary>Hint 2</summary>

`return current & ~toRevoke;`

</details>

**Common mistakes**

- Using `granted.HasFlag(required)` is fine and reads well, but write the bit version once so you know what it does.
- Checking `(granted & required) != 0`. That is "has ANY", not "has ALL".

**Check it:** `make test M=02 EX=7` &nbsp;·&nbsp; Windows: `.\course test 02 7`

**Solution explained:** passed, or truly stuck? [Watch exercise 7 solved line by line](Solutions/README.md#exercise-7).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- Record equality is **shallow**: a `List<T>` member compares by reference. Use immutable
  collections or override `Equals` if that matters.
- `record class` with mutable `set` properties defeats the point and breaks dictionary keys.
- Never use `!` to "fix" a warning you do not understand. It moves the crash to production.
- Don't put records with value equality on EF Core entities: identity there is the primary key.
- Enums are ints. Validate anything arriving from outside with `Enum.IsDefined`.
