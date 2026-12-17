from lib import *


class S38E1a(Sol):
    title = "38 · Solution 1a · Synonyms.PointAtAsync"
    goal = "Traced with erpDatabase = \"CSharpCourse_M38_Erp\", then with \"Erp]; DROP TABLE dbo.Orders; --\""
    module, anchor = "38", "public static async Task PointAtAsync"
    steps = [
        ("if (erpDatabase == null", "First the name, before any connection. Only letters, digits and underscores.", "\"CSharpCourse_M38_Erp\": ok\n\"Erp]; DROP ...\": ArgumentException"),
        ("throw new ArgumentException", "A name that could close the bracket and add SQL never reaches the server.", ""),
        ("foreach (var table in Tables)", "One pair of statements per ERP table the MES uses.", "Stock, Postings"),
        ("DROP SYNONYM IF EXISTS", "Remove the old pointer, if there is one: running it twice is fine.", ""),
        ("CREATE SYNONYM dbo.Erp", "dbo.ErpStock now means [CSharpCourse_M38_Erp].dbo.Stock.", "CREATE SYNONYM dbo.ErpStock\n  FOR [CSharpCourse_M38_Erp].dbo.Stock;"),
        ("connection.BeginTransaction()", "Both synonyms move in one transaction: never one old and one new.", ""),
        ("ExecuteAsync(sql.ToString()", "The whole batch, inside the transaction.", ""),
        ("transaction.Commit()", "", ""),
    ]
    why = [
        "Synonyms move the database name out of the queries and into one deployment step. The forty queries say `dbo.ErpStock` on every server; only this script knows which ERP that is.",
        "Names of databases and objects cannot be SQL parameters, so they are pasted into the text. A whitelist (`^[A-Za-z_][A-Za-z0-9_]{0,127}$`) is the safe check: it says what a name may look like, instead of guessing every trick an attacker could use.",
        "Validation happens before the connection is opened, so a bad name costs nothing and touches nothing. The test proves it with a connection string that leads nowhere.",
        "`DROP SYNONYM IF EXISTS` followed by `CREATE` makes the method idempotent: run it on every deployment, whatever state the database is in.",
        "SQL Server checks a synonym's target only when a query uses it. That allows creating synonyms before the target database exists, and means a typo shows up at the first query, so a smoke test after deployment is worth having.",
    ]


class S38E1b(Sol):
    title = "38 · Solution 1b · Synonyms.TargetOfAsync"
    goal = "Traced with synonym = \"ErpStock\", then \"NoSuchSynonym\""
    module, anchor = "38", "public static async Task<string> TargetOfAsync"
    steps = [
        ("FROM sys.synonyms", "One row per synonym in this database.", ""),
        ("WHERE name = @synonym", "The synonym's name is a VALUE here: a parameter, never pasted.", "@synonym = 'ErpStock'"),
        ("SCHEMA_ID(N'dbo')", "Only the dbo schema: another schema may have a synonym of the same name.", ""),
        ("QuerySingleOrDefaultAsync<string>", "One row: its target. No row: null.", "[CSharpCourse_M38_Erp].[dbo].[Stock]"),
    ]
    why = [
        "This answers the question every test environment eventually needs: \"which ERP is this server actually reading?\". A health check (module 29) can compare it with the expected name.",
        "`base_object_name` is stored with square brackets around each part, so the comparison in a health check should use the same form.",
        "The same name is pasted in `PointAtAsync` and passed as a parameter here. The difference: in a `WHERE` it is data, and data is always a parameter.",
    ]


