# 37 · SQL Server performance and concurrency

**Level:** advanced · **Time:** 6–7 hours · **Prerequisites:** 21, 36 (22 and 24 help)

> **Who this is for:** the query is right and the screen is slow. Or the query is fast on its
> own and slow at 06:00 when every line starts. Or once a week a job fails with "was deadlocked
> on lock resources with another process". These are the problems of a database that real
> people use at the same time, and every one of them has a method: **measure** (logical reads,
> execution plans, Query Store), **fix the access path** (indexes, queries the index can use),
> and **stop sessions from getting in each other's way** (isolation levels, lock order,
> retries, small batches). No guessing, no `NOLOCK` everywhere.

<!-- real-world:start -->
## Real-world example

**The situation.** The line dashboard takes four seconds to refresh at 06:00 when every line
starts, and once a week the night job fails with "was deadlocked on lock resources". The DBA is on
holiday.

**What goes wrong.** People guess: "the server is too small", "add `NOLOCK`". `NOLOCK` makes the
screen show totals that never existed. An index is added for every complaint until writes slow
down. Timings taken on a laptop prove nothing, because the second run is always faster.

**The solved pattern.** **Measure, fix the access path, and stop sessions from getting in each
other's way.** Count logical reads, not milliseconds. Read the execution plan for scans, key
lookups, sorts and implicit conversions. Write conditions the index can use and design one index
per hot query. Read with snapshot isolation instead of `NOLOCK`, take locks in one order everywhere,
retry the deadlock victim, and delete in small batches. Exercises 1 to 4 find and fix slow queries,
5 to 7 the locking problems.

**Interview version:** "What is the difference between a clustered and a nonclustered index?"
**Job version:** the dashboard is fast at 06:00 and the night job has not deadlocked in a month.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

SQL Server keeps every table in **pages** of 8 KB. To answer a query it reads pages, almost
always from memory. The number of pages a query reads, its **logical reads**, is the best single
measure of how much work it does. A query that reads 5 pages is cheap. One that reads 2,000 pages
every five seconds, from forty screens, is why the server is busy.

How many pages a query must read depends on whether there is an **index** it can use. An index is
a sorted copy of some columns, like the index at the back of a manual: to find "Modbus" you do not
read the whole book, you look it up and jump to the page. Without a suitable index, SQL Server
reads the whole table (a **scan**). With one, it jumps to the rows (a **seek**).

```mermaid
flowchart LR
    Q["WHERE MachineId = 7<br/>AND ReadAt >= '2026-02-01'"] --> D{"an index that starts<br/>with MachineId, ReadAt?"}
    D -->|no| S["<b>scan</b><br/>read all 200,000 rows<br/>about 1,800 pages"]
    D -->|yes| K["<b>seek</b><br/>jump to machine 7, Feb 1<br/>read on: about 6 pages"]
```

The **execution plan** is SQL Server's recipe for a query: which indexes, in which order, how to
join. It can be shown as a picture (SSMS) or as XML. Reading it is the main skill of performance
work, and a few patterns cover most problems: scans where a seek was expected, **key lookups**
(a trip back to the table for every row), sorts, and **implicit conversions** (a type mismatch
that stops an index from being used).

The second half of the module is about **concurrency**: many sessions at once. A session that
changes a row **locks** it until its transaction ends. Another session that wants the row
**waits** (it is **blocked**). That is normal and short, as long as transactions are short. Two
sessions that each hold a lock the other wants would wait for ever: a **deadlock**. SQL Server
detects it, picks one **victim**, rolls it back, and raises error 1205 in it. The cures are to
take locks in a consistent order, keep transactions short, read without waiting where that is
correct (**snapshot isolation**), and let the victim try again.

### Key terms

