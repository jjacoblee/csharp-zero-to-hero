from lib import *
from lib import _wrap


class Dedent(Sol):
    """For a member whose verbatim SQL starts at column 0: indent the C# as if the SQL were not there."""

    @classmethod
    def source(cls):
        rows = extract(cls.module, cls.anchor, cls.file, cls.until)
        pad = min(len(r) - len(r.lstrip()) for r in rows if r.strip() and r.startswith(" "))
        rows = [r[pad:] if r.startswith(" " * pad) else r for r in rows]
        return [piece for r in rows for piece in _wrap(r)]


class S37E1a(Sol):
    title = "37 · Solution 1a · QueryMeter.ParseLogicalReads"
    goal = "Traced with one message holding two lines for Readings and one for a worktable"
    module, anchor = "37", "public static Dictionary<string, long> ParseLogicalReads"
    steps = [
        ("var reads = new Dictionary", "One total per table name. Ordinal: table names are compared exactly.", ""),
        ("TableLine.Matches(message)", "The regex finds every 'Table '...'. Scan count n, logical reads n' line in the text.",
         "Table 'Readings' ... logical reads 1712\nTable 'Worktable' ... logical reads 0\nTable 'Readings' ... logical reads 6"),
        ("var table = match.Groups[1].Value", "Group 1 is the name between the quotes.", "Readings"),
        ("reads.TryGetValue(table, out count)", "The total so far, or 0 the first time this table appears.", "Readings: 0, then 1712"),
        ("reads[table] = count + long.Parse", "Group 2 is the number of logical reads. Add it.", "Readings  1718\nWorktable    0"),
        ("return reads", "Lines about time, rows affected or anything else never matched the regex.", ""),
    ]
    why = [
        "One `InfoMessage` can carry several lines, and one table can appear more than once (a self-join, a subquery). Adding up per table gives the number you compare between two versions.",
        "The regex is compiled once, in a static field, and only reads the two parts it needs. The rest of the line (physical reads, read-ahead reads, LOB reads) changes with the cache and is not useful for comparing queries.",
        "`long`, not `int`: a scan of a big table on a real server can read billions of pages over a day of measurements.",
        "Everything that does not match is ignored on purpose. SQL Server mixes STATISTICS IO lines with other messages (PRINT output, 'rows affected'), and a parser that throws on those would break the measurement.",
    ]


class S37E1b(Sol):
    title = "37 · Solution 1b · QueryMeter.MeasureAsync"
    goal = "Traced with the dashboard query for machine 7, without an index"
    module, anchor = "37", "public static async Task<Measurement> MeasureAsync"
    steps = [
        ("connection.InfoMessage +=", "Subscribe before opening. Every message the server sends arrives here.", ""),
        ("foreach (var pair in ParseLogicalReads", "Parse each message and add its reads to the running totals.", "Readings: 1712"),
        ("await connection.OpenAsync()", "", ""),
        ("SET STATISTICS IO ON", "On THIS connection: the setting belongs to the session, not to the server.", ""),
        ("var watch = Stopwatch.StartNew()", "Time it too. It is reported, never compared.", ""),
        ("QueryAsync(sql, parameters)", "Run the query. Dapper reads all the rows before returning.", "rows: 1,072"),
        ("result.Rows = rows.Count()", "", "Elapsed 00:00:00.31"),
        ("result.LogicalReads =", "The total over all tables: one number to compare.", "LogicalReads 1712"),
    ]
    why = [
        "The handler is attached before `OpenAsync` so that no message can be missed. Messages for a statement can arrive while its rows are still being read.",
        "`SET STATISTICS IO ON` is sent as its own statement on the same connection. A different connection (or a pooled one reset in between) would not have it switched on.",
        "The query and the measurement use the same connection and the same parameters as the code being measured. Measuring a hand-typed copy of the SQL in SSMS often gives a different plan (other SET options, other parameter types).",
        "Elapsed time is kept in the result for the report, but comparisons use `LogicalReads`: it does not change with the cache or with what else the server is doing.",
    ]