class S38E2(Sol):
    title = "38 · Solution 2 · ShipmentPoster.PostAsync"
    goal = "Traced with order 2, Nut M8, 41 parts, when the ERP has 40"
    module, anchor = "38", "public static async Task<bool> PostAsync"
    steps = [
        ("await connection.OpenAsync()", "One connection to the MES database.", ""),
        ("connection.BeginTransaction()", "An ordinary local transaction. It covers every database of this server.", ""),
        ("INSERT dbo.Shipments", "The shipment row, in the MES.", "Shipments: 1 row (not committed)"),
        ("new { orderId, product, qty }, transaction", "Every Dapper call gets the transaction.", ""),
        ("UPDATE dbo.ErpStock", "Through the synonym, in the ERP database. 40 - 41 = -1: CHECK fails.", "SqlException 547"),
        ("if (updated != 1)", "No stock row for the product: undo the INSERT too.", ""),
        ("transaction.Commit()", "Both, at once.", ""),
        ("ex.Number == 547", "Not enough stock. Roll back: the shipment row disappears as well.", "Shipments: 0 rows\nNut M8: 40\nreturns false"),
    ]
    why = [
        "Both databases are on one instance, so one connection reaches both and one `SqlTransaction` covers both. No `TransactionScope`, no MSDTC, nothing to configure: the transaction is exactly as cheap as one inside a single database.",
        "The stock check is the `UPDATE` itself plus the `CHECK (Qty >= 0)` constraint. A `SELECT` first and an `UPDATE` after would leave a gap in which another shipment takes the parts.",
        "Without `SET XACT_ABORT ON`, a failed statement does not roll back the transaction by itself. The explicit `Rollback()` in both failure paths makes the outcome clear: nothing happened.",
        "Only error 547 becomes `false`. A timeout, a lost connection or a bug is not \"not enough stock\" and is thrown to the caller; the `using` blocks still roll back the uncommitted transaction.",
    ]


class S38E3(Sol):
    title = "38 · Solution 3 · ChangeSync.SyncAsync"
    goal = "Traced after the first sync (version 41): order 1 updated, 5 inserted, 4 deleted"
    module, anchor = "38", "public static async Task<int> SyncAsync"
    steps = [
        ("SELECT LastVersion FROM dbo.SyncState", "How far the copy got, read from the TARGET.", "last = 41"),
        ("BeginTransaction(IsolationLevel.Snapshot)", "One snapshot of the MES: the version and the changes belong to the same moment.", ""),
        ("CHANGE_TRACKING_CURRENT_VERSION()", "Read first. Everything up to it is in this snapshot.", "current = 44"),
        ("CHANGE_TRACKING_MIN_VALID_VERSION", "The oldest version whose history is still kept.", "min = 12"),
        ("full = last == null", "Never synced, or history gone: copy everything.", "full = false"),
        ("SELECT 'I' AS Operation", "Only on a full copy: every order, treated as an insert.", "(not this time)"),
        ("FROM CHANGETABLE(CHANGES dbo.Orders, @last)", "Only the keys changed since 41, each once, with I, U or D.", "1 U\n5 I\n4 D"),
        ("LEFT JOIN dbo.Orders AS o", "Current values. A deleted order has none: LEFT keeps it.", "4 D  Product NULL"),
        ("erp.BeginTransaction()", "Now the ERP, in one transaction.", ""),
        ("DELETE dbo.OrderCopy;", "Full copy only: start from empty.", ""),
        ("DELETE dbo.OrderCopy WHERE Id = @Id", "Dapper runs it once per 'D' change.", "delete 4"),
        ("UPDATE dbo.OrderCopy SET", "Upsert: update, and insert when there was nothing to update.", "update 1, insert 5"),
        ("UPDATE dbo.SyncState SET LastVersion", "The version, in the same transaction as the data.", "SyncState = 44"),
        ("transaction.Commit()@2", "Data and version, committed together.", ""),
        ("return changes.Count", "", "3"),
    ]
    why = [
        "The version is stored in the target, inside the transaction that applies the changes. Either both commit or neither does, so a crash at any point leaves the target consistent with the version it records, and the next run continues from there.",
        "Applying is idempotent: deletes of rows that are not there do nothing, and upserts work whether the row exists or not. Running a sync twice, or after a crash, gives the same copy.",
        "The source is read in a snapshot transaction, as Microsoft recommends for change tracking. Without it, a change committed between reading the current version and reading the changes could be counted as done without ever being read.",
        "`CHANGE_TRACKING_MIN_VALID_VERSION` protects against a silent gap: after a long outage the history may have been cleaned up, and `CHANGETABLE` would return only part of what changed. Below the minimum, only a full copy is correct.",
        "Change tracking reports keys and operations, not old values. The current values come from the table itself, which is why the `LEFT JOIN` is there, and why several updates to one row arrive as one change.",
    ]


