from lib import *


class S36E1(Sol):
    title = "36 · Solution 1 · LatestReadings.GetAsync"
    goal = "Traced with the seeded plant: Filler 1 has two readings at 06:02"
    module, anchor = "36", "public static async Task<List<LatestReading>> GetAsync"
    steps = [
        ("WITH ranked AS", "A CTE called ranked: a named query that the next part of the statement reads.", ""),
        ("ROW_NUMBER() OVER", "Number every machine's readings, newest first. Same time? The higher Id is newer.", "Filler 1  06:02  Id 6  -> 1\nFiller 1  06:02  Id 5  -> 2\nFiller 1  06:01  Id 4  -> 3\nCapper 1  06:05  Id 8  -> 1"),
        ("FROM dbo.Readings", "Every reading gets its number. Nothing is filtered here: WHERE could not see Rn yet.", ""),
        ("FROM dbo.Equipment AS e", "The outer query starts from the machines: the list that must be complete.", "Filler 1, Capper 1, Filler 2,\nMixer, Oven"),
        ("LEFT JOIN ranked", "Join each machine to its reading number 1. LEFT keeps machines without a match.", "Filler 1 -> 73.4\nOven     -> NULL, NULL"),
        ("WHERE e.Level", "Only machines. Lines and areas are rows of the same table.", ""),
        ("ORDER BY e.Id", "The order the dashboard shows them in.", "6, 7, 8, 9, 10"),
        ("QueryAsync<LatestReading>", "Dapper opens the connection, runs the query, and fills one object per row by column name.", "5 rows"),
        ("return rows.ToList()", "A list, because the caller needs the rows after the connection is closed.", ""),
    ]
    why = [
        "`ROW_NUMBER` with `PARTITION BY` is the standard answer to 'the newest (or the top N) of each group'. Exactly one row per group gets the number 1, whatever ties the data has.",
        "`Id DESC` as a second sort column makes the order unique. Without it, which of two readings at 06:02 is 'first' depends on the plan, and the result can change between runs.",
        "The numbering is done in a CTE because SQL evaluates `WHERE` before window functions. The outer query can then use `Rn` like any column.",
        "`Rn = 1` is part of the `ON`, not the `WHERE`. In the `WHERE` it would remove the machines that have no reading at all, because their `Rn` is `NULL`.",
        "The query starts from `dbo.Equipment`, not from the readings: a dashboard must show every machine, including the one that has gone silent. That one is often the most important row.",
        "One statement for all machines: one round trip whether the plant has five machines or five hundred.",
    ]


class S36E2(Sol):
    title = "36 · Solution 2 · CounterIntervals.GetAsync"
    goal = "Traced with Filler 1's counter: 1000, 1120, 1250, 30 (a restart), 180"
    module, anchor = "36", "public static async Task<List<CounterInterval>> GetAsync"
    steps = [
        ("WITH samples AS", "Step one of three: the samples of one machine, each with its previous sample.", ""),
        ("LAG(SampledAt)", "LAG reads the previous row in SampledAt order. The first row has none: NULL.", "06:00  1000  prev NULL\n06:15  1120  prev 1000\n06:45    30  prev 1250"),
        ("WHERE MachineId = @machineId", "The filter is INSIDE this step, so LAG never looks at another machine's samples.", "@machineId = 6"),
        ("intervals AS", "Step two: turn neighbouring samples into intervals.", ""),
        ("CASE WHEN Value >= PrevValue", "Up: the difference. Down: the PLC restarted and counted from 0, so the new value itself.", "1120 - 1000 = 120\n30 < 1250: reset, 30"),
        ("WHERE PrevValue IS NOT NULL", "The first sample starts no interval.", "4 intervals"),
        ("SUM(Parts) OVER", "Step three: the running total, every interval up to and including this one.", "120, 250, 280, 430"),
        ("ORDER BY ToTime;", "", ""),
        ("QueryAsync<CounterInterval>", "Dapper turns new { machineId } into the parameter @machineId.", ""),
    ]
    why = [
        "`LAG` replaces a self-join (`JOIN` each sample to the one before it) and a C# loop that remembers the previous row. It is one pass over the rows, in the database.",
        "Absolute counters are what PLCs and most devices give you. They reset on restart and roll over at their maximum. Treating a drop as a reset is the standard rule (module 24's `ProductionTally` uses the same idea).",
        "The `CASE` is in a second CTE because the running total needs `Parts`, and an alias cannot be used in the `SELECT` that defines it, nor can window functions be nested.",
        "`ROWS UNBOUNDED PRECEDING` makes the running total count row by row. The default frame (`RANGE`) treats rows with the same `ORDER BY` value as one step and is slower.",
        "Each step has a name, so the query reads top to bottom like a small program, and each CTE can be run on its own while debugging.",
    ]