| Term | Meaning |
|---|---|
| **page** | the 8 KB unit in which SQL Server stores and reads data |
| **logical reads** | pages a query read (from memory or disk); the measure to compare |
| **index** | a sorted structure over some columns that lets SQL Server find rows without reading the table |
| **clustered index** | the table itself, stored sorted by its key (usually the primary key) |
| **nonclustered index** | a separate sorted copy of some columns, pointing back to the table |
| **covering index** | an index that contains every column a query needs, so the table is not touched |
| **seek / scan** | jump straight to the wanted rows / read everything from start to end |
| **key lookup** | for each row found in an index, a trip back to the table for the missing columns |
| **sargable** | a condition an index can be used for: the column stands alone, not inside a function |
| **implicit conversion** | SQL Server converting one type to another to compare them; on the column side it prevents seeks |
| **execution plan** | how SQL Server runs a query; *estimated* (before) or *actual* (after, with real counts) |
| **Query Store** | a built-in record of every query's plans and run times, kept in the database |
| **lock** | a session's claim on a row, page or table; others who need it incompatibly must wait |
| **blocking** | one session waiting for a lock that another holds |
| **isolation level** | how much a transaction is protected from others' changes, and how much it waits |
| **snapshot isolation** | reading the last committed version of rows, from a version store, without waiting |
| **deadlock** | two sessions each waiting for a lock the other holds; one is chosen as victim |
| **lock escalation** | SQL Server replacing many row locks with one table lock, at about 5,000 locks |
<!-- plain-words:end -->

> **On .NET Framework:** everything here is C# 7.3, and on Windows the tests run on .NET
> Framework 4.8 and .NET 10. The performance tools are on the server side and do not care which
> .NET calls them. `IsolationLevel.Snapshot`, `SqlConnection.InfoMessage` and `SqlException.Number`
> are the same in `System.Data.SqlClient` (built into Framework) and `Microsoft.Data.SqlClient`.
> On Framework, `TransactionScope` defaults to **Serializable**, the strictest isolation level,
> which causes blocking and deadlocks that the same code with `BeginTransaction()` would not.
> Always pass `new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted }`.

## What you need