class S38E4a(Sol):
    title = "38 · Solution 4a · Reconciler.CompareDaysAsync"
    goal = "Traced with 1 to 5 March 2026: production 15 missing in the ERP, 27 different, 31 only in the ERP"
    module, anchor = "38", "public static async Task<List<DayDifference>> CompareDaysAsync"
    steps = [
        ("const string perDay", "One query for both sides; only the table name differs.", ""),
        ("GROUP BY CAST(ProducedAt AS date)", "Each database adds up its own days. A few rows travel, not thousands.", ""),
        ("\"dbo.Production\"", "The MES side, into a dictionary by day.", "03-01 10/100\n03-02 10/100\n03-03 10/100"),
        ("\"dbo.Postings\"", "The ERP side, on its own connection (another server, in real life).", "03-01 10/100  03-02 9/90\n03-03 10/102  03-04 1/10"),
        ("mes.Keys.Union(erp.Keys)", "Days from EITHER side, sorted.", "03-01 .. 03-04"),
        ("if (!mes.TryGetValue(day, out m)) m = none", "A day missing on one side counts as zero there.", "03-04: MES 0/0"),
        ("if (m.Rows != e.Rows || m.Qty != e.Qty)", "Count AND sum: day 3 has the same count and a different sum.", ""),
        ("return differences", "", "03-02, 03-03, 03-04"),
    ]
    why = [
        "Aggregates are computed where the data is. Each server returns one row per day, so comparing a year costs 365 rows per side instead of millions.",
        "Count and sum catch different mistakes: a missing record changes both, a wrong quantity changes only the sum, and a missing record plus a duplicated one cancel in the sum but not in the count. Many shops add a third number, such as a checksum of the ids.",
        "The table name is the only part pasted into the SQL, and it is a constant in the code, never user input. The dates are parameters.",
        "Days are taken from both dictionaries. A day that exists only in the ERP (postings with no production behind them) is often the most important finding.",
    ]


class S38E4b(Sol):
    title = "38 · Solution 4b · Reconciler.FindDifferencesAsync"
    goal = "Traced with day = 2 March 2026"
    module, anchor = "38", "public static async Task<List<RowDifference>> FindDifferencesAsync"
    steps = [
        ("var from = day.Date", "Whatever time was passed, the whole calendar day.", "[03-02 00:00, 03-03 00:00)"),
        ("SELECT Id, Qty FROM dbo.Production", "Only that day's rows, only two columns.", "11..20 -> 10"),
        ("SELECT ProductionId AS Id", "The ERP names the column differently; AS makes both sides alike.", "11..14, 16..20 -> 10"),
        ("mes.Keys.Union(erp.Keys)", "A full outer join, in C#: every id from either side.", ""),
        ("if (inMes && inErp && m == e) continue", "Records that agree are not listed.", ""),
        ("MesQty = inMes ? m : (int?)null", "null marks the side where it is missing.", "15: MES 10, ERP missing"),
    ]
    why = [
        "Rows are fetched only for a day that already differs, so the expensive step runs where it is needed. That is the whole idea of drilling down.",
        "Dictionaries make the join one pass: each lookup is constant time, whatever the number of rows.",
        "`int?` carries three states, there with a quantity, or missing, which a plain `int` with 0 cannot: a posting of 0 parts is not the same as no posting.",
    ]


class S38E5(Sol):
    title = "38 · Solution 5 · ConsistencyRouter"
    goal = "Traced with a 30 s maximum lag: station-3 wrote at 06:00:00, reads at 06:00:02 with a 5 s lag"
    module, anchor = "38", "public sealed class ConsistencyRouter"
    rows = (17, 46)
    steps = [
        ("new SqlConnectionStringBuilder(primaryConnectionString)", "Parse the primary's connection string, keep every setting.", ""),
        ("ApplicationIntent = ApplicationIntent.ReadOnly", "Ask the availability group listener for a readable secondary.", "...;Application Intent=ReadOnly"),
        ("if (string.IsNullOrEmpty(session)) return", "No session, nothing to remember.", ""),
        ("_lastWrite[session] = _clock()", "The time of this session's latest write. Safe from many threads.", "station-3 -> 06:00:00"),
        ("if (freshness == Freshness.MustBeCurrent)", "Decisions read the source of truth.", ""),
        ("if (replicaLag == null", "Unknown lag, or too much: the replica is not trusted.", "lag 5 s <= 30 s: go on"),
        ("_lastWrite.TryGetValue(session, out wroteAt)", "Did this session write?", "wroteAt 06:00:00"),
        ("_clock() - wroteAt <= replicaLag.Value", "Wrote 2 s ago, the replica is 5 s behind: it does not have the write yet.", "2 s <= 5 s: primary"),
        ("return _replica", "Everything else reads the replica.", ""),
    ]
    why = [
        "The rule compares two durations: how long ago the session wrote, and how far behind the replica is. A fixed \"primary for five seconds after a write\" is right only while the lag stays under five seconds; this rule follows the actual lag.",
        "An unknown lag (the monitoring query failed, the replica is restarting) is treated as \"too far behind\". When in doubt, the read goes where the data is certainly correct.",
        "`MustBeCurrent` is the caller's statement of what the read is for. A stock check before shipping, a balance before booking: anything that decides something irreversible reads the primary, whatever the lag.",
        "`ConcurrentDictionary` because many requests record writes at once; a plain `Dictionary` can be corrupted by concurrent writes. The clock is injected (`Func<DateTime>`) so the tests can move time without waiting.",
        "`SqlConnectionStringBuilder` parses and rebuilds the string, so existing settings such as `MultiSubnetFailover` (needed for availability group listeners) are kept, and no `;` or quoting mistakes are possible.",
    ]


