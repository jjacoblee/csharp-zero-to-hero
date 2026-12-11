# Solutions explained · 02 · Types, records, nullability and pattern matching

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### Money

*Traced with  new Money(5, "EUR") + new Money(7, "EUR")*

![Line-by-line walkthrough of Money](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
public record Money(decimal Amount, string Currency)
{
    public static Money Zero(string currency)
    {
        return new Money(0m, currency);
    }

    public Money Add(Money other)
    {
        if (other.Currency != Currency)
            throw new InvalidOperationException($"Cannot add {other.Currency} to {Currency}.");
        return this with { Amount = Amount + other.Amount };
    }

    public static Money operator +(Money left, Money right)
    {
        return left.Add(right);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | One line declares the whole type: two properties, a constructor, value equality and a readable ToString. | `left  = Money(5, "EUR")`<br>`right = Money(7, "EUR")` |
| 3–6 | A static factory: Money.Zero("EUR") reads better than new Money(0m, "EUR"). | `Money.Zero("EUR") = Money(0, "EUR")` |
| 15–18 | The + operator simply forwards to Add, so both spellings behave identically. | `left + right`<br>`= left.Add(right)` |
| 10–11 | Adding euros to dollars is a bug in the caller, so refuse loudly. | `other.Currency = "EUR"`<br>`Currency = "EUR"`<br>`same: carry on` |
| 12 | 'with' copies this record and changes only Amount. The original is untouched. | `this   = Money(5, "EUR")`<br>`result = Money(12, "EUR")` |

**Why it is written this way**

- A record is **immutable**: `Add` returns a new `Money` instead of changing the existing one. Two parts of the program can therefore share a `Money` without surprising each other.
- Records compare by **value**: `new Money(5, "EUR") == new Money(5, "EUR")` is true. With a class it would be false, because classes compare by identity.
- Throwing on a currency mismatch is better than silently returning a wrong sum. Wrong money amounts are the most expensive kind of bug.

## Exercise 2

### Geometry.Area

*Traced with  new Rectangle(3, 4)  and  new Circle(1)*

![Line-by-line walkthrough of Geometry.Area](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public static double Area(Shape shape)
{
    return shape switch
    {
        Circle c => Math.PI * c.Radius * c.Radius,
        Rectangle(var w, var h) => w * h,
        Triangle t => t.Base * t.Height / 2,
        _ => throw new ArgumentException($"Unknown shape {shape.GetType().Name}", nameof(shape)),
    };
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | switch looks at the RUNTIME type of the shape and picks the first arm that fits. | `shape = Rectangle(3, 4)` |
| 5 | Is it a Circle? No. Try the next arm. | `shape = Rectangle(3, 4)`<br>`Circle?  no` |
| 6 | Is it a Rectangle? Yes. The pattern also takes it apart: w and h are filled from its two values. | `w = 3`<br>`h = 4`<br>`result = 12` |
| 5 | With a Circle the first arm matches. 'Circle c' gives the shape a new name with the right type. | `shape = Circle(1)`<br>`c.Radius = 1`<br>`result = 3.14159...` |
| 7 | Triangle: half of base times height. | `shape = Triangle(6, 2)`<br>`result = 6` |
| 8 | Anything else is a shape this method does not know. Fail clearly instead of returning 0. | `unknown shape: throws ArgumentException` |

**Why it is written this way**

- All the area formulas sit side by side in one place. Adding a new operation (say, `Perimeter`) is one new method; none of the shape types change.
- `Rectangle(var w, var h)` is a **positional pattern**: records can be taken apart in the same order they were declared.
- The `_` arm that throws is deliberate. A new shape type added next year will fail loudly here instead of producing a silent wrong number.

## Exercise 3

### Describe

*Traced with  -3,  "hey"  and  [4, 5, 6]*

![Line-by-line walkthrough of Describe](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public static string Describe(object? value)
{
    return value switch
    {
        null => "null",
        int and > 0 => "positive int",
        int => "non-positive int",
        string { Length: 0 } => "empty string",
        string s => $"string({s.Length})",
        int[] and [] => "empty list",
        int[] and [var x] => $"single:{x}",
        int[] and [var first, .., var last] => $"list:{first}..{last}",
        _ => "unknown",
    };
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | null is checked first. After this arm the compiler knows value is not null. | `value = -3`<br>`null?  no` |
| 6 | 'int and > 0' combines two tests: the type, and a condition on the value. | `value = -3`<br>`int? yes   > 0? no` |
| 7 | A plain 'int' catches the ints that were not positive. Order matters: this arm must come second. | `result = "non-positive int"` |
| 8 | A property pattern: a string whose Length property is 0. | `value = "hey"`<br>`Length = 3: no match` |
| 9 | 'string s' matches any other string and names it s, so the arm can use s.Length. | `value = "hey"`<br>`result = "string(3)"` |
| 10–11 | List patterns look at the SHAPE of an array: [] is empty, [var x] has exactly one item. | `value = [4, 5, 6]`<br>`3 items: no match` |
| 12 | [var first, .., var last]: two or more items. The .. swallows everything in between. | `first = 4`<br>`last = 6`<br>`result = "list:4..6"` |
| 13 | The fallback keeps the switch complete for every possible object. | `value = 3.5`<br>`result = "unknown"` |

**Why it is written this way**

- Arms are tested top to bottom, so **specific before general**: `int and > 0` before `int`, the empty string before any string.
- Each pattern does three jobs at once: tests the type, tests a condition, and declares a correctly typed variable. No casts are needed.
- If you put a general arm above a specific one, the compiler reports the lower arm as unreachable. Read that error as a hint about ordering.

## Exercise 4

### CityOf

*Traced with a person whose Address is null*

![Line-by-line walkthrough of CityOf](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public static string CityOf(Person? person)
{
    return person?.Address?.City ?? "Unknown";
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The ? in 'Person?' is a promise to the compiler and the reader: this may be null. | `person = Person(Address: null)` |
| 3 | person?.Address : person is not null, so read Address. It is null. | `person?.Address = null` |
| 3 | ?.City : the left side is null, so the chain stops here and the whole expression is null. No crash. | `person?.Address?.City = null` |
| 3 | ?? supplies a fallback whenever the left side is null. | `null ?? "Unknown"`<br>`result = "Unknown"` |
| 3 | With a full address every step succeeds and ?? is not used. | `City = "Oslo"`<br>`result = "Oslo"` |

**Why it is written this way**

- Without `?.` this is three nested `if (x != null)` checks. The operators say the same thing in one line.
- The return type is `string`, not `string?`. The `??` at the end is what lets the method make that promise.

## Exercise 5

### NameLengths

*Traced with  ["Ada", null, "  ", "Bo"]*

![Line-by-line walkthrough of NameLengths](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public static List<int> NameLengths(IEnumerable<string?> names)
{
    var result = new List<int>();
    foreach (var name in names)
    {
        if (!string.IsNullOrWhiteSpace(name)) result.Add(name.Length);
    }
    return result;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | IEnumerable<string?>: a sequence whose items may each be null. | `names = ["Ada", null, "  ", "Bo"]` |
| 3 | Start with an empty result list. | `result = [ ]` |
| 6 | "Ada" is a real name: add its length. | `name = "Ada"`<br>`result = [3]` |
| 6 | null fails the check, so name.Length is never reached. That is why there is no warning here. | `name = null`<br>`skipped`<br>`result = [3]` |
| 6 | Whitespace only is skipped as well. | `name = "  "`<br>`skipped`<br>`result = [3]` |
| 6 | "Bo" is added. | `name = "Bo"`<br>`result = [3, 2]` |
| 8 | Return the list. | `result = [3, 2]` |

**Why it is written this way**

- The compiler follows the logic: after `!string.IsNullOrWhiteSpace(name)` it knows `name` is not null inside that branch. This is called **flow analysis**, and it is why no `!` or cast is needed.
- Removing the check produces warning CS8602 (possible null dereference). Treat nullable warnings as errors waiting to happen.

## Exercise 6

### Promote

*Traced with  Employee("Ada", Level: 2, Salary: 1000)*

![Line-by-line walkthrough of Promote](../media/sol6.gif)

<sub>[Open as a video](../media/sol6.mp4) to pause on any step.</sub>

```csharp
public static Employee Promote(Employee employee)
{
    return employee with { Level = employee.Level + 1, Salary = employee.Salary * 1.10m };
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The method takes an employee and returns an employee. It does not modify the one it was given. | `employee = ("Ada", Level 2, Salary 1000)` |
| 3 | 'with' makes a copy of the record... | `copy = ("Ada", Level 2, Salary 1000)` |
| 3 | ...and the braces list the properties that differ in the copy. 1.10m is a decimal literal. | `result = ("Ada", Level 3, Salary 1100)` |
| 3 | The original is unchanged. Anyone still holding it sees the old values. | `employee = ("Ada", Level 2, Salary 1000)`<br>`result   = ("Ada", Level 3, Salary 1100)` |

**Why it is written this way**

- This is called **non-destructive mutation**. Code that still holds the old object (a cache, another thread, an undo list) is never surprised by a change.
- `1.10m` uses `decimal`, the type for money. With `double`, `1000 * 1.1` is `1100.0000000000002`.
- Properties that are not mentioned, such as the name, are copied as they are.

## Exercise 7

### HasAll

*Traced with granted = Read | Write, required = Read | Delete*

![Line-by-line walkthrough of HasAll](../media/sol7a.gif)

<sub>[Open as a video](../media/sol7a.mp4) to pause on any step.</sub>

```csharp
public static bool HasAll(Permissions granted, Permissions required)
{
    return (granted & required) == required;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | A [Flags] enum uses one BIT per permission: Read = 1, Write = 2, Delete = 4, Admin = 8. | `Read   = 0001`<br>`Write  = 0010`<br>`Delete = 0100`<br>`Admin  = 1000` |
| 3 | Each value is a set of switches. &#124; turned on Read and Write in one, Read and Delete in the other. | `granted  = 0011`<br>`required = 0101` |
| 3 | & keeps only the bits that are 1 in BOTH. | `granted & required`<br>`  0011`<br>`& 0101`<br>`= 0001` |
| 3 | If nothing was lost, every required bit was granted. Here Delete is missing. | `0001 == 0101 ?`<br>`false` |

**Why it is written this way**

- `(granted & required) != 0` would answer a different question: "has **any** of them". Comparing with `required` asks for **all**.
- `granted.HasFlag(required)` does the same thing. Writing it by hand once shows what it means.

### Revoke

*Traced with current = Read | Write | Delete, toRevoke = Write*

![Line-by-line walkthrough of Revoke](../media/sol7b.gif)

<sub>[Open as a video](../media/sol7b.mp4) to pause on any step.</sub>

```csharp
public static Permissions Revoke(Permissions current, Permissions toRevoke)
{
    return current & ~toRevoke;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Start with the bits. | `current  = 0111`<br>`toRevoke = 0010` |
| 3 | ~ flips every bit: a mask that is 1 everywhere EXCEPT the permission to remove. | `~toRevoke = 1101` |
| 3 | & with that mask keeps everything else and forces the revoked bit to 0. | `  0111`<br>`& 1101`<br>`= 0101`<br>`= Read &#124; Delete` |

**Why it is written this way**

- `current ^ toRevoke` (XOR) looks similar but **toggles**: it would switch the permission *on* if it was off. `& ~` can only ever switch off.
- Revoking something that was not granted changes nothing, which is exactly what you want.
