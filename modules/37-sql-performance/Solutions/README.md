# Solutions explained · 37 · SQL Server performance and concurrency

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### QueryMeter.ParseLogicalReads

*Traced with one message holding two lines for Readings and one for a worktable*

![Line-by-line walkthrough of QueryMeter.ParseLogicalReads](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
public static Dictionary<string, long> ParseLogicalReads(string message)
{
    var reads = new Dictionary<string, long>(StringComparer.Ordinal);
    foreach (Match match in TableLine.Matches(message))
    {
        var table = match.Groups[1].Value;
        long count;
        reads.TryGetValue(table, out count);
        reads[table] = count + long.Parse(match.Groups[2].Value);
    }

    return reads;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | One total per table name. Ordinal: table names are compared exactly. |  |
| 4 | The regex finds every 'Table '...'. Scan count n, logical reads n' line in the text. | `Table 'Readings' ... logical reads 1712`<br>`Table 'Worktable' ... logical reads 0`<br>`Table 'Readings' ... logical reads 6` |
| 6 | Group 1 is the name between the quotes. | `Readings` |
| 8 | The total so far, or 0 the first time this table appears. | `Readings: 0, then 1712` |
| 9 | Group 2 is the number of logical reads. Add it. | `Readings  1718`<br>`Worktable    0` |
| 12 | Lines about time, rows affected or anything else never matched the regex. |  |

**Why it is written this way**

- One `InfoMessage` can carry several lines, and one table can appear more than once (a self-join, a subquery). Adding up per table gives the number you compare between two versions.
- The regex is compiled once, in a static field, and only reads the two parts it needs. The rest of the line (physical reads, read-ahead reads, LOB reads) changes with the cache and is not useful for comparing queries.
- `long`, not `int`: a scan of a big table on a real server can read billions of pages over a day of measurements.
- Everything that does not match is ignored on purpose. SQL Server mixes STATISTICS IO lines with other messages (PRINT output, 'rows affected'), and a parser that throws on those would break the measurement.

### QueryMeter.MeasureAsync

*Traced with the dashboard query for machine 7, without an index*

![Line-by-line walkthrough of QueryMeter.MeasureAsync](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
public static async Task<Measurement> MeasureAsync(string connectionString, string sql,
    object parameters = null)
{
    var result = new Measurement();
    using (var connection = new SqlConnection(connectionString))
    {
        connection.InfoMessage += (sender, e) =>
        {
            foreach (var pair in ParseLogicalReads(e.Message))
            {
                long count;
                result.ReadsPerTable.TryGetValue(pair.Key, out count);
                result.ReadsPerTable[pair.Key] = count + pair.Value;
            }
        };

        await connection.OpenAsync().ConfigureAwait(false);
        await connection.ExecuteAsync("SET STATISTICS IO ON;").ConfigureAwait(false);

        var watch = Stopwatch.StartNew();
        var rows = await connection.QueryAsync(sql, parameters).ConfigureAwait(false);
        watch.Stop();

        result.Rows = rows.Count();
        result.Elapsed = watch.Elapsed;
    }

    result.LogicalReads = result.ReadsPerTable.Values.Sum();
    return result;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 7 | Subscribe before opening. Every message the server sends arrives here. |  |
| 9 | Parse each message and add its reads to the running totals. | `Readings: 1712` |
| 17 |  |  |
| 18 | On THIS connection: the setting belongs to the session, not to the server. |  |
| 20 | Time it too. It is reported, never compared. |  |
| 21 | Run the query. Dapper reads all the rows before returning. | `rows: 1,072` |
| 24 |  | `Elapsed 00:00:00.31` |
| 28 | The total over all tables: one number to compare. | `LogicalReads 1712` |

**Why it is written this way**

- The handler is attached before `OpenAsync` so that no message can be missed. Messages for a statement can arrive while its rows are still being read.
- `SET STATISTICS IO ON` is sent as its own statement on the same connection. A different connection (or a pooled one reset in between) would not have it switched on.
- The query and the measurement use the same connection and the same parameters as the code being measured. Measuring a hand-typed copy of the SQL in SSMS often gives a different plan (other SET options, other parameter types).
- Elapsed time is kept in the result for the report, but comparisons use `LogicalReads`: it does not change with the cache or with what else the server is doing.

## Exercise 2

### SargableQueries

*Traced with machine 7, 2026-01-10 14:30, status 'ALARM' and 150 °F*

![Line-by-line walkthrough of SargableQueries](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
    public static class SargableQueries
    {
        public static CommandDefinition CountOnDay(int machineId, DateTime day)
        {
            const string sql = @"
SELECT COUNT(*) FROM dbo.Readings
WHERE MachineId = @machineId AND ReadAt >= @dayStart AND ReadAt < @nextDay;";

            return new CommandDefinition(sql, new { machineId, dayStart = day.Date,
                nextDay = day.Date.AddDays(1) });
        }

        public static CommandDefinition CountByStatus(string status)
        {
            const string sql = @"
SELECT COUNT(*) FROM dbo.Readings
WHERE Status = @status;";

            return new CommandDefinition(sql, new { status = new DbString { Value = status,
                IsAnsi = true, Length = 10 } });
        }

        public static CommandDefinition CountHotterThanFahrenheit(int machineId, decimal fahrenheit)
        {
            const string sql = @"
SELECT COUNT(*) FROM dbo.Readings
WHERE MachineId = @machineId AND Temperature > (@fahrenheit - 32) * 5 / 9;";

            return new CommandDefinition(sql, new { machineId, fahrenheit });
        }
    }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 7 | The column stands alone: the index can seek to the start of the day and stop at the next. |  |
| 9 | The day is cut in C#, once. The time of day is thrown away. | `dayStart 2026-01-10 00:00`<br>`nextDay  2026-01-11 00:00` |
| 17 | This SQL was always fine. The problem was the parameter's type. |  |
| 19 | IsAnsi: send varchar, like the column. Length 10: the column's size, so every call shares one plan. | `@status varchar(10) = 'ALARM'` |
| 27 | The arithmetic moved to the parameter side: done once, not once per row. | `(150 - 32) * 5 / 9 = 65.55` |
| 29 | decimal, like the column, so no conversion on either side. |  |

**Why it is written this way**

- 'Sargable' means a predicate SQL Server can use to seek an index. The rule of thumb: the indexed column alone on one side, nothing done to it (no function, no arithmetic, no conversion).
- A half-open range `>= day AND < next day` is correct for every type of date column (`datetime`, `datetime2`, any precision). `<= 23:59:59` misses the last second's fractions, and `BETWEEN` includes midnight of the next day.
- Dapper sends a C# `string` as `nvarchar(4000)`. Comparing an `nvarchar` parameter with a `varchar` column makes SQL Server convert the column (nvarchar wins the type precedence), every row. `DbString` with `IsAnsi = true` fixes it at the call site, and the fixed `Length` stops a new plan for every string length.
- The commands are returned as `CommandDefinition` so that the tests can run them through `QueryMeter` and compare the reads with the slow versions. In real code the method would run the query itself.

## Exercise 3

### IndexDesign.CreateIndexAsync

*The dashboard: WHERE MachineId = @m AND ReadAt >= @from ORDER BY ReadAt*

![Line-by-line walkthrough of IndexDesign.CreateIndexAsync](../media/sol3a.gif)

<sub>[Open as a video](../media/sol3a.mp4) to pause on any step.</sub>

```csharp
        public static async Task CreateIndexAsync(string connectionString)
        {
            const string sql = @"
CREATE INDEX IX_Readings_Dashboard
ON dbo.Readings (MachineId, ReadAt)
INCLUDE (Temperature);";

            using (var connection = new SqlConnection(connectionString))
            {
                await connection.ExecuteAsync(sql).ConfigureAwait(false);
            }
        }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | One nonclustered index, named after the query it serves. |  |
| 5 | MachineId first: compared with =. Then ReadAt: the range, and the ORDER BY. | `7 02-01 00:00`<br>`7 02-01 00:15`<br>`7 02-01 00:30 ...` |
| 6 | Stored in the index pages, not sorted by. Now every returned column is in the index. | `reads: 1,712 -> 6` |
| 10 |  |  |

**Why it is written this way**

- Equality columns come first because all the rows for machine 7 are then next to each other in the index, sorted by `ReadAt`. The range on `ReadAt` becomes one continuous stretch, and the `ORDER BY` needs no `Sort`.
- In the other order, `(ReadAt, MachineId)`, the range comes first and SQL Server must read every machine's rows since `@from` and filter them.
- `INCLUDE` makes the index covering: no `Key Lookup` back to the table for each row. Included columns do not belong in the key because nothing filters or sorts by them, and keys are kept in every level of the index.
- Every index is updated by every `INSERT`, and by every `UPDATE` of its columns. One index designed for the hottest query is better than one index per column.

### IndexDesign.UnusedIndexesAsync

*Traced with two indexes: the dashboard's (just used) and IX_Readings_Note (never used)*

![Line-by-line walkthrough of IndexDesign.UnusedIndexesAsync](../media/sol3b.gif)

<sub>[Open as a video](../media/sol3b.mp4) to pause on any step.</sub>

```csharp
        public static async Task<List<string>> UnusedIndexesAsync(string connectionString)
        {
            const string sql = @"
SELECT i.name
FROM sys.indexes AS i
LEFT JOIN sys.dm_db_index_usage_stats AS s
       ON s.object_id = i.object_id AND s.index_id = i.index_id AND s.database_id = DB_ID()
WHERE i.object_id = OBJECT_ID(N'dbo.Readings')
  AND i.type = 2
  AND ISNULL(s.user_seeks, 0) + ISNULL(s.user_scans, 0) + ISNULL(s.user_lookups, 0) = 0
ORDER BY i.name;";

            using (var connection = new SqlConnection(connectionString))
            {
                var names = await connection.QueryAsync<string>(sql).ConfigureAwait(false);
                return names.ToList();
            }
        }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | Every index of every table in this database. |  |
| 6 | Usage counters. An index never used since the server started has NO row here. |  |
| 7 | The view covers all databases. Index ids repeat between databases. |  |
| 8 | Only this table. |  |
| 9 | Nonclustered only. The clustered index IS the table. |  |
| 10 | No row means NULL: count it as 0. Seeks, scans and lookups by queries, all zero. | `IX_Readings_Dashboard  seeks 1`<br>`IX_Readings_Note       0` |
| 11 |  |  |
| 15 |  | `IX_Readings_Note` |

**Why it is written this way**

- The `LEFT JOIN` is the whole trick. With an inner join, the indexes that were never used (the ones we are looking for) disappear from the result.
- `user_updates` is left out on purpose: it counts the writes that maintain the index, which is the cost, not a use.
- The counters start from zero when SQL Server restarts. Before dropping an index, check that the server has run through a full business cycle (month end, the yearly report) since then.
- This is the read-only half: it lists candidates. Dropping them stays a human decision, made with the people who own the reports.

## Exercise 4

### PlanReader.FindProblems

*Traced with a plan that has a Sort over a Nested Loops of an Index Seek and a Key Lookup*

![Line-by-line walkthrough of PlanReader.FindProblems](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public static List<string> FindProblems(string planXml)
{
    var plan = XDocument.Parse(planXml);
    var problems = new List<string>();

    foreach (var convert in plan.Descendants(Ns + "PlanAffectingConvert"))
    {
        problems.Add("Implicit conversion: " + (string)convert.Attribute("Expression"));
    }

    foreach (var op in plan.Descendants(Ns + "RelOp"))
    {
        var physical = (string)op.Attribute("PhysicalOp");
        var access = op.Elements(Ns + "IndexScan").Concat(op.Elements(Ns + "TableScan")).FirstOrDefault();
        var obj = access == null ? null : access.Element(Ns + "Object");
        var table = obj == null ? "" : (string)obj.Attribute("Table");
        var index = obj == null ? "" : (string)obj.Attribute("Index");
        var lookup = access == null ? null : (string)access.Attribute("Lookup");

        if (lookup == "true" || lookup == "1")
        {
            problems.Add("Key Lookup on " + table);
        }
        else if (physical == "Table Scan")
        {
            problems.Add("Table Scan on " + table);
        }
        else if (physical == "Index Scan" || physical == "Clustered Index Scan")
        {
            problems.Add(physical + " on " + table + "." + index);
        }
        else if (physical == "Sort")
        {
            var spilled = op.Elements(Ns + "Warnings").Elements(Ns + "SpillToTempDb").Any();
            problems.Add(spilled ? "Sort, spilled to tempdb" : "Sort");
        }
    }

    return problems;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The plan is ordinary XML. Every element is in the showplan namespace, Ns. |  |
| 6 | Conversion warnings first: they are usually the cause of the scans below. |  |
| 11 | Every operator, in document order: the root first, then its inputs. | `Sort`<br>`Nested Loops`<br>`Index Seek`<br>`Clustered Index Seek` |
| 13 | PhysicalOp names the operator. |  |
| 14 | The operator's own IndexScan or TableScan element, if it reads a table. |  |
| 18 | A Key Lookup is a clustered seek whose IndexScan has Lookup="true". |  |
| 20 | Checked before the scans, because it is a seek by PhysicalOp. | `Key Lookup on [Readings]` |
| 24 |  |  |
| 28 | Both scan kinds, with the index name. |  |
| 32 |  |  |
| 34 | A Sort that ran out of its memory grant has a SpillToTempDb warning. | `Sort` |
| 39 |  | `Sort`<br>`Key Lookup on [Readings]` |

**Why it is written this way**

- `Ns + "RelOp"` builds an `XName` in the showplan namespace. Without it, `Descendants("RelOp")` silently finds nothing, the most common mistake with these plans.
- `op.Elements(...)` (children only), not `Descendants`, for the operator's own `IndexScan`: a `Descendants` search would also find the `IndexScan` of every operator below it and report the wrong table.
- Conversion warnings are listed first because an implicit conversion on a column is usually why the scan that follows it exists. Fix the type and the scan often becomes a seek.
- Seeks, joins and aggregates are not listed. The tool points at the few patterns worth looking at first; it is not a replacement for reading the plan.

## Exercise 5

### TotalsReader.ReadGoodAsync

*Traced with a controller holding an open UPDATE that sets Good = 999 on line 1*

![Line-by-line walkthrough of TotalsReader.ReadGoodAsync](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public static async Task<int> ReadGoodAsync(string connectionString, int lineId)
{
    using (var connection = new SqlConnection(connectionString))
    {
        await connection.OpenAsync().ConfigureAwait(false);
        using (var transaction = connection.BeginTransaction(IsolationLevel.Snapshot))
        {
            var good = await connection.QuerySingleAsync<int>(
                "SELECT Good FROM dbo.LineTotals WHERE LineId = @lineId;", new { lineId },
                    transaction).ConfigureAwait(false);
            transaction.Commit();
            return good;
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | The transaction needs an open connection. |  |
| 6 | Snapshot: read the data as it was committed when the transaction first reads. |  |
| 8 | The row is locked by the writer. Snapshot does not ask for that lock: it reads the committed version. | `Good = 100 (not 999)` |
| 9 | Pass the transaction to Dapper, or the command runs outside it. |  |
| 11 | Nothing was changed. Commit ends the snapshot cleanly. |  |
| 12 |  | `100` |

**Why it is written this way**

- Under `READ COMMITTED` (the default) this read waits until the writer finishes. Under `NOLOCK` it returns 999, a value that may be rolled back and never exist. `Snapshot` returns the last committed value, without waiting.
- Snapshot needs the database setting `ALLOW_SNAPSHOT_ISOLATION ON`. Without it `BeginTransaction(Snapshot)` fails on the first read, which is a clear error, unlike `NOLOCK`'s silent wrong answers.
- The alternative many shops use is `READ_COMMITTED_SNAPSHOT ON` for the whole database: every `READ COMMITTED` read then works like this, with no code change. It is a database-wide decision, so it is in the README, not in the code.
- Row versions are kept in tempdb. Long-running snapshot transactions make tempdb grow, so the transaction is as short as the read.

## Exercise 6

### StockMover.MoveAsync

*Traced with move(2 -> 1, 10) while move(1 -> 2, 10) runs*

![Line-by-line walkthrough of StockMover.MoveAsync](../media/sol6a.gif)

<sub>[Open as a video](../media/sol6a.mp4) to pause on any step.</sub>

```csharp
public static async Task<bool> MoveAsync(string connectionString, int fromBin, int toBin, int qty)
{
    const string sql = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
UPDATE dbo.Bins SET Qty = Qty + CASE WHEN Id = @fromBin THEN -@qty ELSE @qty END WHERE Id = @first;
UPDATE dbo.Bins SET Qty = Qty + CASE WHEN Id = @fromBin THEN -@qty ELSE @qty END WHERE Id = @second;
COMMIT TRANSACTION;";

    var first = Math.Min(fromBin, toBin);
    var second = Math.Max(fromBin, toBin);
    try
    {
        using (var connection = new SqlConnection(connectionString))
        {
            await connection.ExecuteAsync(sql, new { fromBin, qty, first,
                second }).ConfigureAwait(false);
        }

        return true;
    }
    catch (SqlException ex) when (ex.Number == 547)
    {
        return false;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Any error rolls back the whole transaction, not just the failed statement. |  |
| 5 |  |  |
| 6 | First the bin with the LOWER Id, whatever the direction. -qty if it is the source, +qty if not. | `@first = 1 (the target here)` |
| 7 | Then the higher one. | `@second = 2 (the source)` |
| 10 | The order is decided in C#: lowest Id first. | `first 1, second 2` |
| 16 | The other move also locks bin 1 first: one of them waits, neither deadlocks. |  |
| 20 |  |  |
| 22 | 547: the CHECK (Qty >= 0) failed. Not enough stock; XACT_ABORT undid everything. | `false` |

**Why it is written this way**

- Locking in one global order (here: by `Id`) makes a deadlock between two moves impossible. A deadlock needs a cycle, A waits for B while B waits for A, and a cycle cannot form when everyone climbs the same ladder.
- The `CASE` puts the sign inside the statement, so the two statements are the same shape whichever bin is the source.
- The `CHECK` constraint enforces 'no negative stock' in the database, for every program that writes to it. The C# only turns error 547 into a business answer (`false`).
- `XACT_ABORT ON` matters because without it a failed statement inside a transaction does not always roll the transaction back, and the first update would stay applied.

### DeadlockRetry.RunAsync

*Traced with a transaction that is chosen as deadlock victim once, then succeeds*

![Line-by-line walkthrough of DeadlockRetry.RunAsync](../media/sol6b.gif)

<sub>[Open as a video](../media/sol6b.mp4) to pause on any step.</sub>

```csharp
public static async Task<int> RunAsync(Func<Task> work, int maxAttempts)
{
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            await work().ConfigureAwait(false);
            return attempt;
        }
        catch (SqlException ex) when (ex.Number == 1205 && attempt < maxAttempts)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(50 * attempt)).ConfigureAwait(false);
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Count attempts from 1. The loop ends by return or by throw. | `attempt 1` |
| 7 | The WHOLE transaction: it starts and commits inside work. |  |
| 8 |  | `2` |
| 10 | Only deadlocks, and only while attempts are left. Anything else is thrown at once. | `1205, attempt 1 < 3` |
| 12 | A short pause that grows, so the two sessions do not collide again at once. | `50 ms, then 100 ms` |

**Why it is written this way**

- Error 1205 means SQL Server rolled the victim's transaction back completely. Nothing of it happened, so running the whole transaction again is safe. Retrying one statement of it would not be.
- The exception filter (`when`) keeps the original exception and stack trace when it is not handled: on the last attempt, or for any other error, it flows to the caller untouched.
- Other errors are not retried. A constraint violation, a timeout or a bug fails the same way the second time, and retrying hides it.
- Module 24's backoff with jitter is the general version of this pause. For deadlocks a short, growing delay is enough, because the other session is about to finish.

## Exercise 7

### Purger.PurgeAsync

*Traced with 12,000 events from 2025, cutoff 2026-01-01, batches of 4,000*

![Line-by-line walkthrough of Purger.PurgeAsync](../media/sol7.gif)

<sub>[Open as a video](../media/sol7.mp4) to pause on any step.</sub>

```csharp
public static async Task<int> PurgeAsync(string connectionString, DateTime cutoff, int batchSize,
    Action<int> onBatch)
{
    if (batchSize < 1 || batchSize > 4000)
    {
        throw new ArgumentOutOfRangeException(nameof(batchSize), batchSize,
            "Use 1 to 4,000 rows per batch.");
    }

    const string sql = "DELETE TOP (@batchSize) FROM dbo.OldEvents WHERE At < @cutoff;";
    var total = 0;
    using (var connection = new SqlConnection(connectionString))
    {
        await connection.OpenAsync().ConfigureAwait(false);
        while (true)
        {
            var deleted = await connection.ExecuteAsync(sql, new { batchSize,
                cutoff }).ConfigureAwait(false);
            if (deleted > 0)
            {
                total += deleted;
                if (onBatch != null) onBatch(deleted);
            }

            if (deleted < batchSize) break;
        }
    }

    return total;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Under about 5,000 row locks, so SQL Server never takes a lock on the whole table. |  |
| 10 | At most one batch of old rows. On its own it commits by itself: a short transaction. |  |
| 14 | One connection for the whole loop. |  |
| 17 | ExecuteAsync returns the rows the DELETE removed. | `4000, 4000, 4000, 0` |
| 21 |  | `total 12,000` |
| 22 | Progress after every batch that deleted something: a log line, a progress bar. |  |
| 25 | A batch smaller than the limit means nothing old is left. | `0 < 4000: stop` |
| 29 |  | `12,000` |

**Why it is written this way**

- Each batch is its own transaction, so locks are held for milliseconds, the transaction log can be reused between batches, and stopping the job halfway keeps what was already deleted.
- The 4,000 limit is below SQL Server's lock escalation threshold (about 5,000 locks on one table in one statement). Above it, SQL Server may swap the row locks for one table lock, and the line's inserts wait.
- The index on `At` (`IX_OldEvents_At`) makes each batch find its rows directly. Without it, every batch scans the table from the beginning, and the purge slows down as it goes.
- For very large purges, a short `Task.Delay` between batches gives the server room for other work, and running the job at night limits its impact further. Partition switching is the tool for removing whole months at once.
