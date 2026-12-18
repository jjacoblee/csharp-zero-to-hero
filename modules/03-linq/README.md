# 03 · LINQ

**Level:** refresher → intermediate · **Time:** 2 hours · **Prerequisites:** 01, 02

<!-- real-world:start -->
## Real-world example

**The situation.** The quality supervisor wants scrap by shift and by line for last month: 50,000
rows from the inspection table, in a spreadsheet by Monday.

**What goes wrong.** Version one is three nested loops and a dictionary of dictionaries, 80 lines
with an off-by-one at the shift boundary. Version two is a neat LINQ query that quietly runs twice,
because `Count()` and the `foreach` each run it again from the start, against the database.

**The solved pattern.** **Describe the result, not the loops.** `Where`, `GroupBy`, `Select` and the
aggregates say what you want in a few lines that a reviewer can check. Know that a query is a recipe
that runs only when you ask for the results, so you decide when it runs and how often. The same
operators work on lists in memory and, through Entity Framework, become SQL. Exercises 3 and 6 group
and total, 4 finds what is missing, and 7 is the sliding window behind every trend line.

**Interview version:** "Find the top K most frequent items using a heap."
**Job version:** `GroupBy(...).OrderByDescending(...).Take(10)`, and knowing exactly when and where
it runs.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

LINQ (say "link") is how C# works with collections: lists, arrays, database tables. You describe
**what** you want (the orders over 100, grouped by customer, biggest first) and LINQ does the
looping for you.

Think of a factory conveyor belt. Items enter at one end. Each station does one small job
(throw away the ones you do not want, reshape each one, sort them, count them) and passes the
result along.

```mermaid
flowchart LR
    S["source<br/>[5, 8, 2, 9, 4]"] --> W["Where(x => x > 3)<br/>keep some"]
    W --> O["OrderBy(x => x)<br/>sort"]
    O --> Se["Select(x => x * 10)<br/>reshape each"]
    Se --> T["ToList()<br/>run it, keep the result"]
    T --> R["[40, 50, 80, 90]"]
```

The little `x => x > 3` pieces are **lambdas**: tiny unnamed functions. Read `x => x > 3` as
"given x, answer whether x is greater than 3".

The one surprising idea is **deferred execution**: building the pipeline does not run it. Nothing
moves on the belt until something asks for results (`ToList()`, `Count()`, `First()`, a `foreach`).

```mermaid
sequenceDiagram
    participant You
    participant Query as query = list.Where(...)
    You->>Query: build the query
    Note over Query: nothing has run yet
    You->>Query: ToList()
    Query-->>You: now it loops and returns results
    You->>Query: ToList() again
    Query-->>You: loops AGAIN from the start
```

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **sequence / `IEnumerable<T>`** | anything you can loop over, one item at a time |
| **lambda** | a small inline function: `x => x * 2` |
| **`Where`** | keep only the items that pass a test (filter) |
| **`Select`** | turn each item into something else (map) |
| **`SelectMany`** | each item contains a list; join all those lists into one flat sequence |
| **`GroupBy`** | sort items into buckets that share a key |
| **`Join`** | match items from two sequences that share a key, like looking up a name by id |
| **left join** | like `Join`, but keeps the left item even when there is no match |
| **`OrderBy` / `ThenBy`** | sort, and break ties |
| **aggregate** | boil many items down to one value: `Sum`, `Count`, `Min`, `Max`, `Average` |
| **deferred** | the query is a recipe; it runs when you ask for results |
| **materialize** | run the query and store the results: `ToList()`, `ToArray()`, `ToDictionary()` |

The exercises all use the same small data set: **customers** (id, name, country) and **orders**
(which customer, a date, and a list of **lines**; each line is a product code called a SKU, a
quantity and a unit price).

```mermaid
erDiagram
    CUSTOMER ||--o{ ORDER : places
    ORDER ||--|{ ORDERLINE : contains
    CUSTOMER { int Id string Name string Country }
    ORDER { int Id int CustomerId date Date }
    ORDERLINE { string Sku int Quantity decimal UnitPrice }
```
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> LINQ is the same: every operator used here exists on .NET Framework. A few newer helpers do not
> (`Chunk`, `MinBy`/`MaxBy`, `DistinctBy`, `Index`, `CountBy`), and you write those with `GroupBy`
> or a small loop. Deferred execution works identically.
>
> More: [module 22, .NET Framework for modern .NET developers](../22-dotnet-framework/README.md).