class S37E2(Sol):
    title = "37 · Solution 2 · SargableQueries"
    goal = "Traced with machine 7, 2026-01-10 14:30, status 'ALARM' and 150 °F"
    module, anchor = "37", "public static class SargableQueries"
    steps = [
        ("ReadAt >= @dayStart AND ReadAt < @nextDay", "The column stands alone: the index can seek to the start of the day and stop at the next.", ""),
        ("dayStart = day.Date", "The day is cut in C#, once. The time of day is thrown away.", "dayStart 2026-01-10 00:00\nnextDay  2026-01-11 00:00"),
        ("WHERE Status = @status", "This SQL was always fine. The problem was the parameter's type.", ""),
        ("new DbString", "IsAnsi: send varchar, like the column. Length 10: the column's size, so every call shares one plan.", "@status varchar(10) = 'ALARM'"),
        ("Temperature > (@fahrenheit - 32) * 5 / 9", "The arithmetic moved to the parameter side: done once, not once per row.", "(150 - 32) * 5 / 9 = 65.55"),
        ("new { machineId, fahrenheit }", "decimal, like the column, so no conversion on either side.", ""),
    ]
    why = [
        "'Sargable' means a predicate SQL Server can use to seek an index. The rule of thumb: the indexed column alone on one side, nothing done to it (no function, no arithmetic, no conversion).",
        "A half-open range `>= day AND < next day` is correct for every type of date column (`datetime`, `datetime2`, any precision). `<= 23:59:59` misses the last second's fractions, and `BETWEEN` includes midnight of the next day.",
        "Dapper sends a C# `string` as `nvarchar(4000)`. Comparing an `nvarchar` parameter with a `varchar` column makes SQL Server convert the column (nvarchar wins the type precedence), every row. `DbString` with `IsAnsi = true` fixes it at the call site, and the fixed `Length` stops a new plan for every string length.",
        "The commands are returned as `CommandDefinition` so that the tests can run them through `QueryMeter` and compare the reads with the slow versions. In real code the method would run the query itself.",
    ]


class S37E3a(Sol):
    title = "37 · Solution 3a · IndexDesign.CreateIndexAsync"
    goal = "The dashboard: WHERE MachineId = @m AND ReadAt >= @from ORDER BY ReadAt"
    module, anchor = "37", "public static async Task CreateIndexAsync"
    steps = [
        ("CREATE INDEX IX_Readings_Dashboard", "One nonclustered index, named after the query it serves.", ""),
        ("ON dbo.Readings (MachineId, ReadAt)", "MachineId first: compared with =. Then ReadAt: the range, and the ORDER BY.", "7 02-01 00:00\n7 02-01 00:15\n7 02-01 00:30 ..."),
        ("INCLUDE (Temperature)", "Stored in the index pages, not sorted by. Now every returned column is in the index.", "reads: 1,712 -> 6"),
        ("ExecuteAsync(sql)", "", ""),
    ]
    why = [
        "Equality columns come first because all the rows for machine 7 are then next to each other in the index, sorted by `ReadAt`. The range on `ReadAt` becomes one continuous stretch, and the `ORDER BY` needs no `Sort`.",
        "In the other order, `(ReadAt, MachineId)`, the range comes first and SQL Server must read every machine's rows since `@from` and filter them.",
        "`INCLUDE` makes the index covering: no `Key Lookup` back to the table for each row. Included columns do not belong in the key because nothing filters or sorts by them, and keys are kept in every level of the index.",
        "Every index is updated by every `INSERT`, and by every `UPDATE` of its columns. One index designed for the hottest query is better than one index per column.",
    ]


class S37E3b(Sol):
    title = "37 · Solution 3b · IndexDesign.UnusedIndexesAsync"
    goal = "Traced with two indexes: the dashboard's (just used) and IX_Readings_Note (never used)"
    module, anchor = "37", "public static async Task<List<string>> UnusedIndexesAsync"
    steps = [
        ("FROM sys.indexes AS i", "Every index of every table in this database.", ""),
        ("LEFT JOIN sys.dm_db_index_usage_stats", "Usage counters. An index never used since the server started has NO row here.", ""),
        ("s.database_id = DB_ID()", "The view covers all databases. Index ids repeat between databases.", ""),
        ("OBJECT_ID(N'dbo.Readings')", "Only this table.", ""),
        ("i.type = 2", "Nonclustered only. The clustered index IS the table.", ""),
        ("ISNULL(s.user_seeks, 0)", "No row means NULL: count it as 0. Seeks, scans and lookups by queries, all zero.", "IX_Readings_Dashboard  seeks 1\nIX_Readings_Note       0"),
        ("ORDER BY i.name", "", ""),
        ("QueryAsync<string>(sql)", "", "IX_Readings_Note"),
    ]
    why = [
        "The `LEFT JOIN` is the whole trick. With an inner join, the indexes that were never used (the ones we are looking for) disappear from the result.",
        "`user_updates` is left out on purpose: it counts the writes that maintain the index, which is the cost, not a use.",
        "The counters start from zero when SQL Server restarts. Before dropping an index, check that the server has run through a full business cycle (month end, the yearly report) since then.",
        "This is the read-only half: it lists candidates. Dropping them stays a human decision, made with the people who own the reports.",
    ]


