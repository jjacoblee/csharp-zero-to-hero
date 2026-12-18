# Solutions explained · 36 · Advanced T-SQL, and SQL or C#?

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### LatestReadings.GetAsync

*Traced with the seeded plant: Filler 1 has two readings at 06:02*

![Line-by-line walkthrough of LatestReadings.GetAsync](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
        public static async Task<List<LatestReading>> GetAsync(string connectionString)
        {
            const string sql = @"
WITH ranked AS
(
    SELECT MachineId, ReadAt, Temperature,
           ROW_NUMBER() OVER (PARTITION BY MachineId ORDER BY ReadAt DESC, Id DESC) AS Rn
    FROM dbo.Readings
)
SELECT e.Id AS MachineId, e.Name AS MachineName, r.ReadAt, r.Temperature
FROM dbo.Equipment AS e
LEFT JOIN ranked AS r ON r.MachineId = e.Id AND r.Rn = 1
WHERE e.Level = N'Machine'
ORDER BY e.Id;";

            using (var connection = new SqlConnection(connectionString))
            {
                var rows = await connection.QueryAsync<LatestReading>(sql).ConfigureAwait(false);
                return rows.ToList();
            }
        }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | A CTE called ranked: a named query that the next part of the statement reads. |  |
| 7 | Number every machine's readings, newest first. Same time? The higher Id is newer. | `Filler 1  06:02  Id 6  -> 1`<br>`Filler 1  06:02  Id 5  -> 2`<br>`Filler 1  06:01  Id 4  -> 3`<br>`Capper 1  06:05  Id 8  -> 1` |
| 8 | Every reading gets its number. Nothing is filtered here: WHERE could not see Rn yet. |  |
| 11 | The outer query starts from the machines: the list that must be complete. | `Filler 1, Capper 1, Filler 2,`<br>`Mixer, Oven` |
| 12 | Join each machine to its reading number 1. LEFT keeps machines without a match. | `Filler 1 -> 73.4`<br>`Oven     -> NULL, NULL` |
| 13 | Only machines. Lines and areas are rows of the same table. |  |
| 14 | The order the dashboard shows them in. | `6, 7, 8, 9, 10` |
| 18 | Dapper opens the connection, runs the query, and fills one object per row by column name. | `5 rows` |
| 19 | A list, because the caller needs the rows after the connection is closed. |  |

**Why it is written this way**

- `ROW_NUMBER` with `PARTITION BY` is the standard answer to 'the newest (or the top N) of each group'. Exactly one row per group gets the number 1, whatever ties the data has.
- `Id DESC` as a second sort column makes the order unique. Without it, which of two readings at 06:02 is 'first' depends on the plan, and the result can change between runs.
- The numbering is done in a CTE because SQL evaluates `WHERE` before window functions. The outer query can then use `Rn` like any column.
- `Rn = 1` is part of the `ON`, not the `WHERE`. In the `WHERE` it would remove the machines that have no reading at all, because their `Rn` is `NULL`.
- The query starts from `dbo.Equipment`, not from the readings: a dashboard must show every machine, including the one that has gone silent. That one is often the most important row.
- One statement for all machines: one round trip whether the plant has five machines or five hundred.

## Exercise 2

### CounterIntervals.GetAsync

*Traced with Filler 1's counter: 1000, 1120, 1250, 30 (a restart), 180*

![Line-by-line walkthrough of CounterIntervals.GetAsync](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
        public static async Task<List<CounterInterval>> GetAsync(string connectionString,
            int machineId)
        {
            const string sql = @"
WITH samples AS
(
    SELECT SampledAt, Value,
           LAG(SampledAt) OVER (ORDER BY SampledAt) AS PrevAt,
           LAG(Value)     OVER (ORDER BY SampledAt) AS PrevValue
    FROM dbo.CounterSamples
    WHERE MachineId = @machineId
),
intervals AS
(
    SELECT PrevAt AS FromTime, SampledAt AS ToTime,
           CASE WHEN Value >= PrevValue THEN Value - PrevValue ELSE Value END AS Parts
    FROM samples
    WHERE PrevValue IS NOT NULL
)
SELECT FromTime, ToTime, Parts,
       SUM(Parts) OVER (ORDER BY ToTime ROWS UNBOUNDED PRECEDING) AS RunningTotal
FROM intervals
ORDER BY ToTime;";

            using (var connection = new SqlConnection(connectionString))
            {
                var rows = await connection.QueryAsync<CounterInterval>(sql,
                    new { machineId }).ConfigureAwait(false);
                return rows.ToList();
            }
        }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | Step one of three: the samples of one machine, each with its previous sample. |  |
| 8 | LAG reads the previous row in SampledAt order. The first row has none: NULL. | `06:00  1000  prev NULL`<br>`06:15  1120  prev 1000`<br>`06:45    30  prev 1250` |
| 11 | The filter is INSIDE this step, so LAG never looks at another machine's samples. | `@machineId = 6` |
| 13 | Step two: turn neighbouring samples into intervals. |  |
| 16 | Up: the difference. Down: the PLC restarted and counted from 0, so the new value itself. | `1120 - 1000 = 120`<br>`30 < 1250: reset, 30` |
| 18 | The first sample starts no interval. | `4 intervals` |
| 21 | Step three: the running total, every interval up to and including this one. | `120, 250, 280, 430` |
| 23 |  |  |
| 27 | Dapper turns new { machineId } into the parameter @machineId. |  |

**Why it is written this way**

- `LAG` replaces a self-join (`JOIN` each sample to the one before it) and a C# loop that remembers the previous row. It is one pass over the rows, in the database.
- Absolute counters are what PLCs and most devices give you. They reset on restart and roll over at their maximum. Treating a drop as a reset is the standard rule (module 24's `ProductionTally` uses the same idea).
- The `CASE` is in a second CTE because the running total needs `Parts`, and an alias cannot be used in the `SELECT` that defines it, nor can window functions be nested.
- `ROWS UNBOUNDED PRECEDING` makes the running total count row by row. The default frame (`RANGE`) treats rows with the same `ORDER BY` value as one step and is slower.
- Each step has a name, so the query reads top to bottom like a small program, and each CTE can be run on its own while debugging.

## Exercise 3

### DowntimeReport.GetAsync

*Traced with the shift 06:00 to 08:00, and the capper that stopped at 05:50*

![Line-by-line walkthrough of DowntimeReport.GetAsync](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
        public static async Task<List<Downtime>> GetAsync(string connectionString, DateTime from,
            DateTime to)
        {
            const string sql = @"
WITH periods AS
(
    SELECT MachineId, State, ChangedAt AS StartedAt,
           LEAD(ChangedAt, 1, @to) OVER (PARTITION BY MachineId ORDER BY ChangedAt) AS EndedAt
    FROM dbo.StateChanges
    WHERE ChangedAt < @to
),
clipped AS
(
    SELECT MachineId,
           CASE WHEN StartedAt < @from THEN @from ELSE StartedAt END AS StartedAt,
           CASE WHEN EndedAt   > @to   THEN @to   ELSE EndedAt   END AS EndedAt
    FROM periods
    WHERE State <> N'Running' AND EndedAt > @from
)
SELECT MachineId,
       SUM(DATEDIFF(SECOND, StartedAt, EndedAt)) AS DownSeconds,
       COUNT(*) AS Stops
FROM clipped
GROUP BY MachineId
ORDER BY DownSeconds DESC, MachineId;";

            using (var connection = new SqlConnection(connectionString))
            {
                var rows = await connection.QueryAsync<Downtime>(sql, new { from,
                    to }).ConfigureAwait(false);
                return rows.ToList();
            }
        }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | Step one: turn state-change events into periods. |  |
| 8 | Each change lasts until the next change of the same machine. No next change: until @to. | `Capper  Stopped 05:50 -> 06:10`<br>`Filler  Fault   07:40 -> 08:00 (default)` |
| 10 | Everything before the end of the window, including changes from before its start. | `includes the capper's 05:50 row` |
| 12 | Step two: keep the downtime that touches the window, and cut it to fit. |  |
| 15 | A stop that began before 06:00 counts from 06:00. | `05:50 -> 06:00` |
| 16 | A stop that ends after the window counts until the window ends. |  |
| 18 | Stopped and Fault are both downtime. The period must end after the window starts. | `capper: 06:00-06:10, 07:00-07:05,`<br>`07:30-07:31` |
| 21 | Measure each clipped period in seconds and add them up per machine. | `capper: 600 + 300 + 60 = 960`<br>`filler: 900 + 1200 = 2100` |
| 22 |  | `capper 3, filler 2` |
| 25 | The worst machine first, as a shift report wants it. | `6: 2100 s, 7: 960 s` |

**Why it is written this way**

- State logs store events, and most questions are about periods. `LEAD` turns the one into the other without a self-join: each row borrows the time of the next row of the same machine.
- The default `@to` handles the state that is still going on. Without it the last period of every machine ends in `NULL`, `DATEDIFF` returns `NULL`, and `SUM` skips it without a word.
- There is no lower bound on `ChangedAt` in `periods`, on purpose. The state at 06:00 was set by a row from before 06:00, and only that row knows it.
- Clipping before measuring makes each period count only its part inside the window, which is also what makes shift reports add up to the day report.
- `State <> N'Running'` instead of listing the stop states: a new state such as 'Setup' is counted as downtime until someone decides otherwise, which is the safer mistake for an availability figure.
- Machines with no downtime do not appear. A report that must list every machine starts from `dbo.Equipment` with a `LEFT JOIN`, as in exercise 1.

## Exercise 4

### EquipmentTree.GetSubtreeAsync

*Traced with rootId 2, Packaging*

![Line-by-line walkthrough of EquipmentTree.GetSubtreeAsync](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
        public static async Task<List<EquipmentNode>> GetSubtreeAsync(string connectionString,
            int rootId)
        {
            const string sql = @"
WITH tree AS
(
    SELECT Id, Name, Level, 0 AS Depth, CAST(Name AS nvarchar(400)) AS Path
    FROM dbo.Equipment
    WHERE Id = @rootId

    UNION ALL

    SELECT child.Id, child.Name, child.Level, parent.Depth + 1,
           CAST(parent.Path + N' / ' + child.Name AS nvarchar(400))
    FROM dbo.Equipment AS child
    JOIN tree AS parent ON child.ParentId = parent.Id
)
SELECT Id, Name, Level, Depth, Path
FROM tree
ORDER BY Path
OPTION (MAXRECURSION 32);";

            using (var connection = new SqlConnection(connectionString))
            {
                var rows = await connection.QueryAsync<EquipmentNode>(sql,
                    new { rootId }).ConfigureAwait(false);
                return rows.ToList();
            }
        }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | A recursive CTE: it will refer to itself further down. |  |
| 7–9 | The anchor: the starting node, at depth 0, its own name as the path. | `Packaging  depth 0` |
| 11 | Everything below is added to what the anchor found, round after round. |  |
| 13–14 | The recursive part: children of the rows found so far, one level deeper, the path extended. | `round 1: Line 1, Line 2`<br>`round 2: Filler 1, Capper 1, Filler 2`<br>`round 3: nothing -> stop` |
| 16 | Here the CTE reads itself: 'tree' means the rows of the previous round. |  |
| 20 | Sorting by the path puts every node right under its parent. | `Packaging`<br>`Packaging / Line 1`<br>`Packaging / Line 1 / Capper 1 ...` |
| 21 | A loop in the data would never stop finding rows. After 32 rounds: error 530. |  |
| 25 |  | `6 nodes` |

**Why it is written this way**

- A recursive CTE walks a tree of any depth in one statement. The alternatives are a round trip per level, or a fixed number of self-joins that silently stops at the depth it was written for.
- Both halves `CAST` the path to `nvarchar(400)`. A recursive CTE requires identical column types in the anchor and the recursive part, and a concatenation would otherwise have a different length each round.
- `UNION ALL` is required. Duplicates cannot happen in a real tree, and if they do it is a loop, which `MAXRECURSION` catches.
- 32 levels is far deeper than any plant model. The default limit is 100; a lower explicit one documents the expectation and fails a loop sooner.
- The path doubles as a sort key that keeps children under their parent. For very large trees, SQL Server's `hierarchyid` type is the indexed version of the same idea.

## Exercise 5

### SettingsWriter.SaveAsync

*Traced with Speed 130 (changed), Temperature 72 (same), Pressure 2.5 (new) for machine 6*

![Line-by-line walkthrough of SettingsWriter.SaveAsync](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
        public static async Task<SaveResult> SaveAsync(string connectionString, int machineId,
            IDictionary<string, string> settings)
        {
            var rows = new DataTable();
            rows.Columns.Add("Name", typeof(string));
            rows.Columns.Add("Value", typeof(string));
            foreach (var pair in settings)
            {
                rows.Rows.Add(pair.Key, pair.Value);
            }

            const string sql = @"
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

UPDATE s
SET    s.Value = r.Value
FROM   dbo.MachineSettings AS s WITH (UPDLOCK, HOLDLOCK)
JOIN   @rows AS r ON r.Name = s.Name
WHERE  s.MachineId = @machineId
  AND  s.Value <> r.Value COLLATE Latin1_General_BIN2;
DECLARE @updated int = @@ROWCOUNT;

INSERT INTO dbo.MachineSettings (MachineId, Name, Value)
SELECT @machineId, r.Name, r.Value
FROM   @rows AS r
WHERE  NOT EXISTS (SELECT 1
                   FROM dbo.MachineSettings AS s WITH (UPDLOCK, HOLDLOCK)
                   WHERE s.MachineId = @machineId AND s.Name = r.Name);
DECLARE @inserted int = @@ROWCOUNT;

COMMIT TRANSACTION;

SELECT @inserted AS Inserted,
       @updated  AS Updated,
       (SELECT COUNT(*) FROM @rows) - @inserted - @updated AS Unchanged;";

            using (var connection = new SqlConnection(connectionString))
            {
                return await connection.QuerySingleAsync<SaveResult>(
                    sql, new { machineId,
                        rows = rows.AsTableValuedParameter("dbo.SettingList") }).ConfigureAwait(false);
            }
        }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4–6 | A DataTable with the same columns as the table type dbo.SettingList. |  |
| 9 | One row per setting. 3 here, 3,000 for a recipe import. | `Speed 130`<br>`Temperature 72`<br>`Pressure 2.5` |
| 13–15 | No 'rows affected' chatter, any error rolls everything back, one transaction. |  |
| 17–22 | Update only the rows that exist AND whose value differs, compared character by character. | `Speed: 120 -> 130`<br>`Temperature: 72 = 72, skipped` |
| 23 | Read @@ROWCOUNT at once, before another statement overwrites it. | `@updated = 1` |
| 25–30 | Insert the names that do not exist yet. UPDLOCK, HOLDLOCK: a second caller waits. | `Pressure 2.5` |
| 31 |  | `@inserted = 1` |
| 33 |  |  |
| 35–37 | One row that reports what happened. Unchanged is what is left. | `1 inserted, 1 updated,`<br>`3 - 1 - 1 = 1 unchanged` |
| 43 | The whole DataTable is ONE parameter, @rows. One round trip. |  |

**Why it is written this way**

- A table-valued parameter sends any number of rows as one parameter. That avoids a round trip per row and the 2,100-parameter limit, and the server reuses one plan however long the list is.
- `UPDATE` then `INSERT ... WHERE NOT EXISTS` in one transaction is the plain-SQL upsert. `MERGE` does the same in one statement and needs the same lock hint; the tour shows it.
- `UPDLOCK, HOLDLOCK` makes the 'is it there?' check and the write one unit. Without it, two callers can both see 'missing' and both insert, and one gets a duplicate-key error.
- Only rows whose value really differs are updated. 'Updated' then means something, and change tracking, temporal tables and triggers do not record changes that are not changes.
- `COLLATE Latin1_General_BIN2` compares exact characters. The default collation is case-insensitive, so 'auto' to 'AUTO' would otherwise be treated as no change.
- `SET XACT_ABORT ON` turns any error into a full rollback. Without it some errors leave the transaction open and half done.

## Exercise 6

### RecipeHistory.GetAsOfAsync

*Traced with recipe 1 at a moment between ana's and ben's edits*

![Line-by-line walkthrough of RecipeHistory.GetAsOfAsync](../media/sol6a.gif)

<sub>[Open as a video](../media/sol6a.mp4) to pause on any step.</sub>

```csharp
        public static async Task<RecipeVersion> GetAsOfAsync(string connectionString, int id,
            DateTime atUtc)
        {
            const string sql = @"
SELECT Id, Name, TargetTemp, MixSeconds, ChangedBy, ValidFrom, ValidTo
FROM   dbo.Recipes FOR SYSTEM_TIME AS OF @at
WHERE  Id = @id;";

            var parameters = new DynamicParameters();
            parameters.Add("id", id);
            parameters.Add("at", atUtc, DbType.DateTime2);

            using (var connection = new SqlConnection(connectionString))
            {
                return await connection.QuerySingleOrDefaultAsync<RecipeVersion>(sql,
                    parameters).ConfigureAwait(false);
            }
        }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 6 | Read the table as it was at @at. SQL Server looks in the current rows and the history. | `versions: 85.0 seed, 90.0 ana, 88.0 ben` |
| 7 | The rest is ordinary SQL. | `@id = 1` |
| 10 |  |  |
| 11 | Send the time as datetime2. A plain DateTime would go as datetime, rounded to 1/300 s. | `@at = 2026-...T..:..:..123 (UTC)` |
| 15 | One version, or null if the recipe did not exist at that moment. | `90.0 °C, by ana` |

**Why it is written this way**

- With a temporal table the history is kept by the server for every write, from every program. No application code can forget to record a change.
- `FOR SYSTEM_TIME AS OF` returns the row whose `ValidFrom <= @at < ValidTo`, from the current table or the history table, without you naming the history table.
- `DbType.DateTime2` matters because the period columns are `datetime2(3)`. `datetime` is rounded to 0, 3 or 7 milliseconds, which can pick the neighbouring version for edits close together.
- The parameter is UTC, like the period columns. Conversion from the plant's local time belongs at the edge of the program, once.

### RecipeHistory.GetHistoryAsync

*Traced with recipe 1 after two edits*

![Line-by-line walkthrough of RecipeHistory.GetHistoryAsync](../media/sol6b.gif)

<sub>[Open as a video](../media/sol6b.mp4) to pause on any step.</sub>

```csharp
        public static async Task<List<RecipeVersion>> GetHistoryAsync(string connectionString,
            int id)
        {
            const string sql = @"
SELECT Id, Name, TargetTemp, MixSeconds, ChangedBy, ValidFrom, ValidTo
FROM   dbo.Recipes FOR SYSTEM_TIME ALL
WHERE  Id = @id
ORDER BY ValidFrom;";

            using (var connection = new SqlConnection(connectionString))
            {
                var rows = await connection.QueryAsync<RecipeVersion>(sql,
                    new { id }).ConfigureAwait(false);
                return rows.ToList();
            }
        }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 6 | Every version: the current row and all rows in the history table. |  |
| 8 | Oldest first. Each version ends exactly where the next begins. | `85.0 seed  -> 90.0 ana`<br>`90.0 ana   -> 88.0 ben`<br>`88.0 ben   -> 9999-12-31` |
| 12 |  | `3 versions` |

**Why it is written this way**

- `ALL` is what an investigation screen shows: every version with its time range and the `ChangedBy` value that the application wrote.
- The current version's `ValidTo` is the maximum `datetime2` value. Screens usually show it as 'current'.

## Exercise 7

### ReportJoiner.Combine

*Traced with PO-1001 (2 passed), PO-1002 (lab wrote 'po-1002 '), PO-1003 (no results)*

![Line-by-line walkthrough of ReportJoiner.Combine](../media/sol7.gif)

<sub>[Open as a video](../media/sol7.mp4) to pause on any step.</sub>

```csharp
public static List<OrderQuality> Combine(IEnumerable<WorkOrder> orders,
    IEnumerable<LabResult> results)
{
    var resultsByOrder = results.ToLookup(r => Key(r.OrderNo));
    var report = new List<OrderQuality>();

    foreach (var order in orders)
    {
        var passed = 0;
        var failed = 0;
        foreach (var result in resultsByOrder[Key(order.OrderNo)])
        {
            if (result.Passed) passed++;
            else failed++;
        }

        var status = passed + failed == 0 ? "not tested"
                   : failed > 0 ? "blocked"
                   : "released";
        report.Add(new OrderQuality(order.OrderNo, order.Product, passed, failed, status));
    }

    return report;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Read the lab results ONCE, grouped by normalised order number. | `PO-1001 -> salt ✓, visc ✓`<br>`PO-1002 -> salt ✗` |
| 7 | Walk the work orders in their own order. | `order = PO-1001` |
| 11 | One lookup, not a search. A missing key gives an empty list. | `2 results` |
| 13–14 | Count both in the same pass. | `passed 2, failed 0` |
| 17–19 | No results, any failure, or all passed. | `PO-1001 released`<br>`PO-1002 blocked`<br>`PO-1003 not tested` |
| 20 | Keep the ERP's spelling of the order number in the report. |  |

**Why it is written this way**

- `ToLookup` is a hash table from a key to all its items. Building it reads `results` once; each lookup afterwards takes the same short time however many results there are. This is the hash join that a database uses inside.
- `ToLookup`, not `ToDictionary`: an order has many results, and a dictionary throws on the second one.
- The normalising function is used on both sides. Normalising only one side is the classic version of this bug.
- Counting passed and failed in one loop reads each order's results once. Two `Count(...)` calls would read them twice, which is fine here but is the habit that makes the slow version.
- Results for unknown orders are simply never asked for. Logging them (`resultsByOrder` keys that no order used) is a useful extra in real reports.

## Exercise 8

### LinqReports.AverageTemperatures

*Traced with 2026-03-02, the four machines that sent readings that day*

![Line-by-line walkthrough of LinqReports.AverageTemperatures](../media/sol8a.gif)

<sub>[Open as a video](../media/sol8a.mp4) to pause on any step.</sub>

```csharp
public static IQueryable<MachineAverage> AverageTemperatures(PlantContext db, DateTime start,
    DateTime end)
{
    return from r in db.Readings
           where r.ReadAt >= start && r.ReadAt < end
           join e in db.Equipment on r.MachineId equals e.Id
           group r by new { e.Id, e.Name } into g
           orderby g.Key.Id
           select new MachineAverage
           {
               MachineId = g.Key.Id,
               MachineName = g.Key.Name,
               Count = g.Count(),
               Average = g.Average(x => x.Temperature),
           };
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Nothing runs here. This builds a description of a query. |  |
| 5 | Becomes WHERE in SQL. | `start 2026-03-02, end 2026-03-03` |
| 6 | Becomes an INNER JOIN on the machine Id. |  |
| 7 | GROUP BY two columns, with an anonymous type as the key. | `g.Key = { Id = 6, Name = Filler 1 }` |
| 8 |  |  |
| 9–14 | An object initialiser EF6 can translate: COUNT(*) and AVG(Temperature). | `6 Filler 1  4  72.475`<br>`7 Capper 1  2  40.6` |

**Why it is written this way**

- The method returns `IQueryable`. The caller decides when it runs (`ToList()`), and the whole question, filter, join, group and averages, becomes one SQL statement.
- EF6 can project into your own class only with an object initialiser and a parameterless constructor. A constructor with arguments is refused.
- `group ... by new { e.Id, e.Name }` gives both columns to the result without a second query for the name.
- `query.ToString()` shows the SQL. The test checks it for `GROUP BY` and `AVG(`, proving the work is done by the database.

### LinqReports.LatestReadings

*Traced with the seeded readings*

![Line-by-line walkthrough of LinqReports.LatestReadings](../media/sol8b.gif)

<sub>[Open as a video](../media/sol8b.mp4) to pause on any step.</sub>

```csharp
public static IQueryable<Reading> LatestReadings(PlantContext db)
{
    return db.Readings
        .GroupBy(r => r.MachineId)
        .Select(g => g.OrderByDescending(r => r.ReadAt).ThenByDescending(r =>
            r.Id).FirstOrDefault())
        .OrderBy(r => r.MachineId);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | One group per machine. |  |
| 6 | In each group: newest first, the tie-breaker, take the first. | `Filler 1 -> Id 6, 73.4` |
| 7 | EF6 writes this as OUTER APPLY ... TOP (1): one statement for all machines. | `6, 7, 8, 9` |

**Why it is written this way**

- This is the LINQ form of 'newest per group'. EF6 translates it into `OUTER APPLY (SELECT TOP (1) ... ORDER BY ...)` per machine, the same shape as `CROSS APPLY` in the tour.
- On large tables with an index on `(MachineId, ReadAt)` that plan is fast. Without one, the `ROW_NUMBER` query of exercise 1 is often faster: module 37 shows how to compare.
- The same tie-breaker as exercise 1, so both methods agree on which reading is the newest.

### LinqReports.ReadingsPerDay

*Traced with Filler 1: two readings on 1 March, four on 2 March*

![Line-by-line walkthrough of LinqReports.ReadingsPerDay](../media/sol8c.gif)

<sub>[Open as a video](../media/sol8c.mp4) to pause on any step.</sub>

```csharp
public static IQueryable<DailyReadings> ReadingsPerDay(PlantContext db, int machineId)
{
    return db.Readings
        .Where(r => r.MachineId == machineId)
        .GroupBy(r => DbFunctions.TruncateTime(r.ReadAt))
        .OrderBy(g => g.Key)
        .Select(g => new DailyReadings
        {
            Day = g.Key.Value,
            Count = g.Count(),
            Highest = g.Max(r => r.Temperature),
        });
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 |  | `machineId = 6` |
| 5 | The date part, computed by SQL Server. r.ReadAt.Date would fail at run time in EF6. | `2026-03-01, 2026-03-02` |
| 6 |  |  |
| 9–11 | TruncateTime returns DateTime?, hence .Value. Count and Max become COUNT and MAX. | `03-01  2  70.5`<br>`03-02  4  73.4` |

**Why it is written this way**

- EF6 translates only what it knows. `DateTime.Date` is not on its list; `DbFunctions.TruncateTime` is. EF Core translates `.Date` directly.
- Unit tests over in-memory lists do not catch this, because LINQ to Objects runs `.Date` happily. The test here asks EF6 for the SQL, which fails the same way the real database call would.
- Grouping by a computed expression cannot use an index on `ReadAt` for the grouping. For big tables, a computed, indexed date column or a range per day is the faster design.
