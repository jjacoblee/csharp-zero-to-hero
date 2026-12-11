from lib import *


class S03E1(Sol):
    title = "03 · Solution 1 · TotalRevenue"
    goal = "Traced with two orders: lines (2 × 10), (1 × 5) and (3 × 4)"
    module, anchor = "03", "TotalRevenue("
    steps = [
        (2, "We start with orders, but the numbers we need are one level down, in each order's Lines.", "orders = [\n  Order A: [2×10, 1×5]\n  Order B: [3×4]\n]"),
        (2, "SelectMany takes the lines out of every order and lays them end to end in ONE flat sequence.", "lines = [2×10, 1×5, 3×4]"),
        (2, "Sum computes a number for each line and adds them all up.", "20 + 5 + 12"),
        (2, "The result is one decimal.", "result = 37"),
    ]
    why = [
        "`Select(o => o.Lines)` would give a list **of lists**. `SelectMany` flattens one level, which is what makes `Sum` possible.",
        "No loop, no running total variable: the code says *what* is wanted. With no orders at all, `Sum` returns 0.",
    ]


class S03E2(Sol):
    title = "03 · Solution 2 · TopCustomers"
    goal = "Traced with Ada: orders 50 and 70, Bob: order 120, Cy: order 30, count = 2"
    module, anchor = "03", "TopCustomers("
    steps = [
        (3, "Join pairs every order with its customer where the ids match, and keeps only the name and the total.", "(Ada, 50) (Bob, 120)\n(Ada, 70) (Cy, 30)"),
        (4, "GroupBy puts rows with the same name into one bucket.", "Ada: [50, 70]\nBob: [120]\nCy:  [30]"),
        (5, "Each bucket becomes one result: g.Key is the name, g.Sum adds the bucket up.", "(Ada, 120)\n(Bob, 120)\n(Cy, 30)"),
        (6, "Highest total first.", "(Ada, 120) (Bob, 120) (Cy, 30)"),
        (7, "Ada and Bob tie. ThenBy breaks the tie by name, so the order is the same on every run.", "(Ada, 120)\n(Bob, 120)\n(Cy, 30)"),
        ((8, 9), "Take the first 'count' and run the query. Nothing was executed until ToList.", "result = [(Ada, 120), (Bob, 120)]"),
    ]
    why = [
        "The chain reads top to bottom like a recipe: combine, group, total, sort, cut.",
        "Without `ThenBy`, tied customers may come out in any order and a test (or a user) sees different results between runs.",
        "`ToList()` is what executes the query. Returning the query without it would re-run the whole chain every time the caller loops over it.",
    ]


class S03E3(Sol):
    title = "03 · Solution 3 · UnitsPerSku"
    goal = "Traced with lines: A × 2, B × 1, A × 3"
    module, anchor = "03", "UnitsPerSku("
    steps = [
        (3, "Flatten: all lines of all orders in one sequence.", "lines = [A×2, B×1, A×3]"),
        (4, "Group by product code (SKU).", "A: [2, 3]\nB: [1]"),
        (5, "ToDictionary builds the lookup: the first lambda gives the key, the second the value.", "result = { A: 5, B: 1 }"),
    ]
    why = [
        "`GroupBy` guarantees every key appears once, so `ToDictionary` cannot fail with a duplicate key.",
        "A dictionary answers \"how many of A?\" instantly, without searching a list.",
    ]


class S03E4(Sol):
    title = "03 · Solution 4 · CustomersWithoutOrders"
    goal = "Traced with customers Ada, Bob, Cy where only Bob has an order"
    module, anchor = "03", "CustomersWithoutOrders("
    steps = [
        (3, "A LEFT join keeps every customer. Where no order matches, the order side is null.", "(Ada, null)\n(Bob, Order 7)\n(Cy,  null)"),
        (4, "Keep exactly the rows where nothing matched.", "(Ada, null)\n(Cy,  null)"),
        (5, "Only the name is wanted.", '["Ada", "Cy"]'),
        ((6, 7), "Sort alphabetically and run the query.", 'result = ["Ada", "Cy"]'),
    ]
    why = [
        "A normal `Join` drops customers without orders, which are precisely the ones we are looking for. The left join is what keeps them.",
        "`LeftJoin` is new in .NET 10. In older code you will see `GroupJoin` followed by `DefaultIfEmpty`, which does the same with more ceremony.",
        "An alternative is `customers.Where(c => !orders.Any(o => o.CustomerId == c.Id))`, but it scans all orders once per customer.",
    ]