class S37E4(Sol):
    title = "37 · Solution 4 · PlanReader.FindProblems"
    goal = "Traced with a plan that has a Sort over a Nested Loops of an Index Seek and a Key Lookup"
    module, anchor = "37", "public static List<string> FindProblems"
    steps = [
        ("XDocument.Parse(planXml)", "The plan is ordinary XML. Every element is in the showplan namespace, Ns.", ""),
        ("Descendants(Ns + \"PlanAffectingConvert\")", "Conversion warnings first: they are usually the cause of the scans below.", ""),
        ("Descendants(Ns + \"RelOp\")", "Every operator, in document order: the root first, then its inputs.", "Sort\nNested Loops\nIndex Seek\nClustered Index Seek"),
        ("var physical =", "PhysicalOp names the operator.", ""),
        ("var access =", "The operator's own IndexScan or TableScan element, if it reads a table.", ""),
        ("var lookup =", "A Key Lookup is a clustered seek whose IndexScan has Lookup=\"true\".", ""),
        ("if (lookup == \"true\"", "Checked before the scans, because it is a seek by PhysicalOp.", "Key Lookup on [Readings]"),
        ("else if (physical == \"Table Scan\")", "", ""),
        ("else if (physical == \"Index Scan\"", "Both scan kinds, with the index name.", ""),
        ("else if (physical == \"Sort\")", "", ""),
        ("var spilled =", "A Sort that ran out of its memory grant has a SpillToTempDb warning.", "Sort"),
        ("return problems", "", "Sort\nKey Lookup on [Readings]"),
    ]
    why = [
        "`Ns + \"RelOp\"` builds an `XName` in the showplan namespace. Without it, `Descendants(\"RelOp\")` silently finds nothing, the most common mistake with these plans.",
        "`op.Elements(...)` (children only), not `Descendants`, for the operator's own `IndexScan`: a `Descendants` search would also find the `IndexScan` of every operator below it and report the wrong table.",
        "Conversion warnings are listed first because an implicit conversion on a column is usually why the scan that follows it exists. Fix the type and the scan often becomes a seek.",
        "Seeks, joins and aggregates are not listed. The tool points at the few patterns worth looking at first; it is not a replacement for reading the plan.",
    ]


class S37E5(Sol):
    title = "37 · Solution 5 · TotalsReader.ReadGoodAsync"
    goal = "Traced with a controller holding an open UPDATE that sets Good = 999 on line 1"
    module, anchor = "37", "public static async Task<int> ReadGoodAsync"
    steps = [
        ("await connection.OpenAsync()", "The transaction needs an open connection.", ""),
        ("BeginTransaction(IsolationLevel.Snapshot)", "Snapshot: read the data as it was committed when the transaction first reads.", ""),
        ("QuerySingleAsync<int>", "The row is locked by the writer. Snapshot does not ask for that lock: it reads the committed version.", "Good = 100 (not 999)"),
        ("new { lineId },", "Pass the transaction to Dapper, or the command runs outside it.", ""),
        ("transaction.Commit()", "Nothing was changed. Commit ends the snapshot cleanly.", ""),
        ("return good", "", "100"),
    ]
    why = [
        "Under `READ COMMITTED` (the default) this read waits until the writer finishes. Under `NOLOCK` it returns 999, a value that may be rolled back and never exist. `Snapshot` returns the last committed value, without waiting.",
        "Snapshot needs the database setting `ALLOW_SNAPSHOT_ISOLATION ON`. Without it `BeginTransaction(Snapshot)` fails on the first read, which is a clear error, unlike `NOLOCK`'s silent wrong answers.",
        "The alternative many shops use is `READ_COMMITTED_SNAPSHOT ON` for the whole database: every `READ COMMITTED` read then works like this, with no code change. It is a database-wide decision, so it is in the README, not in the code.",
        "Row versions are kept in tempdb. Long-running snapshot transactions make tempdb grow, so the transaction is as short as the read.",
    ]