class S36E3(Sol):
    title = "36 · Solution 3 · DowntimeReport.GetAsync"
    goal = "Traced with the shift 06:00 to 08:00, and the capper that stopped at 05:50"
    module, anchor = "36", "public static async Task<List<Downtime>> GetAsync"
    steps = [
        ("WITH periods AS", "Step one: turn state-change events into periods.", ""),
        ("LEAD(ChangedAt, 1, @to)", "Each change lasts until the next change of the same machine. No next change: until @to.", "Capper  Stopped 05:50 -> 06:10\nFiller  Fault   07:40 -> 08:00 (default)"),
        ("WHERE ChangedAt < @to", "Everything before the end of the window, including changes from before its start.", "includes the capper's 05:50 row"),
        ("clipped AS", "Step two: keep the downtime that touches the window, and cut it to fit.", ""),
        ("CASE WHEN StartedAt < @from", "A stop that began before 06:00 counts from 06:00.", "05:50 -> 06:00"),
        ("CASE WHEN EndedAt   > @to", "A stop that ends after the window counts until the window ends.", ""),
        ("WHERE State <> N'Running'", "Stopped and Fault are both downtime. The period must end after the window starts.", "capper: 06:00-06:10, 07:00-07:05,\n07:30-07:31"),
        ("SUM(DATEDIFF(SECOND", "Measure each clipped period in seconds and add them up per machine.", "capper: 600 + 300 + 60 = 960\nfiller: 900 + 1200 = 2100"),
        ("COUNT(*) AS Stops", "", "capper 3, filler 2"),
        ("ORDER BY DownSeconds DESC", "The worst machine first, as a shift report wants it.", "6: 2100 s, 7: 960 s"),
    ]
    why = [
        "State logs store events, and most questions are about periods. `LEAD` turns the one into the other without a self-join: each row borrows the time of the next row of the same machine.",
        "The default `@to` handles the state that is still going on. Without it the last period of every machine ends in `NULL`, `DATEDIFF` returns `NULL`, and `SUM` skips it without a word.",
        "There is no lower bound on `ChangedAt` in `periods`, on purpose. The state at 06:00 was set by a row from before 06:00, and only that row knows it.",
        "Clipping before measuring makes each period count only its part inside the window, which is also what makes shift reports add up to the day report.",
        "`State <> N'Running'` instead of listing the stop states: a new state such as 'Setup' is counted as downtime until someone decides otherwise, which is the safer mistake for an availability figure.",
        "Machines with no downtime do not appear. A report that must list every machine starts from `dbo.Equipment` with a `LEFT JOIN`, as in exercise 1.",
    ]