## The short version, for experienced developers

LINQ is `map` / `filter` / `reduce` with three upgrades: it is **lazy**, it works on **anything
enumerable** (arrays, dictionaries, files, database tables, async streams) and with `IQueryable` the
same code can be **translated to SQL** instead of executed.

## TypeScript → C#

| Array method | LINQ | Watch out |
| --- | --- | --- |
| `map` | `Select` | |
| `filter` | `Where` | |
| `flatMap` | `SelectMany` | |
| `reduce` | `Aggregate` (or `Sum`, `Min`, `Max`, `Average`) | |
| `find` | `FirstOrDefault` | `First` **throws** when nothing matches |
| `some` / `every` | `Any` / `All` | |
| `includes` | `Contains` | |
| `slice(a, b)` | `Skip(a).Take(b - a)` | |
| `toSorted((a, b) => ...)` | `OrderBy(x => x.Key).ThenBy(...)` | Stable. Sorts by key, not comparator |
| `[...new Set(xs)]` | `Distinct()` / `DistinctBy(x => x.Id)` | |
| `Object.groupBy` | `GroupBy`, `ToLookup` | |
| `Object.fromEntries` | `ToDictionary` | Throws on duplicate keys |
| `entries()` | `Index()` | .NET 9 |
| `function*` / `yield` | iterator method / `yield return` | |

## The one idea to internalize: deferred execution

```ts
const doubled = xs.map(x => x * 2); // runs NOW, returns an array
```

```csharp
var doubled = xs.Select(x => x * 2); // runs NOTHING, returns a recipe (IEnumerable<int>)
foreach (var d in doubled) { }        // runs here
var again = doubled.Count();          // ...and runs AGAIN here
```

Consequences you will hit in real code:

- **Multiple enumeration.** Calling `.Count()` then `foreach` on a query does the work twice. If the
  source is a database or an HTTP call, that is two round trips. Materialize with `.ToList()` /
  `.ToArray()` when you need the results more than once.
- **Deferred exceptions.** A query that will throw only throws when enumerated, possibly far from
  where it was written, outside your `try`.
- **Streaming.** `File.ReadLines(path).Where(...).Take(10)` reads only as much of the file as needed.

## `IEnumerable<T>` vs `IQueryable<T>`

| | `IEnumerable<T>` | `IQueryable<T>` |
| --- | --- | --- |
| Lambda becomes | compiled delegate (`Func<T, bool>`) | expression tree (`Expression<Func<T, bool>>`) |
| Runs | in your process | wherever the provider sends it (SQL Server, Postgres...) |
| `Where(x => Helper(x))` | fine | runtime error: provider cannot translate your method |

The classic production bug: calling `.AsEnumerable()` or `.ToList()` too early on an EF query, so
the `Where` runs in memory after loading the whole table. Module 10 comes back to this.

## Run it

```bash
dotnet test --project modules/03-linq --filter-namespace "*.Examples"
dotnet test --project modules/03-linq --filter-namespace "*.Tests"
```

## Exercises, step by step

Open `Exercises/Queries.cs`. Every answer is one LINQ pipeline. Build it one step at a time and look at the intermediate result in the debugger if you are unsure.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `TotalRevenue`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Add up the money from every line of every order. One line is worth quantity × unit price.

**New ideas you will use**

- `SelectMany(o => o.Lines)` turns "a list of orders, each with a list of lines" into one flat list of lines.
- `Sum(l => ...)` adds up a number worked out from each item.

**A plan in plain words**

1. Flatten the orders into lines.
2. Sum quantity × unit price over the lines.

<details>
<summary>Hint 1</summary>

`orders.SelectMany(o => o.Lines).Sum(l => l.Quantity * l.UnitPrice)`

</details>

<details>
<summary>Hint 2</summary>

`Order` already has a `Total` property, so `orders.Sum(o => o.Total)` also works. Write the `SelectMany` version once anyway; you need it in exercise 3.

</details>

**Common mistakes**

