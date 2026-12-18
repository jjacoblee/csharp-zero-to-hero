# 36 · Advanced T-SQL, and SQL or C#?

**Level:** advanced · **Time:** 6–7 hours · **Prerequisites:** 21, 22 (03, 10 and 27 help)

> **Who this is for:** you can write a `SELECT` with a `JOIN` and a `GROUP BY` (module 21), and
> now the questions from the plant floor are harder. *What is every machine's temperature right
> now? How many parts per quarter hour, from a counter that resets? How long was line 2 down this
> shift? Everything under Packaging. What was the recipe at 02:00?* Each of these has a solved
> pattern in T-SQL that answers it in **one query**, where the code you would write without it
> is a loop of queries, a wrong number, or both. This module teaches those patterns, and where
> the work belongs: in the database, or in C#, or in LINQ with Entity Framework 6.

<!-- real-world:start -->
## Real-world example

**The situation.** The plant manager wants a screen with the latest reading of every machine,
the parts per hour from the PLC counters, and the downtime per shift. The data is all there, in
three tables of a few million rows.

**What goes wrong.** The first version loads everything into C# and loops: slow, and it grows with
the data. The second uses `GROUP BY MAX` and returns two rows for a machine with two readings in
the same second. Counter deltas go negative after a PLC restart. A machine that never reported
disappears from the screen, and nobody notices that it is the one that stopped.

**The solved pattern.** **Ask the question in one set-based query, and know which side does what.**
Window functions (`ROW_NUMBER`, `LAG`, `LEAD`, running `SUM`) answer "per machine, in order"
questions in one pass. CTEs give each step a name. Recursive CTEs walk an equipment tree.
Table-valued parameters save a whole list in one round trip. Temporal tables keep history without
triggers. The database filters, groups and joins; C# formats, combines systems and holds the
business rules; LINQ (EF6 on Framework) writes the simple queries for you, and you check its SQL.
Exercises 1 to 3 are the windows, 4 the tree, 5 and 6 the saves and history, 7 and 8 SQL versus C#
versus LINQ.

**Interview version:** "Find the second-highest salary with a window function."
**Job version:** one row per machine, always, including the machine that went silent.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

A database is not only a place to keep rows. It is also very good at **answering questions
about many rows at once**, and it sits next to the data. A question answered inside the database
sends one small answer over the network. The same question answered in C# first drags every row
it needs across the network, and that is usually where the time goes.

Plain `SELECT ... WHERE ... GROUP BY` answers questions about **one row at a time** or about
**a whole group** (a total, an average). Many plant questions are in between: they need to look
at a row **and its neighbours**. "The newest reading" compares a reading with the other readings
of the same machine. "Parts since the last sample" subtracts the previous row from this one.
"How long was it stopped" needs the time of the next state change. A **window function** does
exactly that: it computes something for each row while looking at a "window" of related rows,
without collapsing them into one.

```mermaid
flowchart LR
    subgraph G["GROUP BY: one row per group"]
        direction TB
        g1["Filler 1: 71.0, 72.5, 73.0"] --> g2["Filler 1: MAX = 73.0"]
    end
    subgraph W["Window function: every row stays, and sees its group"]
        direction TB
        w1["71.0 &nbsp; row 3 of Filler 1"]
        w2["72.5 &nbsp; row 2 of Filler 1, previous was 71.0"]
        w3["73.0 &nbsp; row 1 of Filler 1, previous was 72.5"]
    end
```

The other tools in this module:

- A **CTE** (`WITH name AS (...)`) gives a query a name, so the next step can use its result. It
  is how you write a query in readable steps: first number the rows, then keep row 1.
- A **recursive CTE** refers to itself. It walks a tree of any depth (site, area, line, machine)
  in one statement.
- A **table-valued parameter** sends a whole list from C# as one parameter, so "save these 3,000
  settings" is one round trip.
- A **temporal table** keeps every old version of every row by itself, so "what was it at 02:00?"
  is a normal query.

And one question that is not about T-SQL at all: when the data comes from **two different
systems**, the combining happens in C#, and there is a right and a very wrong way to do it.

### Key terms

| Term | Meaning |
|---|---|
| **window function** | a function that computes a value for each row from a set of related rows (its window), without merging them |
| **`OVER (...)`** | the part that defines the window: `PARTITION BY` (which rows belong together) and `ORDER BY` (in which order) |
| **partition** | in a window: the rows that belong together, such as all readings of one machine |
| **`ROW_NUMBER()`** | numbers the rows of each partition 1, 2, 3, in the window's order |
| **`LAG` / `LEAD`** | the value from the previous / next row of the partition |
| **running total** | a sum of everything up to and including this row: `SUM(...) OVER (ORDER BY ...)` |
| **CTE** | common table expression: a named query, `WITH name AS (...)`, usable in the statement that follows |
| **recursive CTE** | a CTE that refers to itself, used to walk trees and chains |
| **set-based** | one statement that works on all the rows at once; the opposite of a loop that handles one row per round trip |
| **table-valued parameter (TVP)** | a parameter that is a whole table, of a type created with `CREATE TYPE ... AS TABLE` |
| **upsert** | update the row if it exists, insert it if it does not |
| **temporal table** | a table for which SQL Server keeps the history of every row automatically |
| **`APPLY`** | "for each row on the left, run this small query": `CROSS APPLY` and `OUTER APPLY` |
| **gaps and islands** | the family of problems about runs of rows: periods of the same state, gaps in a sequence |
<!-- plain-words:end -->