class S36E4(Sol):
    title = "36 · Solution 4 · EquipmentTree.GetSubtreeAsync"
    goal = "Traced with rootId 2, Packaging"
    module, anchor = "36", "public static async Task<List<EquipmentNode>> GetSubtreeAsync"
    steps = [
        ("WITH tree AS", "A recursive CTE: it will refer to itself further down.", ""),
        (("SELECT Id, Name, Level, 0 AS Depth", "WHERE Id = @rootId"), "The anchor: the starting node, at depth 0, its own name as the path.", "Packaging  depth 0"),
        ("UNION ALL", "Everything below is added to what the anchor found, round after round.", ""),
        (("SELECT child.Id", "CAST(parent.Path"), "The recursive part: children of the rows found so far, one level deeper, the path extended.", "round 1: Line 1, Line 2\nround 2: Filler 1, Capper 1, Filler 2\nround 3: nothing -> stop"),
        ("JOIN tree AS parent", "Here the CTE reads itself: 'tree' means the rows of the previous round.", ""),
        ("ORDER BY Path", "Sorting by the path puts every node right under its parent.", "Packaging\nPackaging / Line 1\nPackaging / Line 1 / Capper 1 ..."),
        ("OPTION (MAXRECURSION 32)", "A loop in the data would never stop finding rows. After 32 rounds: error 530.", ""),
        ("QueryAsync<EquipmentNode>", "", "6 nodes"),
    ]
    why = [
        "A recursive CTE walks a tree of any depth in one statement. The alternatives are a round trip per level, or a fixed number of self-joins that silently stops at the depth it was written for.",
        "Both halves `CAST` the path to `nvarchar(400)`. A recursive CTE requires identical column types in the anchor and the recursive part, and a concatenation would otherwise have a different length each round.",
        "`UNION ALL` is required. Duplicates cannot happen in a real tree, and if they do it is a loop, which `MAXRECURSION` catches.",
        "32 levels is far deeper than any plant model. The default limit is 100; a lower explicit one documents the expectation and fails a loop sooner.",
        "The path doubles as a sort key that keeps children under their parent. For very large trees, SQL Server's `hierarchyid` type is the indexed version of the same idea.",
    ]


class S36E5(Sol):
    title = "36 · Solution 5 · SettingsWriter.SaveAsync"
    goal = "Traced with Speed 130 (changed), Temperature 72 (same), Pressure 2.5 (new) for machine 6"
    module, anchor = "36", "public static async Task<SaveResult> SaveAsync"
    steps = [
        (("var rows = new DataTable()", "rows.Columns.Add(\"Value\""), "A DataTable with the same columns as the table type dbo.SettingList.", ""),
        ("rows.Rows.Add(pair.Key, pair.Value)", "One row per setting. 3 here, 3,000 for a recipe import.", "Speed 130\nTemperature 72\nPressure 2.5"),
        (("SET NOCOUNT ON", "BEGIN TRANSACTION"), "No 'rows affected' chatter, any error rolls everything back, one transaction.", ""),
        (("UPDATE s", "COLLATE Latin1_General_BIN2"), "Update only the rows that exist AND whose value differs, compared character by character.", "Speed: 120 -> 130\nTemperature: 72 = 72, skipped"),
        ("DECLARE @updated", "Read @@ROWCOUNT at once, before another statement overwrites it.", "@updated = 1"),
        (("INSERT INTO dbo.MachineSettings", "WHERE s.MachineId = @machineId AND s.Name = r.Name"), "Insert the names that do not exist yet. UPDLOCK, HOLDLOCK: a second caller waits.", "Pressure 2.5"),
        ("DECLARE @inserted", "", "@inserted = 1"),
        ("COMMIT TRANSACTION", "", ""),
        (("SELECT @inserted AS Inserted", "AS Unchanged"), "One row that reports what happened. Unchanged is what is left.", "1 inserted, 1 updated,\n3 - 1 - 1 = 1 unchanged"),
        ("AsTableValuedParameter", "The whole DataTable is ONE parameter, @rows. One round trip.", ""),
    ]
    why = [
        "A table-valued parameter sends any number of rows as one parameter. That avoids a round trip per row and the 2,100-parameter limit, and the server reuses one plan however long the list is.",
        "`UPDATE` then `INSERT ... WHERE NOT EXISTS` in one transaction is the plain-SQL upsert. `MERGE` does the same in one statement and needs the same lock hint; the tour shows it.",
        "`UPDLOCK, HOLDLOCK` makes the 'is it there?' check and the write one unit. Without it, two callers can both see 'missing' and both insert, and one gets a duplicate-key error.",
        "Only rows whose value really differs are updated. 'Updated' then means something, and change tracking, temporal tables and triggers do not record changes that are not changes.",
        "`COLLATE Latin1_General_BIN2` compares exact characters. The default collation is case-insensitive, so 'auto' to 'AUTO' would otherwise be treated as no change.",
        "`SET XACT_ABORT ON` turns any error into a full rollback. Without it some errors leave the transaction open and half done.",
    ]