- Using `Select` where `SelectMany` is needed. `Select(o => o.Lines)` gives a list of lists, and `Sum` cannot add lists.

**Check it:** `make test M=03 EX=1` &nbsp;·&nbsp; Windows: `.\course test 03 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `TopCustomers`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Find the customers who spent the most. Return the top `count` of them as (name, total), biggest spender first. If two spent the same, list them alphabetically.

**New ideas you will use**

- `Join` matches each order to its customer through the id they share.
- `GroupBy` followed by `Select` turns many rows per customer into one row per customer.
- `OrderByDescending(...).ThenBy(...)` sorts with a tie-breaker.

**A plan in plain words**

1. Join orders to customers so each row has a customer name and an order total.
2. Group by name. For each group produce a `CustomerSpend(name, sum of totals)`.
3. Sort by total, highest first, then by name.
4. Take `count` rows and call `ToList()`.

<details>
<summary>Hint 1</summary>

`orders.Join(customers, o => o.CustomerId, c => c.Id, (o, c) => new { c.Name, o.Total })`. The four arguments are: the other list, the key on this side, the key on that side, and what to build from a matching pair.

</details>

<details>
<summary>Hint 2</summary>

`.GroupBy(x => x.Name).Select(g => new CustomerSpend(g.Key, g.Sum(x => x.Total)))`

</details>

**Common mistakes**

- Calling `OrderBy` twice. The second one re-sorts everything and throws away the first. Use `ThenBy` for the tie-breaker.
- Sorting before grouping. Sort the final rows, not the raw ones.

**Check it:** `make test M=03 EX=2` &nbsp;·&nbsp; Windows: `.\course test 03 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · `UnitsPerSku`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

For each product code (SKU), how many units were sold in total across all orders? Return a dictionary from SKU to units.

**New ideas you will use**

- `GroupBy(l => l.Sku)` makes one group per SKU. Each group has a `Key` and is itself a sequence of the lines in it.
- `ToDictionary(keyPicker, valuePicker)` builds a dictionary and runs the query.

**A plan in plain words**

1. Flatten orders into lines.
2. Group the lines by SKU.
3. Turn the groups into a dictionary: key is the SKU, value is the sum of quantities in the group.

<details>
<summary>Hint 1</summary>

`.ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity))`

</details>

**Common mistakes**

- `ToDictionary` throws if two items produce the same key. Grouping first guarantees each key appears once.

**Check it:** `make test M=03 EX=3` &nbsp;·&nbsp; Windows: `.\course test 03 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · `CustomersWithoutOrders`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

List the names of customers who have never placed an order, sorted A to Z.

**New ideas you will use**

- A **left join** keeps every customer. Where there is no matching order, the order side is `null`.
- `LeftJoin` is new in .NET 10. Before that people wrote `GroupJoin` or a `Where` with `!orders.Any(...)`.

**A plan in plain words**

1. Left-join customers to orders on the customer id.
2. Keep only the rows where the order is `null`.
3. Select the name, sort, `ToList()`.

<details>
<summary>Hint 1</summary>

`customers.LeftJoin(orders, c => c.Id, o => o.CustomerId, (c, o) => new { c.Name, Order = o })`

</details>

<details>
<summary>Hint 2</summary>

The simplest correct answer: `customers.Where(c => !orders.Any(o => o.CustomerId == c.Id)).Select(c => c.Name).Order().ToList()`. It is slower on big lists because it rescans the orders for every customer.

</details>

**Common mistakes**

- A customer with three orders appears three times after a join. Filtering for `null` first avoids the duplicates here, but keep it in mind.

**Check it:** `make test M=03 EX=4` &nbsp;·&nbsp; Windows: `.\course test 03 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · `FirstOrderPerCustomer`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

For each customer id, find their earliest order. Return a dictionary from customer id to that order.

**New ideas you will use**

- `MinBy(o => o.Date)` returns the **item** with the smallest date. `Min(o => o.Date)` would return only the date.
- The `!` after `MinBy(...)` tells the compiler "this is not null". It is safe here because a group always has at least one item.

**A plan in plain words**

1. Group the orders by customer id.
2. Build a dictionary: key is the group key, value is the group's order with the smallest date.

<details>
<summary>Hint 1</summary>