- Module 21 (connections, Dapper) and module 36 (CTEs, window functions).
- A SQL Server, as in [module 21, "Get a SQL Server"](../21-sql-server/README.md#get-a-sql-server).
  The tests create `CSharpCourse_M37` with **200,000 readings** the first time (a few seconds).
- SSMS or Azure Data Studio is very useful here: run the queries from the exercises with
  "Include Actual Execution Plan" (Ctrl+M in SSMS) and look at the pictures.
- No server? Exercise 1's parser, exercise 4 and parts of exercises 6 and 7 run without one.
- Want to look at the data in SSMS first? `.\course db 37` creates the database and fills it
  ([`database/setup.sql`](database/setup.sql), then [`database/seed.sql`](database/seed.sql)), on
  LocalDB or the server in `COURSE_SQLSERVER`. `.\course db 37 seed` puts the rows back to the
  start. The tests do the same on their own, so this step is optional. Without PowerShell, open the
  two files in SSMS and run them in that order.

## The short version, for experienced developers

- Measure with `SET STATISTICS IO ON` (logical reads) and the **actual** plan. Compare versions
  by logical reads, not by milliseconds on a laptop.
- Keep columns bare in `WHERE`: no functions, no arithmetic, no type mismatch. Send `varchar`
  parameters to `varchar` columns (`DbString { IsAnsi = true }` in Dapper; EF6 `IsUnicode(false)`).
- Design indexes for queries: equality columns first, then the range or sort column, `INCLUDE`
  the rest of the `SELECT`. Look for key lookups and sorts in the plan. Drop indexes that are
  never read (`sys.dm_db_index_usage_stats`); each one costs every write.
- Use Query Store to find the expensive queries and plan regressions; Extended Events
  (`system_health` already records deadlocks) instead of Profiler, which is deprecated.
- Parameter sniffing: a plan built for one value is reused for very different ones. Fix with a
  covering index first, then `OPTION (RECOMPILE)` or `OPTIMIZE FOR` where justified.
- Readers that must not wait: `SNAPSHOT` or `READ_COMMITTED_SNAPSHOT`. Never `NOLOCK` for data
  that decides anything.
- Deadlocks: same lock order everywhere, short transactions, indexes so updates touch few rows,
  and retry 1205 around the **whole** transaction.
- Large deletes and updates: batches under ~5,000 rows, each its own transaction.

| You know (TypeScript / Node) | Here |
|---|---|
| Chrome DevTools performance tab, `console.time` | `SET STATISTICS IO, TIME ON`, the actual execution plan |
| `EXPLAIN ANALYZE` in PostgreSQL | the actual plan (`SET STATISTICS XML ON`, Ctrl+M in SSMS) |
| `pg_stat_statements` | Query Store |
| an `index` in a Prisma schema | `CREATE INDEX ... INCLUDE (...)`, designed per query |
| `SELECT ... FOR UPDATE` and its deadlocks | `UPDLOCK` and the same deadlocks; exercise 6 |
| Postgres MVCC: readers never wait for writers | SQL Server's snapshot isolation, off by default; exercise 5 |

## Reading an execution plan

| You see in the plan | It means | Usual fix |
|---|---|---|
| **Clustered Index Scan / Table Scan** on a big table | no usable index for this `WHERE` | an index on the filtered columns, or a sargable rewrite |
| **Index Scan** of a nonclustered index | an index exists, but the condition cannot seek it | make the predicate sargable (exercise 2) |
| **Key Lookup** (XML: a clustered seek with `Lookup="true"`) | the index finds rows but lacks columns; one table trip per row | `INCLUDE` the missing columns (exercise 3) |
| **Sort**, especially with a spill warning | rows not in the needed order; spilled = not enough memory | an index in the `ORDER BY` order |
| warning **PlanAffectingConvert** / `CONVERT_IMPLICIT` on a column | parameter and column types differ | send the column's type (exercise 2b) |
| estimated rows far from actual rows | statistics out of date, or parameter sniffing | `UPDATE STATISTICS`, see below |
| **Hash Match** on two big inputs | joining large sets without useful indexes | fine for reports; for OLTP, index the join columns |

## Indexes: how to choose the columns

For one query, the index is usually written by rule:

1. **Equality** columns first (`MachineId = @m`), in any order among themselves.
2. Then **one range or sort** column (`ReadAt >= @from ORDER BY ReadAt`).
3. **`INCLUDE`** every other column the query returns. They are stored in the index but not
   sorted, so they cost space, not order.

And for the whole table: every index makes every `INSERT`, `UPDATE` and `DELETE` slower and
uses memory. Five well-chosen indexes beat fifteen accidental ones. Check
`sys.dm_db_index_usage_stats` (exercise 3b) before adding one, and drop what nobody reads.

## Parameter sniffing

The first time a parameterised query or procedure runs, SQL Server builds a plan for the values
it was given and **caches** it. Every later call reuses that plan. That is good (compiling is
expensive) until the values differ wildly: a plan built for a machine with 50 readings (seek and
lookups) is reused for the machine with 5 million (where a scan would be right), and a report
that took one second takes ten minutes, "for no reason", until the plan is recompiled. The tour
shows one plan serving two very different values.

| Fix | When |
|---|---|
| a covering index | first choice: with no lookups, one plan suits small and large |
| `OPTION (RECOMPILE)` | queries that run rarely and are expensive: a fresh plan each time |
| `OPTION (OPTIMIZE FOR (@p = ...))` / `OPTIMIZE FOR UNKNOWN` | one value is the typical case |
| two queries for two cases | the code knows which case it is in |
| Query Store plan forcing | an emergency fix in production, while you write the real one |

## Isolation levels in one table

| Level | Reader waits for writers? | Can see uncommitted data? | Notes |
|---|---|---|---|
| `READ UNCOMMITTED` / `NOLOCK` | no | **yes**, and rows can be skipped or read twice | not for anything that decides |
| `READ COMMITTED` (the default) | **yes** | no | readers and writers block each other |
| `READ COMMITTED SNAPSHOT` (database option RCSI) | no | no | each statement sees committed data as of its start; changes the default for everyone |
| `SNAPSHOT` (exercise 5) | no | no | the whole transaction sees one moment; needs `ALLOW_SNAPSHOT_ISOLATION ON`; write conflicts fail with 3960 |
| `REPEATABLE READ` / `SERIALIZABLE` | yes, and hold locks longer | no | for "read, decide, write" when you cannot use `UPDLOCK` hints or `rowversion` |

The snapshot levels keep old row versions in `tempdb`, which costs some space and write time.
For a read-heavy plant database that trade is almost always worth it; many teams switch RCSI on
for every new database.

## Run it

```bash
make examples M=37     # Windows: .\course examples 37    the tour in Examples/PerformanceTour.cs
make test M=37         # Windows: .\course test 37        your exercises
make solutions M=37    # Windows: .\course solutions 37   the reference solutions
```

Read `Examples/PerformanceTour.cs` first. It prints `STATISTICS IO` and `TIME` output, shows a
reader blocked by a writer (and the query that finds who blocks whom), makes `NOLOCK` read a value
that was never committed, asks Query Store for the most expensive queries, reads a real deadlock
report out of the `system_health` session, and shows one cached plan serving two very different
parameter values.

## Exercises, step by step

The files are in `Exercises/`. Everything is C# 7.3. Exercises 1 to 4 are about **finding and
fixing slow queries**; 5 to 7 about **sessions that get in each other's way**. They do not depend
on each other: the tests measure with their own helper (`Support/Measure.cs`), not with your
exercise 1.

Each exercise starts with the situation, what goes wrong, and the pattern that solves it, then
an animation of the **idea**, a plan in plain words, and hints. Try for at least ten minutes
before opening a hint. When your tests are green, or when you are truly stuck, each exercise links
to its **solution explained line by line**.

### Exercise 1 · Measure before you change anything: `QueryMeter`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

**The situation.** "The shift report is slow." Three people have three theories: the network,
the server is too small, "SQL Server is just slow with this much data".

**What goes wrong.** Changes are made on a hunch, timed once on a laptop, and declared faster.
Timing depends on what else the server is doing and on whether the data was already in memory, so
the numbers bounce around and prove nothing.

**The pattern.** Count the work: **logical reads** per table, from `SET STATISTICS IO ON`. They
are the same every run for the same plan and data, so two versions of a query can be compared
honestly. File: `Exercises/QueryMeter.cs`.

**New ideas you will use**

- `SET STATISTICS IO ON` makes SQL Server send a text message after each statement: `Table 'Readings'. Scan count 1, logical reads 1712, ...`. These messages are not rows; they arrive on the connection's `InfoMessage` event.
- `connection.InfoMessage += (sender, e) => { ... e.Message ... };` Subscribe **before** the query runs. `e.Message` can contain several lines.
- `Regex` with groups: `Table '([^']+)'\. Scan count \d+, logical reads (\d+)` captures the table name and the number. `Matches` finds every occurrence.
- `Dictionary.TryGetValue` to add to a total that may not exist yet.
- `Stopwatch` for the elapsed time, which you report but do not compare.

**A plan in plain words**

1. `ParseLogicalReads`: for every regex match in the message, add the number to that table's entry.
2. `MeasureAsync`: create the connection, subscribe to `InfoMessage` (merge each message's result into `ReadsPerTable`), open, run `SET STATISTICS IO ON;`.
3. Start a stopwatch, `QueryAsync(sql, parameters)`, stop it, count the rows.
4. Sum the reads into `LogicalReads` and return the `Measurement`.

<details>
<summary>Hint 1</summary>

```csharp
foreach (Match match in TableLine.Matches(message))
{
    var table = match.Groups[1].Value;
    long count;
    reads.TryGetValue(table, out count);
    reads[table] = count + long.Parse(match.Groups[2].Value);
}
```

</details>

<details>
<summary>Hint 2</summary>

The `SET` must run on the **same connection** as the query, after `OpenAsync`. A setting is per
session; a new connection starts without it.

</details>

**Common mistakes**

- Subscribing after the query. The messages have already gone by.
- Parsing only the first line of a message. A join reports two tables in one message.
- Comparing milliseconds. Run the same query twice and the second is faster, because the pages are now in memory. Logical reads stay the same.

**Check it:** `make test M=37 EX=1` &nbsp;·&nbsp; Windows: `.\course test 37 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Let the index do its job: `SargableQueries`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

**The situation.** Three queries from a real code base. The indexes they need exist. They still
read thousands of pages.

**What goes wrong.** Each one hides the column from the index. `DATEDIFF(DAY, ReadAt, @day) = 0`
wraps it in a function. `Temperature * 9 / 5 + 32 > @f` does arithmetic on it. And
`Status = @status` looks perfect, but Dapper sends a C# string as `nvarchar`, the column is
`varchar`, and SQL Server converts **the column** of every row to compare.

**The pattern.** Keep the column bare, move the work to the parameter side, and send the column's
own type. File: `Exercises/SargableQueries.cs`. Each method returns a Dapper `CommandDefinition`
(the SQL plus its parameters) instead of running it, so the tests can measure it.

**New ideas you will use**

- **Sargable** ("Search ARGument ABLE"): `column <op> expression-without-the-column`. Then SQL Server can seek the index to the value.
- A day as a range: `ReadAt >= @dayStart AND ReadAt < @nextDay`, with `day.Date` and `day.Date.AddDays(1)` from C#. `<` the next day, not `<=` 23:59:59, which misses the last second's fractions.
- Algebra on the parameter: `Temperature * 9 / 5 + 32 > @f` is the same as `Temperature > (@f - 32) * 5 / 9`.
- `new DbString { Value = status, IsAnsi = true, Length = 10 }`: Dapper sends it as `varchar(10)`.
- `new CommandDefinition(sql, new { ... })`: SQL and parameters in one value.

**A plan in plain words**

1. `CountOnDay`: `COUNT(*)` where the machine matches and `ReadAt` is in `[day, next day)`.
2. `CountByStatus`: the same SQL as the slow version; wrap the parameter in a `DbString`.
3. `CountHotterThanFahrenheit`: move the conversion to the parameter side.

<details>
<summary>Hint 1</summary>

```csharp
return new CommandDefinition(sql, new { machineId, dayStart = day.Date, nextDay = day.Date.AddDays(1) });
```

</details>

<details>
<summary>Hint 2</summary>

Look at the slow and the fast version's plans in SSMS, side by side (put both in one window
and press Ctrl+M). The slow one has a yellow warning triangle on its first operator: hover over
it to see the `CONVERT_IMPLICIT`.

</details>

**Common mistakes**

- `CAST(ReadAt AS date) = @day`. That one happens to be sargable in SQL Server (a special case), but `DATEDIFF`, `YEAR()`, `CONVERT(varchar, ...)` and friends are not. The range is always right.
- `ReadAt BETWEEN @day AND @day 23:59:59`: misses readings at 23:59:59.5 in a `datetime2(3)` column, and is harder to read.
- `IsAnsi = true` without `Length`: Dapper then sends `varchar(4000)`, which works, but a fixed length keeps one plan per query in the cache.
- Rewriting the Fahrenheit query with integer division: `5 / 9` is 0 in integer arithmetic. The parameter is `decimal`, so keep it on the left of the division.

**Check it:** `make test M=37 EX=2` &nbsp;·&nbsp; Windows: `.\course test 37 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · An index made for the query: `IndexDesign`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

**The situation.** The line dashboard runs one query every five seconds from forty screens: the
readings of one machine since a time, oldest first. It reads the whole table each time.

**What goes wrong.** Someone adds an index on `MachineId`. It helps a little: now the plan seeks to
the machine, then goes back to the table for every row to fetch `ReadAt` and `Temperature` (a
key lookup), then sorts. Someone else adds an index on `ReadAt`, another on `Note`, "just in
case". Writes get slower; nobody knows which indexes are used.

**The pattern.** One index designed for the query: equality column, then range and order column,
the returned columns included. And a query that lists the indexes no one has used. File:
`Exercises/IndexDesign.cs`.

**New ideas you will use**

- `CREATE INDEX name ON table (key columns) INCLUDE (other columns);`
- Key order matters: `(MachineId, ReadAt)` puts each machine's readings together, in time order. The seek goes to "machine 7, Feb 1" and reads forward; the rows come out already sorted.
- `INCLUDE (Temperature)`: the index has every column the query needs. No trip to the table.
- `sys.indexes` (all indexes; `type = 2` is nonclustered) and `sys.dm_db_index_usage_stats` (`user_seeks`, `user_scans`, `user_lookups`, `user_updates` since the server started).
- `LEFT JOIN` and `ISNULL(x, 0)`: an index that was never used has no row in the usage view.

**A plan in plain words**

1. `CreateIndexAsync`: run the `CREATE INDEX IX_Readings_Dashboard ...` statement.
2. `UnusedIndexesAsync`: select `i.name` from `sys.indexes` for `dbo.Readings`, nonclustered, `LEFT JOIN` the usage stats on object, index and `DB_ID()`, keep those whose seeks + scans + lookups are 0, order by name.

<details>
<summary>Hint 1</summary>

```sql
CREATE INDEX IX_Readings_Dashboard
ON dbo.Readings (MachineId, ReadAt)
INCLUDE (Temperature);
```

</details>

<details>
<summary>Hint 2</summary>

```sql
LEFT JOIN sys.dm_db_index_usage_stats AS s
       ON s.object_id = i.object_id AND s.index_id = i.index_id AND s.database_id = DB_ID()
```

Without the `database_id` condition you can match an index of another database that happens to
have the same ids.

</details>

**Common mistakes**

- `(ReadAt, MachineId)`: the range column first. The seek can only use `ReadAt`, then must look at every machine's rows after Feb 1.
- Putting `Temperature` in the key instead of `INCLUDE`. It works, and makes the key wider for nothing.
- Treating "unused since the last restart" as "unused". A month-end report may use an index once a month. Check the server's uptime and ask before dropping.

**Check it:** `make test M=37 EX=3` &nbsp;·&nbsp; Windows: `.\course test 37 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · Read a plan like a senior: `PlanReader.FindProblems`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

**The situation.** A plan arrives as XML: from Query Store, from an Extended Events capture, from
a colleague's email, from the server you cannot open SSMS on. It is 400 lines long.

**What goes wrong.** Nobody reads it, or everybody reads the "cost %" numbers, which are estimates
and often misleading. The handful of operators that matter are buried in the noise.

**The pattern.** Look for the known patterns, in a fixed order: implicit conversions, scans, key
lookups, sorts and spills. Writing the reader teaches you where they are in the XML. File:
`Exercises/PlanReader.cs`. No server needed.

**New ideas you will use**

- LINQ to XML: `XDocument.Parse(text)`, `.Descendants(name)` (every element with that name, at any depth, in document order), `.Elements(name)` (direct children only), `(string)element.Attribute("Name")` (the value, or `null` when the attribute is missing).
- **Namespaces.** Every element of a plan is in the namespace `http://schemas.microsoft.com/sqlserver/2004/07/showplan`. `Descendants("RelOp")` finds nothing; `Descendants(Ns + "RelOp")` finds them. `Ns` is given.
- A `<RelOp>` is one operator. Its `PhysicalOp` attribute names it. A scan or seek has an `<IndexScan>` (or `<TableScan>`) child, with an `<Object Table="[...]" Index="[...]">` inside.
- SSMS draws "Key Lookup", but the XML says `PhysicalOp="Clustered Index Seek"` with `Lookup="true"` on its `<IndexScan>`.

**A plan in plain words**

1. Parse. For every `PlanAffectingConvert`, add `"Implicit conversion: " + Expression`.
2. For every `RelOp`: find its own `IndexScan` or `TableScan` child, and the `Object` inside it.
3. Check in this order: lookup, table scan, index scan or clustered index scan, sort (spilled or not). Add the matching text.

<details>
<summary>Hint 1</summary>

```csharp
var access = op.Elements(Ns + "IndexScan").Concat(op.Elements(Ns + "TableScan")).FirstOrDefault();
var obj = access == null ? null : access.Element(Ns + "Object");
```

`Elements`, not `Descendants`: a Sort's descendants include the scans below it.

</details>

<details>
<summary>Hint 2</summary>

A spill sits in the Sort's own `<Warnings>` child: `op.Elements(Ns + "Warnings").Elements(Ns + "SpillToTempDb").Any()`.

</details>

**Common mistakes**

- Forgetting the namespace. Everything parses, and every query returns nothing.
- `op.Descendants(Ns + "Object")` for the table name. For a join that finds the first table of the whole subtree.
- Checking `PhysicalOp == "Key Lookup"`. That text never appears in the XML.

**Check it:** `make test M=37 EX=4` &nbsp;·&nbsp; Windows: `.\course test 37 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · Read without waiting, without lying: `TotalsReader.ReadGoodAsync`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

**The situation.** The line display reads the good-parts total every second. The line controllers
update it all the time, sometimes inside longer transactions.

**What goes wrong.** Under the default isolation level the display waits for each writer's lock,
and freezes when a writer is slow. Someone "fixes" it with `WITH (NOLOCK)`: now the display never
waits, and sometimes shows a total that was rolled back a moment later, which nobody can explain.

**The pattern.** Snapshot isolation: read the last **committed** version of the row, kept by SQL
Server in a version store, without waiting for the writer. File: `Exercises/TotalsReader.cs`.

**New ideas you will use**

- `connection.BeginTransaction(IsolationLevel.Snapshot)`: everything read in this transaction is as of its first read, and committed.
- Pass the transaction to Dapper: `QuerySingleAsync<int>(sql, parameters, transaction)`. A command on a connection with an open transaction must be part of it.
- The database must allow it: `ALTER DATABASE ... SET ALLOW_SNAPSHOT_ISOLATION ON` (done for you).

**A plan in plain words**

1. Open the connection.
2. Begin a snapshot transaction.
3. `SELECT Good FROM dbo.LineTotals WHERE LineId = @lineId` inside it.
4. Commit and return the value.

<details>
<summary>Hint 1</summary>

```csharp
using (var transaction = connection.BeginTransaction(IsolationLevel.Snapshot))
{
    var good = await connection.QuerySingleAsync<int>(sql, new { lineId }, transaction);
    transaction.Commit();
    return good;
}
```

</details>

**Common mistakes**

- `WITH (NOLOCK)`. The test's writer has set 999 and not committed; NOLOCK returns 999.
- `IsolationLevel.ReadUncommitted`: the same as NOLOCK.
- Forgetting to pass the transaction to Dapper: SqlClient refuses with "ExecuteReader requires the command to have a transaction".
- Writing in a snapshot transaction without knowing that a write conflict (someone else changed the row since your snapshot began) fails with error 3960. For reads, as here, that never happens.

**Check it:** `make test M=37 EX=5` &nbsp;·&nbsp; Windows: `.\course test 37 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · Deadlocks: rare by design, harmless when they happen: `StockMover`, `DeadlockRetry`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

**The situation.** Stock moves between storage bins: from bin 1 to bin 2 for one order, from bin
2 to bin 1 for a return, many at the same time.

**What goes wrong.** Move A locks bin 1 and wants bin 2. Move B locks bin 2 and wants bin 1. Each
waits for the other. SQL Server notices after a few seconds, rolls one back with error 1205, and
the operator sees "Transaction (Process ID 61) was deadlocked on lock resources with another
process and has been chosen as the deadlock victim. Rerun the transaction."

**The pattern.** Two parts. Make it rare: every transaction takes its locks in the **same order**
(lowest bin Id first), so two moves queue instead of crossing. Make it harmless: when it still
happens (a deadlock can involve other code too), **run the whole transaction again**. File:
`Exercises/StockMover.cs`.

**New ideas you will use**

- `Math.Min` / `Math.Max` to update the two rows in Id order, whichever is the source.
- `CASE WHEN Id = @fromBin THEN -@qty ELSE @qty END`: one `UPDATE` text that works for both rows.
- The `CHECK (Qty >= 0)` constraint raises error **547** when a bin would go negative. With `SET XACT_ABORT ON` the whole transaction is rolled back; catch it with `catch (SqlException ex) when (ex.Number == 547)` and return `false`.
- Error **1205** is the deadlock victim. The transaction was rolled back completely, so running it again from the start is safe.
- `catch (...) when (condition)`: an exception filter. If the condition is false, the exception is not caught at all.

**A plan in plain words**

1. `MoveAsync`: compute `first` and `second`. One batch: `SET XACT_ABORT ON; BEGIN TRANSACTION;` update `first`, update `second`, `COMMIT`. Return `true`; on 547 return `false`.
2. `RunAsync`: loop from attempt 1. `try`: await `work()`, return the attempt number. `catch` 1205 while attempts remain: wait `50 * attempt` ms and loop. Anything else, or 1205 on the last attempt, is not caught.

<details>
<summary>Hint 1</summary>

```csharp
for (var attempt = 1; ; attempt++)
{
    try
    {
        await work();
        return attempt;
    }
    catch (SqlException ex) when (ex.Number == 1205 && attempt < maxAttempts)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(50 * attempt));
    }
}
```

</details>

**Common mistakes**

- Updating `fromBin` first "because that is the logical order". Two opposite moves then lock in opposite orders. The test runs 80 moves in both directions at once.
- Retrying only the statement that failed. The victim's whole transaction was rolled back; earlier statements in it are gone too.
- Retrying every `SqlException`. A constraint violation fails the same way every time.
- Reading the stock in one statement and updating it in the next ("is there enough? then update"). Two moves can both see enough. Let the `CHECK` constraint or a `WHERE Qty >= @qty` decide.

**Check it:** `make test M=37 EX=6` &nbsp;·&nbsp; Windows: `.\course test 37 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

### Exercise 7 · Delete a year without stopping the plant: `Purger.PurgeAsync`

![Animated explanation of exercise 7](media/ex7.gif)

<sub>Too fast? [Open the same clip as a video](media/ex7.mp4) that you can pause and step through.</sub>

**The situation.** The event log has grown to 400 million rows. Everything older than a year must
go. The line keeps writing events while that happens.

**What goes wrong.** `DELETE FROM dbo.Events WHERE At < @cutoff` as one statement: one
transaction that runs for an hour, holds millions of locks (escalated to a lock on the **whole
table** after about 5,000), so every insert from the line waits; the transaction log grows until
the disk is full; and if it is cancelled, the rollback takes as long again.

**The pattern.** Delete in small batches, each its own short transaction, until nothing is left.
Other sessions slip in between the batches. File: `Exercises/Purger.cs`.

**New ideas you will use**

- `DELETE TOP (@batchSize) FROM ... WHERE ...`: at most that many rows.
- Without `BEGIN TRANSACTION`, each statement is its own transaction (autocommit).
- `ExecuteAsync` returns the number of rows affected.
- `ArgumentOutOfRangeException(nameof(batchSize), batchSize, "message")`: check arguments before any work.

**A plan in plain words**

1. Check `batchSize` (1 to 4,000).
2. Open one connection. Loop: run the `DELETE TOP`, get the count.
3. If it deleted rows, add them to the total and call `onBatch`.
4. If it deleted fewer than `batchSize`, stop. Return the total.

<details>
<summary>Hint 1</summary>

The stop condition is "fewer than a full batch", not "zero". With 12,000 rows and batches of
2,500, the fifth batch deletes 2,000 and that is the end: no sixth round trip needed.
With batches of 4,000 the third batch is full, so a fourth runs, deletes 0, and stops.

</details>

**Common mistakes**

- `BEGIN TRANSACTION` around the loop. Then it is one big transaction again, with extra steps.
- `while (deleted > 0)` with `deleted` starting at 0: the loop never runs.
- Calling `onBatch(0)` for the final empty batch.
- No index on `At`: each batch scans the table to find old rows. The table here has one; check yours.

**Check it:** `make test M=37 EX=7` &nbsp;·&nbsp; Windows: `.\course test 37 7`

**Solution explained:** passed, or truly stuck? [Watch exercise 7 solved line by line](Solutions/README.md#exercise-7).

---

## Things a senior would point out

- **Measure in production's shape.** A query plan depends on the data's size and distribution.
  Ten rows in a test database tell you nothing about 200 million. Keep a realistic copy, or at
  least generate realistic volumes, as this module does.
- **Query Store is the first place to look in an incident.** "What changed?" is often "the plan
  changed": the same query, a new plan, ten times the reads. Query Store shows both plans, and
  can force the old one while you fix the cause. Turn it on for every database you own.
- **Profiler is deprecated; Extended Events is its replacement.** The `system_health` session
  already records deadlocks and severe errors. For your own captures, an XE session with an
  `rpc_completed` event filtered on duration costs almost nothing.
- **Indexes are a team-wide decision.** Each one costs every write and every backup. Name them
  after their purpose, keep their scripts in source control, and review usage stats twice a year.
- **Short transactions are the cure for most blocking.** Nothing slow inside one: no HTTP call,
  no file I/O, no waiting for a user, no loop over a thousand rows when one statement would do.
- **`TransactionScope` on .NET Framework is Serializable by default.** That single default causes
  more blocking and deadlocks in Framework applications than anything else in this module. Always
  set `IsolationLevel.ReadCommitted` explicitly.
- **Consider RCSI for read-heavy databases.** `ALTER DATABASE ... SET READ_COMMITTED_SNAPSHOT ON`
  makes every default reader stop waiting for writers, with no code change. Test it first: code
  that relied on readers blocking (rare, and usually a bug) changes behaviour.
- **Retry deadlocks and transient errors, at the outermost transaction boundary, with a limit.**
  Log every retry. A deadlock a week is normal life; ten a minute is a design problem that
  retries only hide. The deadlock graph in `system_health` tells you which two statements to fix.
- **Statistics drive plans.** After large loads or purges, `UPDATE STATISTICS` (or wait for
  auto-update) before judging a plan. Estimates far from actual rows in a plan are the clue.
- **Big tables have more tools:** partitioning (switch a whole month out in milliseconds instead
  of deleting it), columnstore indexes for telemetry and reporting (10x compression, fast
  aggregates), and filtered indexes for "the 1% of rows that are open". Learn them when a table
  passes about 100 million rows.

**Where next:** module 38 crosses the boundary of one database: queries and transactions across
databases and servers, keeping two systems in sync, and choosing where consistency must be strict.