class S36E6a(Sol):
    title = "36 · Solution 6a · RecipeHistory.GetAsOfAsync"
    goal = "Traced with recipe 1 at a moment between ana's and ben's edits"
    module, anchor = "36", "public static async Task<RecipeVersion> GetAsOfAsync"
    steps = [
        ("FROM   dbo.Recipes FOR SYSTEM_TIME AS OF @at", "Read the table as it was at @at. SQL Server looks in the current rows and the history.", "versions: 85.0 seed, 90.0 ana, 88.0 ben"),
        ("WHERE  Id = @id", "The rest is ordinary SQL.", "@id = 1"),
        ("parameters.Add(\"id\", id)", "", ""),
        ("parameters.Add(\"at\", atUtc, DbType.DateTime2)", "Send the time as datetime2. A plain DateTime would go as datetime, rounded to 1/300 s.", "@at = 2026-...T..:..:..123 (UTC)"),
        ("QuerySingleOrDefaultAsync<RecipeVersion>", "One version, or null if the recipe did not exist at that moment.", "90.0 °C, by ana"),
    ]
    why = [
        "With a temporal table the history is kept by the server for every write, from every program. No application code can forget to record a change.",
        "`FOR SYSTEM_TIME AS OF` returns the row whose `ValidFrom <= @at < ValidTo`, from the current table or the history table, without you naming the history table.",
        "`DbType.DateTime2` matters because the period columns are `datetime2(3)`. `datetime` is rounded to 0, 3 or 7 milliseconds, which can pick the neighbouring version for edits close together.",
        "The parameter is UTC, like the period columns. Conversion from the plant's local time belongs at the edge of the program, once.",
    ]


class S36E6b(Sol):
    title = "36 · Solution 6b · RecipeHistory.GetHistoryAsync"
    goal = "Traced with recipe 1 after two edits"
    module, anchor = "36", "public static async Task<List<RecipeVersion>> GetHistoryAsync"
    steps = [
        ("FOR SYSTEM_TIME ALL", "Every version: the current row and all rows in the history table.", ""),
        ("ORDER BY ValidFrom", "Oldest first. Each version ends exactly where the next begins.", "85.0 seed  -> 90.0 ana\n90.0 ana   -> 88.0 ben\n88.0 ben   -> 9999-12-31"),
        ("QueryAsync<RecipeVersion>", "", "3 versions"),
    ]
    why = [
        "`ALL` is what an investigation screen shows: every version with its time range and the `ChangedBy` value that the application wrote.",
        "The current version's `ValidTo` is the maximum `datetime2` value. Screens usually show it as 'current'.",
    ]


class S36E7(Sol):
    title = "36 · Solution 7 · ReportJoiner.Combine"
    goal = "Traced with PO-1001 (2 passed), PO-1002 (lab wrote 'po-1002 '), PO-1003 (no results)"
    module, anchor = "36", "public static List<OrderQuality> Combine"
    steps = [
        ("var resultsByOrder = results.ToLookup", "Read the lab results ONCE, grouped by normalised order number.", "PO-1001 -> salt ✓, visc ✓\nPO-1002 -> salt ✗"),
        ("foreach (var order in orders)", "Walk the work orders in their own order.", "order = PO-1001"),
        ("foreach (var result in resultsByOrder[Key(order.OrderNo)])", "One lookup, not a search. A missing key gives an empty list.", "2 results"),
        (("if (result.Passed) passed++", "else failed++"), "Count both in the same pass.", "passed 2, failed 0"),
        (("var status = passed + failed == 0", ": \"released\";"), "No results, any failure, or all passed.", "PO-1001 released\nPO-1002 blocked\nPO-1003 not tested"),
        ("report.Add(new OrderQuality", "Keep the ERP's spelling of the order number in the report.", ""),
    ]
    why = [
        "`ToLookup` is a hash table from a key to all its items. Building it reads `results` once; each lookup afterwards takes the same short time however many results there are. This is the hash join that a database uses inside.",
        "`ToLookup`, not `ToDictionary`: an order has many results, and a dictionary throws on the second one.",
        "The normalising function is used on both sides. Normalising only one side is the classic version of this bug.",
        "Counting passed and failed in one loop reads each order's results once. Two `Count(...)` calls would read them twice, which is fine here but is the habit that makes the slow version.",
        "Results for unknown orders are simply never asked for. Logging them (`resultsByOrder` keys that no order used) is a useful extra in real reports.",
    ]