class S37E6a(Dedent):
    title = "37 · Solution 6a · StockMover.MoveAsync"
    goal = "Traced with move(2 -> 1, 10) while move(1 -> 2, 10) runs"
    module, anchor = "37", "public static async Task<bool> MoveAsync"
    steps = [
        ("SET XACT_ABORT ON", "Any error rolls back the whole transaction, not just the failed statement.", ""),
        ("BEGIN TRANSACTION", "", ""),
        ("WHERE Id = @first", "First the bin with the LOWER Id, whatever the direction. -qty if it is the source, +qty if not.", "@first = 1 (the target here)"),
        ("WHERE Id = @second", "Then the higher one.", "@second = 2 (the source)"),
        ("var first = Math.Min", "The order is decided in C#: lowest Id first.", "first 1, second 2"),
        ("ExecuteAsync(sql, new { fromBin", "The other move also locks bin 1 first: one of them waits, neither deadlocks.", ""),
        ("return true", "", ""),
        ("ex.Number == 547", "547: the CHECK (Qty >= 0) failed. Not enough stock; XACT_ABORT undid everything.", "false"),
    ]
    why = [
        "Locking in one global order (here: by `Id`) makes a deadlock between two moves impossible. A deadlock needs a cycle, A waits for B while B waits for A, and a cycle cannot form when everyone climbs the same ladder.",
        "The `CASE` puts the sign inside the statement, so the two statements are the same shape whichever bin is the source.",
        "The `CHECK` constraint enforces 'no negative stock' in the database, for every program that writes to it. The C# only turns error 547 into a business answer (`false`).",
        "`XACT_ABORT ON` matters because without it a failed statement inside a transaction does not always roll the transaction back, and the first update would stay applied.",
    ]


class S37E6b(Sol):
    title = "37 · Solution 6b · DeadlockRetry.RunAsync"
    goal = "Traced with a transaction that is chosen as deadlock victim once, then succeeds"
    module, anchor = "37", "public static async Task<int> RunAsync"
    steps = [
        ("for (var attempt = 1; ; attempt++)", "Count attempts from 1. The loop ends by return or by throw.", "attempt 1"),
        ("await work()", "The WHOLE transaction: it starts and commits inside work.", ""),
        ("return attempt", "", "2"),
        ("ex.Number == 1205 && attempt < maxAttempts", "Only deadlocks, and only while attempts are left. Anything else is thrown at once.", "1205, attempt 1 < 3"),
        ("Task.Delay", "A short pause that grows, so the two sessions do not collide again at once.", "50 ms, then 100 ms"),
    ]
    why = [
        "Error 1205 means SQL Server rolled the victim's transaction back completely. Nothing of it happened, so running the whole transaction again is safe. Retrying one statement of it would not be.",
        "The exception filter (`when`) keeps the original exception and stack trace when it is not handled: on the last attempt, or for any other error, it flows to the caller untouched.",
        "Other errors are not retried. A constraint violation, a timeout or a bug fails the same way the second time, and retrying hides it.",
        "Module 24's backoff with jitter is the general version of this pause. For deadlocks a short, growing delay is enough, because the other session is about to finish.",
    ]


class S37E7(Sol):
    title = "37 · Solution 7 · Purger.PurgeAsync"
    goal = "Traced with 12,000 events from 2025, cutoff 2026-01-01, batches of 4,000"
    module, anchor = "37", "public static async Task<int> PurgeAsync"
    steps = [
        ("if (batchSize < 1 || batchSize > 4000)", "Under about 5,000 row locks, so SQL Server never takes a lock on the whole table.", ""),
        ("DELETE TOP (@batchSize)", "At most one batch of old rows. On its own it commits by itself: a short transaction.", ""),
        ("await connection.OpenAsync()", "One connection for the whole loop.", ""),
        ("var deleted = await connection.ExecuteAsync", "ExecuteAsync returns the rows the DELETE removed.", "4000, 4000, 4000, 0"),
        ("total += deleted", "", "total 12,000"),
        ("onBatch(deleted)", "Progress after every batch that deleted something: a log line, a progress bar.", ""),
        ("if (deleted < batchSize) break", "A batch smaller than the limit means nothing old is left.", "0 < 4000: stop"),
        ("return total", "", "12,000"),
    ]
    why = [
        "Each batch is its own transaction, so locks are held for milliseconds, the transaction log can be reused between batches, and stopping the job halfway keeps what was already deleted.",
        "The 4,000 limit is below SQL Server's lock escalation threshold (about 5,000 locks on one table in one statement). Above it, SQL Server may swap the row locks for one table lock, and the line's inserts wait.",
        "The index on `At` (`IX_OldEvents_At`) makes each batch find its rows directly. Without it, every batch scans the table from the beginning, and the purge slows down as it goes.",
        "For very large purges, a short `Task.Delay` between batches gives the server room for other work, and running the job at night limits its impact further. Partition switching is the tool for removing whole months at once.",
    ]