class S38E6a(Sol):
    title = "38 · Solution 6a · RemoteLookup.GetOrdersAsync"
    goal = "Traced with 5,000 ids from the MES, some repeated"
    module, anchor = "38", "public static async Task<Dictionary<int, ErpOrder>> GetOrdersAsync"
    steps = [
        ("var unique = ids.Distinct().ToList()", "Each id once: the MES list has repeats.", "5,000 distinct ids"),
        ("if (unique.Count == 0) return orders", "Nothing to fetch: no connection at all.", ""),
        ("await connection.OpenAsync()", "One connection for every chunk.", ""),
        ("for (var start = 0", "Steps of ChunkSize: 0, 1000, 2000, ...", "start = 0"),
        ("unique.Skip(start).Take(ChunkSize)", "At most 1,000 ids: 1,000 parameters, under the 2,100 limit.", "ids 1..1000"),
        ("WHERE Id IN @chunk", "Dapper expands @chunk into @chunk1, @chunk2, ...", ""),
        ("orders[order.Id] = order", "Into the dictionary by id.", "5 queries, 5,000 orders"),
        ("return orders", "", ""),
    ]
    why = [
        "Dapper's list expansion creates one SQL parameter per item. SQL Server accepts at most 2,100 parameters in one request (error 8003), so long lists must be split. 1,000 leaves room for other parameters in the same query.",
        "A table-valued parameter (module 36) sends any number of ids as one parameter, and is the better tool when the lists are always long or the query is complex. Chunking needs nothing created on the server, which matters when the other server belongs to another team.",
        "One connection for all chunks: opening is cheap with pooling, but not free, and on another server every open is a network round trip.",
        "Ids that do not exist simply do not appear. The caller decides what a missing order means (exercise 6b shows it).",
    ]


class S38E6b(Sol):
    title = "38 · Solution 6b · ProgressReport.Build"
    goal = "Traced with orders 10, 11, 12 in the ERP, and production for 10, 11, 12 (twice) and 77"
    module, anchor = "38", "public static List<OrderProgress> Build"
    steps = [
        ("produced.GroupBy(p => p.OrderId).OrderBy(g => g.Key)", "One group per order, sorted. Order 12 has two totals.", "10, 11, 12, 77"),
        ("orders.TryGetValue(group.Key, out order)", "The join: a dictionary lookup, one per order.", "77: not found"),
        ("var done = group.Sum(p => p.Produced)", "", "12: 40 + 30 = 70"),
        ("Customer = known ? order.Customer : NotInErp", "Missing in the ERP: still listed, clearly marked.", "77 (not in ERP)"),
        ("Remaining = Math.Max(0, ordered - done)", "Over-production is not 'minus 20 remaining'.", "11: 100 - 120 -> 0"),
    ]
    why = [
        "This is a left join written by hand: every produced order appears, with ERP data where it exists. LINQ's `Join` is an inner join and would silently drop order 77, which is exactly the line someone needs to investigate.",
        "Grouping first makes the report correct even when the MES sends several totals per order (per shift, per line).",
        "The ERP data is looked up, not searched: `TryGetValue` on a dictionary is constant time, so the report is one pass over the MES data however many orders the ERP returned.",
        "The join is pure C# with no database, so it is tested without a server, with exactly the awkward cases (repeats, missing partners, over-production) written out.",
    ]