class S36E8a(Sol):
    title = "36 · Solution 8a · LinqReports.AverageTemperatures"
    goal = "Traced with 2026-03-02, the four machines that sent readings that day"
    module, anchor = "36", "public static IQueryable<MachineAverage> AverageTemperatures"
    steps = [
        ("from r in db.Readings", "Nothing runs here. This builds a description of a query.", ""),
        ("where r.ReadAt >= start", "Becomes WHERE in SQL.", "start 2026-03-02, end 2026-03-03"),
        ("join e in db.Equipment", "Becomes an INNER JOIN on the machine Id.", ""),
        ("group r by new { e.Id, e.Name } into g", "GROUP BY two columns, with an anonymous type as the key.", "g.Key = { Id = 6, Name = Filler 1 }"),
        ("orderby g.Key.Id", "", ""),
        (("select new MachineAverage", "Average = g.Average(x => x.Temperature)"), "An object initialiser EF6 can translate: COUNT(*) and AVG(Temperature).", "6 Filler 1  4  72.475\n7 Capper 1  2  40.6"),
    ]
    why = [
        "The method returns `IQueryable`. The caller decides when it runs (`ToList()`), and the whole question, filter, join, group and averages, becomes one SQL statement.",
        "EF6 can project into your own class only with an object initialiser and a parameterless constructor. A constructor with arguments is refused.",
        "`group ... by new { e.Id, e.Name }` gives both columns to the result without a second query for the name.",
        "`query.ToString()` shows the SQL. The test checks it for `GROUP BY` and `AVG(`, proving the work is done by the database.",
    ]


class S36E8b(Sol):
    title = "36 · Solution 8b · LinqReports.LatestReadings"
    goal = "Traced with the seeded readings"
    module, anchor = "36", "public static IQueryable<Reading> LatestReadings"
    steps = [
        ("GroupBy(r => r.MachineId)", "One group per machine.", ""),
        ("FirstOrDefault()", "In each group: newest first, the tie-breaker, take the first.", "Filler 1 -> Id 6, 73.4"),
        ("OrderBy(r => r.MachineId)", "EF6 writes this as OUTER APPLY ... TOP (1): one statement for all machines.", "6, 7, 8, 9"),
    ]
    why = [
        "This is the LINQ form of 'newest per group'. EF6 translates it into `OUTER APPLY (SELECT TOP (1) ... ORDER BY ...)` per machine, the same shape as `CROSS APPLY` in the tour.",
        "On large tables with an index on `(MachineId, ReadAt)` that plan is fast. Without one, the `ROW_NUMBER` query of exercise 1 is often faster: module 37 shows how to compare.",
        "The same tie-breaker as exercise 1, so both methods agree on which reading is the newest.",
    ]


class S36E8c(Sol):
    title = "36 · Solution 8c · LinqReports.ReadingsPerDay"
    goal = "Traced with Filler 1: two readings on 1 March, four on 2 March"
    module, anchor = "36", "public static IQueryable<DailyReadings> ReadingsPerDay"
    steps = [
        ("Where(r => r.MachineId == machineId)", "", "machineId = 6"),
        ("GroupBy(r => DbFunctions.TruncateTime(r.ReadAt))", "The date part, computed by SQL Server. r.ReadAt.Date would fail at run time in EF6.", "2026-03-01, 2026-03-02"),
        ("OrderBy(g => g.Key)", "", ""),
        (("Day = g.Key.Value", "Highest = g.Max(r => r.Temperature)"), "TruncateTime returns DateTime?, hence .Value. Count and Max become COUNT and MAX.", "03-01  2  70.5\n03-02  4  73.4"),
    ]
    why = [
        "EF6 translates only what it knows. `DateTime.Date` is not on its list; `DbFunctions.TruncateTime` is. EF Core translates `.Date` directly.",
        "Unit tests over in-memory lists do not catch this, because LINQ to Objects runs `.Date` happily. The test here asks EF6 for the SQL, which fails the same way the real database call would.",
        "Grouping by a computed expression cannot use an index on `ReadAt` for the grouping. For big tables, a computed, indexed date column or a range per day is the faster design.",
    ]