> **On .NET Framework:** everything here is C# 7.3, and on Windows the tests run on .NET
> Framework 4.8 and .NET 10. The SQL is the same whatever calls it. `Microsoft.Data.SqlClient` and
> Dapper install on Framework (Framework also has the older `System.Data.SqlClient` built in;
> the code is identical apart from the `using`). Exercise 8 uses **Entity Framework 6**, the
> version that most Framework code bases have, not EF Core. The server features need SQL Server
> 2016 or later (temporal tables, `DROP ... IF EXISTS`), and `STRING_AGG` in the tour needs 2017.
> LocalDB from any current Visual Studio is newer than both.

## What you need

- Module 21 (connections, parameters, Dapper) and module 22 (C# 7.3).
- A SQL Server: LocalDB on Windows, or any server through `COURSE_SQLSERVER`. The steps are in
  [module 21, "Get a SQL Server"](../21-sql-server/README.md#get-a-sql-server). The tests create
  and reset their own database, `CSharpCourse_M36`.
- No server at hand? Exercises 7 and 8 run without one. The others are skipped, not failed.
- Read `Support/Schema.cs` once. It is the plant: equipment, readings, counter samples, state
  changes, settings and recipes, with a comment on every row that matters.
- Want to look at the data in SSMS first? `.\course db 36` creates the database and fills it
  ([`database/setup.sql`](database/setup.sql), then [`database/seed.sql`](database/seed.sql)), on
  LocalDB or the server in `COURSE_SQLSERVER`. `.\course db 36 seed` puts the rows back to the
  start. The tests do the same on their own, so this step is optional. Without PowerShell, open the
  two files in SSMS and run them in that order.

## The short version, for experienced developers

- Latest or top-N per group: `ROW_NUMBER() OVER (PARTITION BY g ORDER BY t DESC, id DESC)` in a
  CTE, keep `Rn = 1`. Always give the order a unique tie-breaker. `GROUP BY` + `MAX` + join back
  returns duplicates on ties.
- Deltas between neighbouring rows: `LAG`/`LEAD`. Absolute counters reset; treat a drop as a
  reset, not as negative production.
- Durations from events: `LEAD(ChangedAt, 1, @to)`, keep periods that overlap the window, clip
  both ends, then sum. Forgetting the state already in progress at the window start is the bug.
- Trees: recursive CTE, `CAST` the path to one type in both halves, `OPTION (MAXRECURSION n)`.
- Lists from C#: a table-valued parameter (one parameter, no 2,100 limit, one plan). Upsert with
  `UPDATE ... FROM @rows` plus `INSERT ... WHERE NOT EXISTS` under `UPDLOCK, HOLDLOCK`, or
  `MERGE ... WITH (HOLDLOCK)` if your team accepts its quirks.
- History: a system-versioned temporal table and `FOR SYSTEM_TIME AS OF`. It does not record
  *who*; store that in a column. Times are UTC; send them as `datetime2`.
- Data from two systems: read each once, join in memory with a hash lookup (`ToLookup`,
  `ToDictionary`), normalise keys. Never a `Where` per row.
- EF6: return `IQueryable`, check the SQL with `ToString()`, project with object initialisers,
  `DbFunctions.TruncateTime` instead of `.Date`.

| You know (TypeScript / Node) | Here |
|---|---|
| `array.reduce` over rows you fetched | `GROUP BY` / window functions in the database: the rows never leave |
| lodash `_.groupBy` then `_.maxBy` per group | `ROW_NUMBER() OVER (PARTITION BY ...)`, exercise 1 |
| `rows.map((r, i) => r.value - rows[i - 1]?.value)` | `LAG(value) OVER (ORDER BY time)`, exercise 2 |
| a recursive function over a parent/child list | a recursive CTE, exercise 4 |
| Prisma `upsert`, `INSERT ... ON CONFLICT` in Postgres | `UPDATE` + `INSERT WHERE NOT EXISTS` with lock hints, or `MERGE`, exercise 5 |
| `new Map(results.map(r => [r.key, r]))` to join two API responses | `ToLookup` / `ToDictionary`, exercise 7 |
| Prisma / TypeORM / Knex query builders | LINQ with EF6 or EF Core: you write C#, it writes SQL, exercise 8 |

## The order a query really runs in

You write a query top to bottom. SQL Server runs it in a different order, and most "why is this
not allowed?" errors come from that difference.

```mermaid
flowchart LR
    F["1 FROM / JOIN<br/>which rows exist"] --> W["2 WHERE<br/>keep some rows"] --> G["3 GROUP BY<br/>make groups"] --> H["4 HAVING<br/>keep some groups"] --> S["5 SELECT<br/>columns, aliases,<br/>window functions"] --> O["6 ORDER BY<br/>sort"] --> T["7 TOP / OFFSET<br/>cut"]
```

- An alias from `SELECT` cannot be used in `WHERE`: `WHERE` runs first.
- A window function cannot be used in `WHERE` either (error 4108, in the tour). Compute it in a
  CTE, then filter in the outer query. That is the shape of exercises 1 to 3.
- `ORDER BY` runs after `SELECT`, so it can use the aliases. A CTE or subquery has no order of
  its own: only the outermost `ORDER BY` decides the order you receive.

## Window functions in one table

| You want | Write | Exercise |
|---|---|---|
| the newest (or top 3) per group | `ROW_NUMBER() OVER (PARTITION BY MachineId ORDER BY ReadAt DESC, Id DESC)`, keep `<= 3` | 1 |
| the previous / next row's value | `LAG(Value) OVER (PARTITION BY ... ORDER BY ...)`, `LEAD(...)` | 2, 3 |
| a running total | `SUM(Parts) OVER (PARTITION BY ... ORDER BY ... ROWS UNBOUNDED PRECEDING)` | 2 |
| a moving average of the last 4 | `AVG(Temp) OVER (ORDER BY ReadAt ROWS BETWEEN 3 PRECEDING AND CURRENT ROW)` | |
| each row's share of its group | `Parts * 1.0 / SUM(Parts) OVER (PARTITION BY ShiftId)` | |
| ranks with ties | `RANK()` (1, 1, 3) or `DENSE_RANK()` (1, 1, 2) | |
| split rows into four equal buckets | `NTILE(4) OVER (ORDER BY ...)` | |

Write `ROWS UNBOUNDED PRECEDING` in running totals. Without it the default frame is `RANGE`,
which treats rows with the same `ORDER BY` value as one step (two samples at the same time get
the same total) and is slower.

## SQL or C#? Where to combine data

| The data is... | Combine it | Why |
|---|---|---|
| in one database | **in SQL**: `JOIN`, `GROUP BY`, window functions | the rows never travel; the server has indexes and statistics |
| in two databases on the **same** server | **in SQL**, with three-part names (`Mes.dbo.Jobs`) | still one round trip; module 38 |
| on two servers, or in a database and an API or file | **in C#**: read each side once, join in memory with a lookup | there is no single place that sees both. Exercise 7 |
| large on both sides, on two servers | copy one side next to the other first (a staging table, `SqlBulkCopy`, module 27), then join in SQL | moving 10,000 rows once beats comparing 10 million in memory |
| business rules that change often, need unit tests, or call other services | **in C#**, on data that SQL already filtered and aggregated | T-SQL is a poor place for rules that a product owner rewrites every month |

The common mistake goes the other way: pulling a whole table into C# (`ToList()` first) to filter
or total it in a loop. If a `WHERE`, `GROUP BY` or `JOIN` can say it, let the database do it.

## LINQ instead of raw SQL: EF6 and EF Core

LINQ lets you write the query in C# and have Entity Framework write the SQL. You get compile-time
checking, refactoring, and no SQL strings. It is the right default for everyday queries. It is not
the right tool for every query, and you should always know what SQL it produced.

```csharp
// EF6 and EF Core: build the query, look at the SQL, then run it.
var query = db.Readings.Where(r => r.MachineId == 6).OrderBy(r => r.ReadAt);
Console.WriteLine(query.ToString());          // EF6: the SQL.  EF Core: query.ToQueryString()
var rows = query.ToList();                    // only now does it go to the server
```

| Question | LINQ translates it well | Write SQL (Dapper, `SqlQuery`, a view) |
|---|---|---|
| filter, sort, page, join, group, count, sum, average | yes | |
| newest per group | yes: `GroupBy(...).Select(g => g.OrderByDescending(...).FirstOrDefault())`, as `OUTER APPLY` | when the plan is slow; `ROW_NUMBER` is often faster |
| `LAG`, `LEAD`, running totals, moving averages | no (EF6 and EF Core have no window functions in LINQ) | yes |
| recursive trees | no | yes, or a view over a recursive CTE that LINQ then queries |
| temporal queries | EF Core 6+: `TemporalAsOf(...)`. EF6: no | yes, in EF6 |
| bulk updates and deletes | EF Core 7+: `ExecuteUpdate` / `ExecuteDelete`. EF6: no, it loads every row | yes, in EF6 |
| upsert of a list | no | yes (exercise 5) |

**The EF6 differences that bite** (EF Core users moving to a Framework code base):

| EF Core | EF6 |
|---|---|
| `r.ReadAt.Date` | `DbFunctions.TruncateTime(r.ReadAt)` (else `NotSupportedException` at run time) |
| `query.ToQueryString()` | `query.ToString()` |
| unknown methods in the final `Select` run in C# | almost every method must translate, or the query fails |
| `db.Database.SqlQueryRaw<T>(...)` | `db.Database.SqlQuery<T>(sql, params)` |
| `AsSplitQuery()` | none: several `Include`s make one wide query |
| batches `SaveChanges` | one round trip per changed row |
| lazy loading is opt-in | lazy loading is **on** for `virtual` navigation properties: the N+1 trap (module 27) |

Projecting into your own class works in both, with an object initialiser
(`select new MachineAverage { MachineId = ... }`), not with a constructor in EF6.

## Upserts: `MERGE`, or `UPDATE` then `INSERT`

| | `MERGE ... WITH (HOLDLOCK)` | `UPDATE ... FROM @rows` + `INSERT ... WHERE NOT EXISTS` |
|---|---|---|
| statements | one | two, in one transaction |
| race between two callers | needs `HOLDLOCK`, or one insert fails with a duplicate key | needs `UPDLOCK, HOLDLOCK` on the reads |
| counts of what happened | `OUTPUT $action` | `@@ROWCOUNT` after each statement |
| known oddities | many (triggers, filtered indexes, a list of bugs fixed over the years) | none special |

Both are fine with the lock hints. Exercise 5 uses the second form, which is easier to read and
to reason about; the tour shows `MERGE`.

## Temporal tables

```sql
CREATE TABLE dbo.Recipes
(
    Id int NOT NULL PRIMARY KEY, Name nvarchar(50) NOT NULL, TargetTemp decimal(5,1) NOT NULL,
    ValidFrom datetime2(3) GENERATED ALWAYS AS ROW START NOT NULL,
    ValidTo   datetime2(3) GENERATED ALWAYS AS ROW END   NOT NULL,
    PERIOD FOR SYSTEM_TIME (ValidFrom, ValidTo)
)
WITH (SYSTEM_VERSIONING = ON (HISTORY_TABLE = dbo.RecipesHistory));

SELECT * FROM dbo.Recipes FOR SYSTEM_TIME AS OF '2026-03-02T02:00:00';   -- as it was
SELECT * FROM dbo.Recipes FOR SYSTEM_TIME ALL WHERE Id = 1;              -- every version
```

Every `UPDATE` and `DELETE` copies the old row into the history table, with the time range it was
valid. The application changes nothing: the same `UPDATE` statements keep working. Three things
the feature does not do: it does not record **who** made the change (add a `ChangedBy` column and
set it), it uses **UTC** and the time the transaction **began**, and the history grows forever
unless you set a retention period (`HISTORY_RETENTION_PERIOD`, SQL Server 2017+).

## Run it

```bash
make examples M=36     # Windows: .\course examples 36    the tour in Examples/TsqlTour.cs
make test M=36         # Windows: .\course test 36        your exercises
make solutions M=36    # Windows: .\course solutions 36   the reference solutions
```

Read `Examples/TsqlTour.cs` first. It shows the error you get for a window function in `WHERE`,
the `GROUP BY MAX` query that returns one machine twice, `CROSS APPLY` for the last two readings
per machine, a `#temp` table for a multi-step report, `STRING_AGG`, a `MERGE` with `OUTPUT`, and
the SQL that EF6 writes for a simple query.

## Exercises, step by step

The files are in `Exercises/`. Everything is C# 7.3. Exercises 1 to 6 are T-SQL: you write the
query inside the C# method, and Dapper (module 21) runs it. Exercise 7 combines data in C#.
Exercise 8 asks exercise 1's kind of questions again in LINQ, with Entity Framework 6. They do not
depend on each other.

Each exercise starts with the situation from the plant, what goes wrong with the obvious code,
and the pattern that solves it. Then an animation of the **idea** (no solution code in it), a plan
in plain words, and hints you can open one at a time. Try for at least ten minutes before opening
a hint. When your tests are green, or when you are truly stuck, each exercise links to its
**solution explained line by line**.

A tip for every SQL exercise: write the query in SSMS or Azure Data Studio against
`CSharpCourse_M36` first (the tests create it), until it returns the right rows. Then paste it into
the method.

### Exercise 1 · What is it now: `LatestReadings.GetAsync`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

**The situation.** The line dashboard shows every machine with its current temperature. Readings
arrive all the time; the table has millions of rows.

**What goes wrong.** One query per machine (N+1, module 27). Or `GROUP BY MachineId` with
`MAX(ReadAt)`, joined back to the readings to get the temperature: correct until two readings
have the same time, and then that machine is on the dashboard twice. And the oven, which has
never sent a reading, disappears.

**The pattern.** Number each machine's readings newest first, keep number 1, and start from the
list of machines so that none is lost. File: `Exercises/LatestReadings.cs`.

**New ideas you will use**

- `ROW_NUMBER() OVER (PARTITION BY MachineId ORDER BY ReadAt DESC, Id DESC)`: 1 for each machine's newest reading, 2 for the one before, and so on. `PARTITION BY` restarts the count for every machine.
- The second sort column, `Id DESC`, decides ties. Without it, which of two equal times gets number 1 is left to chance.
- `WITH ranked AS ( ... ) SELECT ... FROM ranked`: a CTE. The numbers exist only after the `SELECT` inside it, so the filter goes in the outer query.
- `LEFT JOIN ... ON r.MachineId = e.Id AND r.Rn = 1`: the condition on `Rn` belongs in `ON`. In `WHERE` it would throw away the machines without readings again.
- Dapper fills a `LatestReading` by column name. Name the columns with `AS` to match: `e.Id AS MachineId`.

**A plan in plain words**

1. In a CTE, select `MachineId`, `ReadAt`, `Temperature` and the row number from `dbo.Readings`.
2. Outside, select from `dbo.Equipment` where `Level = N'Machine'`.
3. `LEFT JOIN` the CTE on the machine and `Rn = 1`.
4. Order by the machine's `Id`. Run it with `connection.QueryAsync<LatestReading>(sql)` and return `ToList()`.

<details>
<summary>Hint 1</summary>

```sql
WITH ranked AS
(
    SELECT MachineId, ReadAt, Temperature,
           ROW_NUMBER() OVER (PARTITION BY MachineId ORDER BY ReadAt DESC, Id DESC) AS Rn
    FROM dbo.Readings
)
SELECT ...
```

</details>

<details>
<summary>Hint 2</summary>

```sql
FROM dbo.Equipment AS e
LEFT JOIN ranked AS r ON r.MachineId = e.Id AND r.Rn = 1
WHERE e.Level = N'Machine'
```

</details>

**Common mistakes**

- `ORDER BY ReadAt DESC` without the tie-breaker. The test with two readings at 06:02 then passes or fails depending on the plan.
- Starting `FROM ranked` and joining the machines. The oven has no row in `ranked`, so it is gone. Start from the list that must be complete.
- `WHERE r.Rn = 1` instead of putting it in the `ON`. Same effect: machines without readings vanish.
- `SELECT *`. The test maps by column name; `Rn` and the duplicated `Id` get in the way, and `*` breaks when someone adds a column.

**Check it:** `make test M=36 EX=1` &nbsp;·&nbsp; Windows: `.\course test 36 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Parts from a counter: `CounterIntervals.GetAsync`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

**The situation.** The filler's PLC has a part counter. It only ever says "1,250 parts since I
started". The historian samples it every 15 minutes. Production wants parts per interval and a
running total for the shift board.

**What goes wrong.** A C# loop over all samples that remembers the previous one: it works, after
every sample has crossed the network. And the PLC was restarted at 06:40, the counter went from
1,250 to 30, and the report shows **minus 1,220 parts**.

**The pattern.** `LAG` gives each sample the previous one, a `CASE` treats a drop as a reset, and
a window `SUM` adds up the running total. File: `Exercises/CounterIntervals.cs`.

**New ideas you will use**

- `LAG(Value) OVER (ORDER BY SampledAt)`: the previous row's `Value`. For the first row it is `NULL`.
- Two CTEs in one statement: `WITH samples AS (...), intervals AS (... FROM samples ...)`. Each step reads the one before.
- `CASE WHEN Value >= PrevValue THEN Value - PrevValue ELSE Value END`: a reset counted from 0, so what it shows now is what it made.
- `SUM(Parts) OVER (ORDER BY ToTime ROWS UNBOUNDED PRECEDING)`: the total of this row and every row before it.
- Dapper parameters: `new { machineId }` becomes `@machineId` in the SQL.

**A plan in plain words**

1. CTE `samples`: for the one machine, every sample with `LAG` of its time and of its value.
2. CTE `intervals`: from `samples`, drop the first row (no previous value), name the times `FromTime` and `ToTime`, and compute `Parts` with the `CASE`.
3. Outer query: everything from `intervals` plus the running total, ordered by `ToTime`.

<details>
<summary>Hint 1</summary>

```sql
WITH samples AS
(
    SELECT SampledAt, Value,
           LAG(SampledAt) OVER (ORDER BY SampledAt) AS PrevAt,
           LAG(Value)     OVER (ORDER BY SampledAt) AS PrevValue
    FROM dbo.CounterSamples
    WHERE MachineId = @machineId
),
```

</details>

<details>
<summary>Hint 2</summary>

The running total is computed on `Parts`, which only exists after the `CASE`. That is why there
is a second CTE: window functions cannot be nested inside each other, and an alias cannot be used
in the same `SELECT` that defines it.

</details>

**Common mistakes**

- Filtering `WHERE MachineId = @machineId` in the outer query instead of in `samples`. Then `LAG` looks across machines: the first sample of Filler 2 gets the last value of Filler 1 as "previous".
- `Value - PrevValue` without the `CASE`. The reset interval shows -1,220.
- `SUM(Parts) OVER ()` with nothing in the brackets: that is the grand total on every row, not a running total.
- `WHERE PrevValue IS NOT NULL` in the first CTE. The `WHERE` runs before `LAG`, so it cannot see it.

**Check it:** `make test M=36 EX=2` &nbsp;·&nbsp; Windows: `.\course test 36 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · How long was it down: `DowntimeReport.GetAsync`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

**The situation.** The machines write one row whenever their state changes: Running, Stopped,
Fault. The shift report wants, per machine, how long it was not running between 06:00 and 08:00,
and in how many stops. This is the OEE availability number that the plant manager looks at.

**What goes wrong.** Only the rows *inside* the shift are read. The capper stopped at 05:50 and
started again at 06:10: its first ten minutes of downtime are missing, because the row that
started them is from the night shift. Filler 1 went into fault at 07:40 and is still in fault:
there is no "end" row, so a naive query drops it or counts it until now.

**The pattern.** Turn events into periods with `LEAD`, keep every period that overlaps the
window, clip both ends to the window, then sum. File: `Exercises/DowntimeReport.cs`.

**New ideas you will use**

- `LEAD(ChangedAt, 1, @to) OVER (PARTITION BY MachineId ORDER BY ChangedAt)`: the time of the next change of the same machine. The third argument is the default when there is none: a state with no next change lasts until the end of the window.
- Two periods overlap the window `[@from, @to)` when the period starts before `@to` and ends after `@from`.
- Clipping: `CASE WHEN StartedAt < @from THEN @from ELSE StartedAt END`, and the same at the other end.
- `DATEDIFF(SECOND, start, end)`, then `SUM` and `COUNT(*)` with `GROUP BY MachineId`.

**A plan in plain words**

1. CTE `periods`: every change before `@to`, with its `LEAD` as `EndedAt`.
2. CTE `clipped`: only states other than `Running` whose `EndedAt` is after `@from`, with both ends clipped.
3. Outer query: per machine, the sum of the seconds and the count, most downtime first, then by machine.

<details>
<summary>Hint 1</summary>

```sql
WITH periods AS
(
    SELECT MachineId, State, ChangedAt AS StartedAt,
           LEAD(ChangedAt, 1, @to) OVER (PARTITION BY MachineId ORDER BY ChangedAt) AS EndedAt
    FROM dbo.StateChanges
    WHERE ChangedAt < @to
),
```

</details>

<details>
<summary>Hint 2</summary>

There is no lower limit in `periods` on purpose: the row that started a stop at 05:50 must be
read. On a big table you would add one, "the last change before `@from`, and everything after",
with an index on `(MachineId, ChangedAt)`. The senior notes below show how.

</details>

**Common mistakes**

- `WHERE ChangedAt >= @from` in `periods`. The stop that was already running at 06:00 is lost.
- Forgetting the default of `LEAD`. The open fault gets `EndedAt = NULL`, `DATEDIFF` gives `NULL`, and `SUM` silently ignores it.
- Measuring before clipping. The capper's stop counts 20 minutes in a window that saw only 10 of them.
- `State = N'Stopped'` instead of `State <> N'Running'`. Faults are downtime too.

**Check it:** `make test M=36 EX=3` &nbsp;·&nbsp; Windows: `.\course test 36 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · Everything under Packaging: `EquipmentTree.GetSubtreeAsync`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

**The situation.** The plant model is a tree: site, area, line, machine, the ISA-95 hierarchy you
know from the MES. Reports and alarms are filtered by "everything under this node". Some areas have
three levels below them, some five, and someone adds a level next year.

**What goes wrong.** One query per level, in a C# loop: as many round trips as the tree is deep.
Or a query with three self-joins, which is right until the tree gets a fourth level. And one day a
bad edit makes a line its own grandparent, and the loop never ends.

**The pattern.** A recursive CTE: start at the root, repeatedly add the children of what was
found, stop when nothing new is found. With a recursion limit as a seat belt. File:
`Exercises/EquipmentTree.cs`.

**New ideas you will use**

- A recursive CTE has two parts joined by `UNION ALL`. The **anchor** selects the starting row. The **recursive part** joins `dbo.Equipment` to the CTE itself and returns the children of the rows found in the previous round.
- `parent.Depth + 1` and `parent.Path + N' / ' + child.Name`: each round builds on its parent's values.
- Both parts must return exactly the same column types. A string literal and a `nvarchar(50)` column are different types, so `CAST(... AS nvarchar(400))` in both.
- `OPTION (MAXRECURSION 32)` at the very end of the statement. Over 32 levels means a loop in the data; the query then fails with error 530 instead of running on. (The default limit is 100.)

**A plan in plain words**

1. Anchor: the row with `Id = @rootId`, depth 0, its name as the path.
2. `UNION ALL`.
3. Recursive part: children (`child.ParentId = parent.Id`), depth plus one, path plus `" / "` plus the child's name.
4. Select from the CTE, order by `Path`, add the `OPTION`.

<details>
<summary>Hint 1</summary>

```sql
WITH tree AS
(
    SELECT Id, Name, Level, 0 AS Depth, CAST(Name AS nvarchar(400)) AS Path
    FROM dbo.Equipment
    WHERE Id = @rootId

    UNION ALL

    SELECT ...
    FROM dbo.Equipment AS child
    JOIN tree AS parent ON child.ParentId = parent.Id
)
```

</details>

<details>
<summary>Hint 2</summary>

Error "Types don't match between the anchor and the recursive part" means the `CAST` is missing
in one of the two halves. Both must say `nvarchar(400)`.

</details>

**Common mistakes**

- `UNION` instead of `UNION ALL`. Not allowed in a recursive CTE, and slower where it is allowed.
- Putting `ORDER BY` inside the CTE. Order belongs to the outer query.
- No `MAXRECURSION`, and the C# side "protects" itself with a timeout. The loop still burns the server until then.
- Walking the tree in C# with one query per node "because SQL cannot do recursion". It can.

**Check it:** `make test M=36 EX=4` &nbsp;·&nbsp; Windows: `.\course test 36 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · Save the whole list in one trip: `SettingsWriter.SaveAsync`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

**The situation.** An engineer edits a machine's settings on a screen, or a recipe import brings
3,000 of them. Some are new, some changed, most are the same. Save them all.

**What goes wrong.** A loop: "does it exist? update, else insert", two round trips per setting.
Or one big `IN (...)` with a parameter per value, which stops working at 2,100 parameters. Two
engineers save at the same moment: both see "does not exist", both insert, one gets a duplicate
key error. And "On" changed to "ON" is not saved, because the database's default comparison
ignores case.

**The pattern.** Send the list as **one table-valued parameter**, then update what differs and
insert what is missing, in one transaction with lock hints. File: `Exercises/SettingsWriter.cs`.

**New ideas you will use**

- `dbo.SettingList` is a **table type** (see `Support/Schema.cs`). A `DataTable` with the same columns, wrapped with Dapper's `.AsTableValuedParameter("dbo.SettingList")`, arrives in SQL as `@rows`, a table you can join.
- `UPDATE s SET ... FROM dbo.MachineSettings AS s JOIN @rows AS r ON ...`: update with a join.
- `INSERT ... SELECT ... FROM @rows AS r WHERE NOT EXISTS (...)`: insert only what is missing.
- `@@ROWCOUNT`: how many rows the previous statement touched. Read it **straight after** the statement; the next statement overwrites it.
- `WITH (UPDLOCK, HOLDLOCK)`: hold a lock on what was read until the transaction ends, so a second caller waits instead of deciding on the same old picture.
- `SET XACT_ABORT ON`: any error rolls back the whole transaction.
- `COLLATE Latin1_General_BIN2` on the comparison: compare the exact characters.

**A plan in plain words**

1. Build the `DataTable` with columns `Name` and `Value`, one row per pair.
2. In one batch: `SET NOCOUNT ON; SET XACT_ABORT ON; BEGIN TRANSACTION;`
3. The `UPDATE` (only rows whose value differs), then `DECLARE @updated int = @@ROWCOUNT;`
4. The `INSERT` (only missing names), then `DECLARE @inserted int = @@ROWCOUNT;`
5. `COMMIT`, then select `Inserted`, `Updated`, and `Unchanged` (the count of `@rows` minus both).
6. `QuerySingleAsync<SaveResult>(sql, new { machineId, rows = table.AsTableValuedParameter("dbo.SettingList") })`.

<details>
<summary>Hint 1</summary>

```csharp
var rows = new DataTable();
rows.Columns.Add("Name", typeof(string));
rows.Columns.Add("Value", typeof(string));
foreach (var pair in settings) rows.Rows.Add(pair.Key, pair.Value);
```

</details>

<details>
<summary>Hint 2</summary>

```sql
UPDATE s
SET    s.Value = r.Value
FROM   dbo.MachineSettings AS s WITH (UPDLOCK, HOLDLOCK)
JOIN   @rows AS r ON r.Name = s.Name
WHERE  s.MachineId = @machineId
  AND  s.Value <> r.Value COLLATE Latin1_General_BIN2;
DECLARE @updated int = @@ROWCOUNT;
```

</details>

**Common mistakes**

- Forgetting `s.MachineId = @machineId` in the `UPDATE`. Every machine with a setting of that name is changed.
- Updating every row in the list, changed or not. "Updated" is then always the full count, and a temporal table or a trigger records changes that are not changes.
- Reading `@@ROWCOUNT` after another statement, even a `DECLARE ... =` of something else.
- No `SET NOCOUNT ON`. Dapper copes, but each statement sends a "rows affected" message back.
- Deleting the settings that are not in the list. The method's contract is "save these", not "this is the complete set".

**Check it:** `make test M=36 EX=5` &nbsp;·&nbsp; Windows: `.\course test 36 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · What was the recipe at 02:00: `RecipeHistory`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

**The situation.** A batch made at 02:00 failed its quality check. The first question in the
investigation is: what were the recipe parameters at that moment? The recipe has been edited
twice since.

**What goes wrong.** The table holds only today's values. Someone added an "audit" table filled
by the application, and one screen forgot to write to it. Or a trigger that copies old rows, which
nobody maintains.

**The pattern.** A **temporal table**: SQL Server itself keeps every version with the time range
it was valid, and `FOR SYSTEM_TIME AS OF` reads the table as it was. File:
`Exercises/RecipeHistory.cs`.

**New ideas you will use**

- `FROM dbo.Recipes FOR SYSTEM_TIME AS OF @at`: the rows that were current at `@at`. Everything else in the query is normal SQL.
- `FOR SYSTEM_TIME ALL`: the current row and every old version.
- `ValidFrom` and `ValidTo` are filled in by the server, in **UTC**. A version is valid from `ValidFrom` (included) to `ValidTo` (not included). The current version's `ValidTo` is 9999-12-31.
- Dapper sends a `DateTime` as the old `datetime` type, rounded to 1/300 of a second. For times compared with `datetime2(3)`, add it as `DbType.DateTime2`: `parameters.Add("at", atUtc, DbType.DateTime2)`.
- `QuerySingleOrDefaultAsync<T>`: one row, or `null` when there is none.

**A plan in plain words**

1. `GetAsOfAsync`: select every column of `RecipeVersion` from `dbo.Recipes FOR SYSTEM_TIME AS OF @at` where `Id = @id`. Build the parameters with `DynamicParameters`, `@at` as `DateTime2`.
2. `GetHistoryAsync`: the same columns, `FOR SYSTEM_TIME ALL`, ordered by `ValidFrom`.

<details>
<summary>Hint 1</summary>

```csharp
var parameters = new DynamicParameters();
parameters.Add("id", id);
parameters.Add("at", atUtc, DbType.DateTime2);
return await connection.QuerySingleOrDefaultAsync<RecipeVersion>(sql, parameters);
```

</details>

**Common mistakes**

- Passing local time. The batch ran at 02:00 local time; the table speaks UTC. Convert once, at the edge of the program, with `TimeZoneInfo.ConvertTimeToUtc`.
- `WHERE ValidFrom <= @at AND ValidTo > @at` on `dbo.Recipes` without `FOR SYSTEM_TIME`. Plain `dbo.Recipes` contains only current rows; the old ones are in the history table.
- Expecting the temporal table to know **who**. It does not; that is why the table has a `ChangedBy` column that the application sets.

**Check it:** `make test M=36 EX=6` &nbsp;·&nbsp; Windows: `.\course test 36 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

### Exercise 7 · Two systems, one report: `ReportJoiner.Combine`

![Animated explanation of exercise 7](media/ex7.gif)

<sub>Too fast? [Open the same clip as a video](media/ex7.mp4) that you can pause and step through.</sub>

**The situation.** Work orders are in the ERP database. Lab results are in the quality system,
on another server, or arrive as a CSV export. The release screen needs both: each order with its
passed and failed tests. No single database sees both, so the join happens in C#.

**What goes wrong.** `orders.Select(o => results.Where(r => r.OrderNo == o.OrderNo))`: for 50,000
orders and 200,000 results that is ten billion comparisons, and the screen that took a second in
test takes an hour in production. And the lab writes `po-1002 ` (lower case, a trailing space),
so half the orders look untested.

**The pattern.** Read each side **once**, put one of them into a **lookup** keyed by a
normalised order number, and walk the other. This is what a database does inside a hash join.
File: `Exercises/ReportJoiner.cs`. No server needed.

**New ideas you will use**

- `results.ToLookup(r => Key(r.OrderNo))`: a dictionary from a key to **all** the items with that key. A missing key gives an empty list, not an exception.
- `ToDictionary` would throw on the second result of the same order. `ToLookup` is for one-to-many.
- One `Key()` method that both sides use, so the two systems' spellings meet: `Trim().ToUpperInvariant()`.
- The test counts how often `results` is read. Once is the answer.

**A plan in plain words**

1. Build the lookup from `results`.
2. For each order, in order: count passed and failed results in `lookup[Key(order.OrderNo)]`.
3. Decide the status: no results "not tested", any failed "blocked", else "released".
4. Add an `OrderQuality` with the ERP's own spelling of the order number.

<details>
<summary>Hint 1</summary>

```csharp
var resultsByOrder = results.ToLookup(r => Key(r.OrderNo));
foreach (var order in orders)
{
    foreach (var result in resultsByOrder[Key(order.OrderNo)]) { ... }
}
```

</details>

**Common mistakes**

- `results.Where(...)` inside the loop over orders. The counting test sees 2,000 reads.
- `results.Count(...)` twice per order, once for passed and once for failed. Still a read per order.
- `ToDictionary(r => r.OrderNo)`: "An item with the same key has already been added".
- Normalising only one side.

**Check it:** `make test M=36 EX=7` &nbsp;·&nbsp; Windows: `.\course test 36 7`

**Solution explained:** passed, or truly stuck? [Watch exercise 7 solved line by line](Solutions/README.md#exercise-7).

### Exercise 8 · The same questions in LINQ: `LinqReports`

![Animated explanation of exercise 8](media/ex8.gif)

<sub>Too fast? [Open the same clip as a video](media/ex8.mp4) that you can pause and step through.</sub>

**The situation.** Your team's Framework application uses Entity Framework 6. Most of its queries
are LINQ, and the team prefers no SQL strings in C# where LINQ can do the job.

**What goes wrong.** `db.Readings.ToList()` first and then LINQ in memory: the whole table
crosses the network, and it works fine on the test database with 100 rows. Or `r.ReadAt.Date`,
which compiles, runs in unit tests over lists, and throws `NotSupportedException` against the real
database.

**The pattern.** Return an `IQueryable` so that the whole question becomes one SQL statement,
look at the SQL, and use the EF6 functions for what C# methods cannot say. File:
`Exercises/LinqReports.cs`. The SQL-shape tests run without a server.

**New ideas you will use**

- `PlantContext` (in `Support/`) is an EF6 `DbContext` with `Equipment` and `Readings`.
- Query syntax `from r in db.Readings where ... join e in db.Equipment on r.MachineId equals e.Id group r by new { e.Id, e.Name } into g select new MachineAverage { ... }` reads like SQL. Method syntax (`Where`, `GroupBy`, `Select`) is the same thing.
- `group ... by new { e.Id, e.Name }`: group by two columns with an anonymous type. `g.Key.Id`, `g.Key.Name`.
- `g.Count()`, `g.Average(x => x.Temperature)`, `g.Max(...)`: aggregates become `COUNT`, `AVG`, `MAX`.
- "The newest of each group": `GroupBy(...).Select(g => g.OrderByDescending(...).ThenByDescending(...).FirstOrDefault())`.
- `DbFunctions.TruncateTime(r.ReadAt)` (namespace `System.Data.Entity`): the date part, in SQL. It returns `DateTime?`, so the key is `g.Key.Value`.
- Returning the query without `ToList()`: nothing runs until the caller enumerates it.

**A plan in plain words**

1. `AverageTemperatures`: readings in `[start, end)`, joined to equipment, grouped by machine Id and name, ordered by Id, projected into `MachineAverage`.
2. `LatestReadings`: group readings by machine, take the first of each group by `ReadAt` then `Id`, both descending, order by machine.
3. `ReadingsPerDay`: one machine's readings, grouped by `TruncateTime`, ordered by the day, projected into `DailyReadings`.

<details>
<summary>Hint 1</summary>

```csharp
return from r in db.Readings
       where r.ReadAt >= start && r.ReadAt < end
       join e in db.Equipment on r.MachineId equals e.Id
       group r by new { e.Id, e.Name } into g
       orderby g.Key.Id
       select new MachineAverage { MachineId = g.Key.Id, ... };
```

</details>

<details>
<summary>Hint 2</summary>

Run a test and read the SQL that EF6 wrote: in the test output, or by adding
`Console.WriteLine(query.ToString())` while you work. For `LatestReadings` it is an
`OUTER APPLY` with `TOP (1)`, the same idea as `CROSS APPLY` in the tour.

</details>

**Common mistakes**

- `.ToList()` or `.AsEnumerable()` in the middle, then `.AsQueryable()` at the end. It compiles; the test sees no SQL and fails, and in production the whole table is read.
- `new MachineAverage(id, name, ...)` with a constructor. EF6 cannot translate constructors with parameters; use an object initialiser.
- `r.ReadAt.Date` in `ReadingsPerDay`.
- Calling one of your own C# methods inside the query. EF6 cannot see into it and refuses it.

**Check it:** `make test M=36 EX=8` &nbsp;·&nbsp; Windows: `.\course test 36 8`

**Solution explained:** passed, or truly stuck? [Watch exercise 8 solved line by line](Solutions/README.md#exercise-8).

---

## Things a senior would point out

- **Set-based beats row by row, nearly always.** A loop that sends one statement per row (people
  call it RBAR, "row by agonizing row") is the most common reason a report or an import is slow.
  If you are about to write a loop around a query, ask first whether one statement can do it.
- **Give every `ORDER BY` inside a window a unique tie-breaker.** Without one, results change
  between runs, and the bug appears in production first, where there is more data and a different
  plan.
- **Bound the history you read.** Exercise 3 reads every state change before the window. On a
  table with years of data, add "the last change before `@from` for each machine, and everything
  after it", which an index on `(MachineId, ChangedAt)` answers with one seek each:
  `CROSS APPLY (SELECT TOP (1) ... WHERE ChangedAt < @from ORDER BY ChangedAt DESC)`. Module 37
  shows how to see the difference.
- **A view or an inline table-valued function is how you share a complex query.** Put the
  recursive CTE behind `CREATE VIEW` or an inline `CREATE FUNCTION ... RETURNS TABLE`, and LINQ,
  Dapper and reports can all use it. Avoid multi-statement table functions and scalar functions
  in `WHERE`: they hide work from the optimiser.
- **Know what Dapper sends.** `string` becomes `nvarchar(4000)`, `DateTime` becomes `datetime`.
  Against `varchar` columns use `new DbString { Value = s, IsAnsi = true, Length = 20 }`;
  for `datetime2` columns use `DbType.DateTime2`. Module 21 explains why mismatched types can
  stop an index from being used.
- **LINQ is a good default, and not a reason to avoid SQL.** Use LINQ for the everyday 90%, and a
  reviewed SQL query (in a view, a Dapper call, or `SqlQuery<T>`) for the 10% that LINQ writes
  badly or cannot write. Both are in source control and both are tested.
- **Look at the SQL of every important EF query once.** `ToString()` in EF6, logging or
  `ToQueryString()` in EF Core. A surprise there costs five minutes to fix during development and
  a night during an incident.
- **Temporal tables are not an audit log on their own.** They record what changed and when, not
  who or why, and anyone with `ALTER` rights can switch versioning off. For regulated data (FDA 21
  CFR Part 11, for example) they are a building block, not the whole answer.
- **Keys from different systems are never spelled the same.** Normalise once, in one function, at
  the boundary, and log the keys that match nothing. Those orphans are often the most useful
  output of the whole report.

**Where next:** module 37 measures these queries: indexes, execution plans, Query Store, and what
happens when two of them meet the same rows at the same moment (blocking and deadlocks).
Module 38 crosses databases and servers.