`orders.GroupBy(o => o.CustomerId).ToDictionary(g => g.Key, g => g.MinBy(o => o.Date)!)`

</details>

**Common mistakes**

- `g.OrderBy(o => o.Date).First()` works but sorts the whole group to find one item. `MinBy` makes a single pass.

**Check it:** `make test M=03 EX=5` &nbsp;·&nbsp; Windows: `.\course test 03 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · `RevenueByCountryAndMonth`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

Report revenue per country per month, for example ("NO", "2026-01", 80). Sort by country, then by month.

**New ideas you will use**

- To group by two things, group by a **tuple**: `(Country: ..., Month: ...)`. Tuples with equal parts are equal, so they work as a key.
- `date.ToString("yyyy-MM")` formats a date as year and month, which also sorts correctly as text.
- An order knows its customer id, not its country. Build a lookup first: `customers.ToDictionary(c => c.Id, c => c.Country)`.

**A plan in plain words**

1. Build the id → country dictionary.
2. Group the orders by (country, month).
3. Select (country, month, sum of order totals) from each group.
4. Order by country, then month, and `ToList()`.

<details>
<summary>Hint 1</summary>

`.GroupBy(o => (Country: countryById[o.CustomerId], Month: o.Date.ToString("yyyy-MM")))`

</details>

<details>
<summary>Hint 2</summary>

`.Select(g => (g.Key.Country, g.Key.Month, Revenue: g.Sum(o => o.Total)))`

</details>

**Common mistakes**

- Formatting the month as `"M/yyyy"`. As text, `"10/2026"` sorts before `"2/2026"`. Year first, zero-padded month.

**Check it:** `make test M=03 EX=6` &nbsp;·&nbsp; Windows: `.\course test 03 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

### Exercise 7 · `Window<T>`

![Animated explanation of exercise 7](media/ex7.gif)

<sub>Too fast? [Open the same clip as a video](media/ex7.mp4) that you can pause and step through.</sub>

Write your own LINQ operator. `Window(3)` over `[1, 2, 3, 4, 5]` produces `[1, 2, 3]`, then `[2, 3, 4]`, then `[3, 4, 5]`: every run of three neighbours. It must be lazy, so it works even on a sequence that never ends.

**New ideas you will use**

- A method that contains `yield return` is an **iterator**. It runs until the first `yield return`, hands that value to the caller, and pauses there until the caller asks for the next one.
- `Queue<T>` is a first-in-first-out line: `Enqueue` adds at the back, `Dequeue` removes from the front.
- An **extension method** on `IEnumerable<T>` makes it available on every sequence.

**A plan in plain words**

1. Check `size` and throw if it is less than 1.
2. Keep a queue as the buffer. For each source item, add it to the queue.
3. When the queue holds `size` items, `yield return` a copy of it as an array, then remove the oldest item.

<details>
<summary>Hint 1</summary>

Inside the loop: `buffer.Enqueue(item); if (buffer.Count == size) { yield return buffer.ToArray(); buffer.Dequeue(); }`

</details>

<details>
<summary>Hint 2</summary>

An iterator runs nothing until someone loops over it, including your argument check. To make the check happen immediately, do it in the outer method and put the `yield` code in a local function that the outer method returns.

</details>

**Common mistakes**

- Calling `source.ToList()` first. That tries to read the whole source and never finishes on an infinite one. The tests check this.
- Yielding the same array object each time and overwriting it. Callers who keep the windows would see them all change.

**Check it:** `make test M=03 EX=7` &nbsp;·&nbsp; Windows: `.\course test 03 7`

**Solution explained:** passed, or truly stuck? [Watch exercise 7 solved line by line](Solutions/README.md#exercise-7).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- Return `IReadOnlyList<T>` (materialized) from service methods, not a lazy `IEnumerable<T>` whose
  cost and lifetime the caller cannot see.
- `Count() > 0` enumerates everything; `Any()` stops at the first item.
- `OrderBy(...).First()` sorts the whole sequence; `MinBy(...)` is one pass.
- LINQ allocates (iterators, closures). It is the right default; on a measured hot path, a `for`
  loop over a span wins (module 15).
- An iterator method (`yield`) defers its argument validation too. Split it into a validating
  wrapper and an inner iterator, as exercise 7 makes you do.
