# Solutions explained · 03 · LINQ

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### TotalRevenue

*Traced with two orders: lines (2 × 10), (1 × 5) and (3 × 4)*

![Line-by-line walkthrough of TotalRevenue](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
public static decimal TotalRevenue(IEnumerable<Order> orders)
{
    return orders.SelectMany(o => o.Lines).Sum(l => l.Quantity * l.UnitPrice);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | We start with orders, but the numbers we need are one level down, in each order's Lines. | `orders = [`<br>`  Order A: [2×10, 1×5]`<br>`  Order B: [3×4]`<br>`]` |
| 3 | SelectMany takes the lines out of every order and lays them end to end in ONE flat sequence. | `lines = [2×10, 1×5, 3×4]` |
| 3 | Sum computes a number for each line and adds them all up. | `20 + 5 + 12` |
| 3 | The result is one decimal. | `result = 37` |

**Why it is written this way**

- `Select(o => o.Lines)` would give a list **of lists**. `SelectMany` flattens one level, which is what makes `Sum` possible.
- No loop, no running total variable: the code says *what* is wanted. With no orders at all, `Sum` returns 0.

## Exercise 2

### TopCustomers

*Traced with Ada: orders 50 and 70, Bob: order 120, Cy: order 30, count = 2*

![Line-by-line walkthrough of TopCustomers](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public static List<CustomerSpend> TopCustomers(IEnumerable<Customer> customers,
    IEnumerable<Order> orders, int count)
{
    return orders
        .Join(customers, o => o.CustomerId, c => c.Id, (o, c) => new { c.Name, o.Total })
        .GroupBy(x => x.Name)
        .Select(g => new CustomerSpend(g.Key, g.Sum(x => x.Total)))
        .OrderByDescending(x => x.Total)
        .ThenBy(x => x.Customer)
        .Take(count)
        .ToList();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Join pairs every order with its customer where the ids match, and keeps only the name and the total. | `(Ada, 50) (Bob, 120)`<br>`(Ada, 70) (Cy, 30)` |
| 5 | GroupBy puts rows with the same name into one bucket. | `Ada: [50, 70]`<br>`Bob: [120]`<br>`Cy:  [30]` |
| 6 | Each bucket becomes one result: g.Key is the name, g.Sum adds the bucket up. | `(Ada, 120)`<br>`(Bob, 120)`<br>`(Cy, 30)` |
| 7 | Highest total first. | `(Ada, 120) (Bob, 120) (Cy, 30)` |
| 8 | Ada and Bob tie. ThenBy breaks the tie by name, so the order is the same on every run. | `(Ada, 120)`<br>`(Bob, 120)`<br>`(Cy, 30)` |
| 9–10 | Take the first 'count' and run the query. Nothing was executed until ToList. | `result = [(Ada, 120), (Bob, 120)]` |

**Why it is written this way**

- The chain reads top to bottom like a recipe: combine, group, total, sort, cut.
- Without `ThenBy`, tied customers may come out in any order and a test (or a user) sees different results between runs.
- `ToList()` is what executes the query. Returning the query without it would re-run the whole chain every time the caller loops over it.

## Exercise 3

### UnitsPerSku

*Traced with lines: A × 2, B × 1, A × 3*

![Line-by-line walkthrough of UnitsPerSku](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public static Dictionary<string, int> UnitsPerSku(IEnumerable<Order> orders)
{
    return orders
        .SelectMany(o => o.Lines)
        .GroupBy(l => l.Sku)
        .ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Flatten: all lines of all orders in one sequence. | `lines = [A×2, B×1, A×3]` |
| 5 | Group by product code (SKU). | `A: [2, 3]`<br>`B: [1]` |
| 6 | ToDictionary builds the lookup: the first lambda gives the key, the second the value. | `result = { A: 5, B: 1 }` |

**Why it is written this way**

- `GroupBy` guarantees every key appears once, so `ToDictionary` cannot fail with a duplicate key.
- A dictionary answers "how many of A?" instantly, without searching a list.

## Exercise 4

### CustomersWithoutOrders

*Traced with customers Ada, Bob, Cy where only Bob has an order*

![Line-by-line walkthrough of CustomersWithoutOrders](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public static List<string> CustomersWithoutOrders(IEnumerable<Customer> customers,
    IEnumerable<Order> orders)
{
    return customers
        .LeftJoin(orders, c => c.Id, o => o.CustomerId, (c, o) => new { c.Name, Order = o })
        .Where(x => x.Order is null)
        .Select(x => x.Name)
        .Order()
        .ToList();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | A LEFT join keeps every customer. Where no order matches, the order side is null. | `(Ada, null)`<br>`(Bob, Order 7)`<br>`(Cy,  null)` |
| 5 | Keep exactly the rows where nothing matched. | `(Ada, null)`<br>`(Cy,  null)` |
| 6 | Only the name is wanted. | `["Ada", "Cy"]` |
| 7–8 | Sort alphabetically and run the query. | `result = ["Ada", "Cy"]` |

**Why it is written this way**

- A normal `Join` drops customers without orders, which are precisely the ones we are looking for. The left join is what keeps them.
- `LeftJoin` is new in .NET 10. In older code you will see `GroupJoin` followed by `DefaultIfEmpty`, which does the same with more ceremony.
- An alternative is `customers.Where(c => !orders.Any(o => o.CustomerId == c.Id))`, but it scans all orders once per customer.

## Exercise 5

### FirstOrderPerCustomer

*Traced with customer 1: orders on 5 March and 2 January; customer 2: one order on 9 May*

![Line-by-line walkthrough of FirstOrderPerCustomer](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public static Dictionary<int, Order> FirstOrderPerCustomer(IEnumerable<Order> orders)
{
    return orders
        .GroupBy(o => o.CustomerId)
        .ToDictionary(g => g.Key, g => g.MinBy(o => o.Date)!);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | One bucket of orders per customer id. | `1: [5 Mar, 2 Jan]`<br>`2: [9 May]` |
| 5 | The key of each bucket becomes the dictionary key. | `keys: 1, 2` |
| 5 | MinBy returns the ORDER with the smallest date. (Min would return only the date.) | `1: order of 2 Jan`<br>`2: order of 9 May` |
| 5 | The ! tells the compiler: a group is never empty, so MinBy cannot return null here. | `result = { 1: (2 Jan), 2: (9 May) }` |

**Why it is written this way**

- `MinBy` finds the earliest order in one pass. `OrderBy(o => o.Date).First()` gives the same answer but sorts the whole group first.
- The `!` is justified because `GroupBy` never produces an empty group. Use it only when you can give such a reason.

## Exercise 6

### RevenueByCountryAndMonth

*Traced with Ada (NO): 50 in Jan, 20 in Jan.  Bob (SE): 70 in Feb*

![Line-by-line walkthrough of RevenueByCountryAndMonth](../media/sol6.gif)

<sub>[Open as a video](../media/sol6.mp4) to pause on any step.</sub>

```csharp
public static List<(string Country, string Month, decimal Revenue)> RevenueByCountryAndMonth(
    IEnumerable<Customer> customers, IEnumerable<Order> orders)
{
    var countryById = customers.ToDictionary(c => c.Id, c => c.Country);

    return orders
        .GroupBy(o => (Country: countryById[o.CustomerId], Month: o.Date.ToString("yyyy-MM")))
        .Select(g => (g.Key.Country, g.Key.Month, Revenue: g.Sum(o => o.Total)))
        .OrderBy(x => x.Country)
        .ThenBy(x => x.Month)
        .ToList();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Build a lookup from customer id to country once, instead of searching the customers for every order. | `countryById = { 1: NO, 2: SE }` |
| 7 | Group by TWO things at once, using a tuple as the key. Tuples with equal parts are equal. | `(NO, 2026-01): [50, 20]`<br>`(SE, 2026-02): [70]` |
| 8 | One result row per group: the two key parts, plus the sum of the group. | `(NO, 2026-01, 70)`<br>`(SE, 2026-02, 70)` |
| 9–10 | Sort by country, then by month. "yyyy-MM" text sorts in calendar order. | `(NO, 2026-01, 70)`<br>`(SE, 2026-02, 70)` |
| 11 | Run the query. | `2 rows` |

**Why it is written this way**

- A tuple key `(Country, Month)` avoids gluing strings together such as `country + "|" + month`, and each part keeps its name.
- The year-first format `yyyy-MM` is chosen on purpose: sorted as text, it is also sorted by date.
- The dictionary makes the country lookup instant. Searching the customer list inside `GroupBy` would be slow for many orders.

## Exercise 7

### Window

*Traced with  [1, 2, 3, 4].Window(2)*

![Line-by-line walkthrough of Window](../media/sol7.gif)

<sub>[Open as a video](../media/sol7.mp4) to pause on any step.</sub>

```csharp
public static IEnumerable<T[]> Window<T>(this IEnumerable<T> source, int size)
{
    ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);
    return Iterate(source, size);

    static IEnumerable<T[]> Iterate(IEnumerable<T> source, int size)
    {
        var buffer = new Queue<T>(size);
        foreach (var item in source)
        {
            buffer.Enqueue(item);
            if (buffer.Count == size)
            {
                yield return buffer.ToArray();
                buffer.Dequeue();
            }
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3–4 | The outer method checks the argument NOW, then hands over to the inner iterator. | `size = 2: valid` |
| 8 | The iterator body runs only when someone starts looping. It keeps a small queue. | `buffer = [ ]` |
| 11 | Item 1 enters the queue. Not full yet, so nothing is produced. | `item = 1`<br>`buffer = [1]` |
| 11–14 | Item 2: the queue is full. yield return hands a COPY to the caller and pauses right here. | `item = 2`<br>`buffer = [1, 2]`<br>`yields [1, 2]` |
| 15 | When the caller asks for more, execution resumes: drop the oldest item. | `buffer = [2]` |
| 11–15 | Item 3 fills it again, and so on to the end. | `item = 3`<br>`buffer = [2, 3]`<br>`yields [2, 3]`<br>`then [3, 4]` |

**Why it is written this way**

- A method containing `yield` does not run when it is called, only when it is looped over. Without the split into two methods, the `size` check would be delayed until then, far from the bug.
- `ToArray()` gives the caller its own copy. Yielding the queue itself would hand out an object that keeps changing.
- A `Queue<T>` makes both ends cheap: add at the back, remove at the front.
- It is **lazy**: `Window(2).First()` reads only two items, even from an endless source.