class S03E5(Sol):
    title = "03 · Solution 5 · FirstOrderPerCustomer"
    goal = "Traced with customer 1: orders on 5 March and 2 January; customer 2: one order on 9 May"
    module, anchor = "03", "FirstOrderPerCustomer("
    steps = [
        (3, "One bucket of orders per customer id.", "1: [5 Mar, 2 Jan]\n2: [9 May]"),
        (4, "The key of each bucket becomes the dictionary key.", "keys: 1, 2"),
        (4, "MinBy returns the ORDER with the smallest date. (Min would return only the date.)", "1: order of 2 Jan\n2: order of 9 May"),
        (4, "The ! tells the compiler: a group is never empty, so MinBy cannot return null here.", "result = { 1: (2 Jan), 2: (9 May) }"),
    ]
    why = [
        "`MinBy` finds the earliest order in one pass. `OrderBy(o => o.Date).First()` gives the same answer but sorts the whole group first.",
        "The `!` is justified because `GroupBy` never produces an empty group. Use it only when you can give such a reason.",
    ]


class S03E6(Sol):
    title = "03 · Solution 6 · RevenueByCountryAndMonth"
    goal = "Traced with Ada (NO): 50 in Jan, 20 in Jan.  Bob (SE): 70 in Feb"
    module, anchor = "03", "RevenueByCountryAndMonth("
    steps = [
        (3, "Build a lookup from customer id to country once, instead of searching the customers for every order.", "countryById = { 1: NO, 2: SE }"),
        (6, "Group by TWO things at once, using a tuple as the key. Tuples with equal parts are equal.", "(NO, 2026-01): [50, 20]\n(SE, 2026-02): [70]"),
        (7, "One result row per group: the two key parts, plus the sum of the group.", "(NO, 2026-01, 70)\n(SE, 2026-02, 70)"),
        ((8, 9), "Sort by country, then by month. \"yyyy-MM\" text sorts in calendar order.", "(NO, 2026-01, 70)\n(SE, 2026-02, 70)"),
        (10, "Run the query.", "2 rows"),
    ]
    why = [
        "A tuple key `(Country, Month)` avoids gluing strings together such as `country + \"|\" + month`, and each part keeps its name.",
        "The year-first format `yyyy-MM` is chosen on purpose: sorted as text, it is also sorted by date.",
        "The dictionary makes the country lookup instant. Searching the customer list inside `GroupBy` would be slow for many orders.",
    ]


class S03E7(Sol):
    title = "03 · Solution 7 · Window"
    goal = "Traced with  [1, 2, 3, 4].Window(2)"
    module, anchor = "03", "Window<T>("
    steps = [
        ((2, 3), "The outer method checks the argument NOW, then hands over to the inner iterator.", "size = 2: valid"),
        (7, "The iterator body runs only when someone starts looping. It keeps a small queue.", "buffer = [ ]"),
        (10, "Item 1 enters the queue. Not full yet, so nothing is produced.", "item = 1\nbuffer = [1]"),
        ((10, 13), "Item 2: the queue is full. yield return hands a COPY to the caller and pauses right here.", "item = 2\nbuffer = [1, 2]\nyields [1, 2]"),
        (14, "When the caller asks for more, execution resumes: drop the oldest item.", "buffer = [2]"),
        ((10, 14), "Item 3 fills it again, and so on to the end.", "item = 3\nbuffer = [2, 3]\nyields [2, 3]\nthen [3, 4]"),
    ]
    why = [
        "A method containing `yield` does not run when it is called, only when it is looped over. Without the split into two methods, the `size` check would be delayed until then, far from the bug.",
        "`ToArray()` gives the caller its own copy. Yielding the queue itself would hand out an object that keeps changing.",
        "A `Queue<T>` makes both ends cheap: add at the back, remove at the front.",
        "It is **lazy**: `Window(2).First()` reads only two items, even from an endless source.",
    ]
