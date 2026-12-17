# Solutions explained · 38 · Across databases and servers

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### Synonyms.PointAtAsync

*Traced with erpDatabase = "CSharpCourse_M38_Erp", then with "Erp]; DROP TABLE dbo.Orders; --"*

![Line-by-line walkthrough of Synonyms.PointAtAsync](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
public static async Task PointAtAsync(string mesConnectionString, string erpDatabase)
{
    if (erpDatabase == null || !PlainName.IsMatch(erpDatabase))
    {
        throw new ArgumentException("Not a plain database name: " + erpDatabase,
            nameof(erpDatabase));
    }

    var sql = new StringBuilder();
    foreach (var table in Tables)
    {
        sql.Append("DROP SYNONYM IF EXISTS dbo.Erp").Append(table).Append(";\n");
        sql.Append("CREATE SYNONYM dbo.Erp").Append(table)
           .Append(" FOR [").Append(erpDatabase).Append("].dbo.").Append(table).Append(";\n");
    }

    using (var connection = new SqlConnection(mesConnectionString))
    {
        await connection.OpenAsync().ConfigureAwait(false);
        using (var transaction = connection.BeginTransaction())
        {
            await connection.ExecuteAsync(sql.ToString(),
                transaction: transaction).ConfigureAwait(false);
            transaction.Commit();
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | First the name, before any connection. Only letters, digits and underscores. | `"CSharpCourse_M38_Erp": ok`<br>`"Erp]; DROP ...": ArgumentException` |
| 5 | A name that could close the bracket and add SQL never reaches the server. |  |
| 10 | One pair of statements per ERP table the MES uses. | `Stock, Postings` |
| 12 | Remove the old pointer, if there is one: running it twice is fine. |  |
| 13 | dbo.ErpStock now means [CSharpCourse_M38_Erp].dbo.Stock. | `CREATE SYNONYM dbo.ErpStock`<br>`  FOR [CSharpCourse_M38_Erp].dbo.Stock;` |
| 20 | Both synonyms move in one transaction: never one old and one new. |  |
| 22 | The whole batch, inside the transaction. |  |
| 24 |  |  |

**Why it is written this way**

- Synonyms move the database name out of the queries and into one deployment step. The forty queries say `dbo.ErpStock` on every server; only this script knows which ERP that is.
- Names of databases and objects cannot be SQL parameters, so they are pasted into the text. A whitelist (`^[A-Za-z_][A-Za-z0-9_]{0,127}$`) is the safe check: it says what a name may look like, instead of guessing every trick an attacker could use.
- Validation happens before the connection is opened, so a bad name costs nothing and touches nothing. The test proves it with a connection string that leads nowhere.
- `DROP SYNONYM IF EXISTS` followed by `CREATE` makes the method idempotent: run it on every deployment, whatever state the database is in.
- SQL Server checks a synonym's target only when a query uses it. That allows creating synonyms before the target database exists, and means a typo shows up at the first query, so a smoke test after deployment is worth having.

### Synonyms.TargetOfAsync

*Traced with synonym = "ErpStock", then "NoSuchSynonym"*

![Line-by-line walkthrough of Synonyms.TargetOfAsync](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
        public static async Task<string> TargetOfAsync(string mesConnectionString, string synonym)
        {
            const string sql = @"
SELECT base_object_name
FROM sys.synonyms
WHERE name = @synonym AND schema_id = SCHEMA_ID(N'dbo');";

            using (var connection = new SqlConnection(mesConnectionString))
            {
                return await connection.QuerySingleOrDefaultAsync<string>(sql,
                    new { synonym }).ConfigureAwait(false);
            }
        }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | One row per synonym in this database. |  |
| 6 | The synonym's name is a VALUE here: a parameter, never pasted. | `@synonym = 'ErpStock'` |
| 6 | Only the dbo schema: another schema may have a synonym of the same name. |  |
| 10 | One row: its target. No row: null. | `[CSharpCourse_M38_Erp].[dbo].[Stock]` |

**Why it is written this way**

- This answers the question every test environment eventually needs: "which ERP is this server actually reading?". A health check (module 29) can compare it with the expected name.
- `base_object_name` is stored with square brackets around each part, so the comparison in a health check should use the same form.
- The same name is pasted in `PointAtAsync` and passed as a parameter here. The difference: in a `WHERE` it is data, and data is always a parameter.

## Exercise 2

### ShipmentPoster.PostAsync

*Traced with order 2, Nut M8, 41 parts, when the ERP has 40*

![Line-by-line walkthrough of ShipmentPoster.PostAsync](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public static async Task<bool> PostAsync(string mesConnectionString, int orderId, string product,
    int qty)
{
    using (var connection = new SqlConnection(mesConnectionString))
    {
        await connection.OpenAsync().ConfigureAwait(false);
        using (var transaction = connection.BeginTransaction())
        {
            try
            {
                await connection.ExecuteAsync(
                    "INSERT dbo.Shipments (OrderId, Product, Qty) VALUES (@orderId, @product,
                        @qty);",
                    new { orderId, product, qty }, transaction).ConfigureAwait(false);

                var updated = await connection.ExecuteAsync(
                    "UPDATE dbo.ErpStock SET Qty = Qty - @qty WHERE Product = @product;",
                    new { product, qty }, transaction).ConfigureAwait(false);

                if (updated != 1)
                {
                    transaction.Rollback();
                    return false;
                }

                transaction.Commit();
                return true;
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                transaction.Rollback();
                return false;
            }
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 6 | One connection to the MES database. |  |
| 7 | An ordinary local transaction. It covers every database of this server. |  |
| 12 | The shipment row, in the MES. | `Shipments: 1 row (not committed)` |
| 14 | Every Dapper call gets the transaction. |  |
| 17 | Through the synonym, in the ERP database. 40 - 41 = -1: CHECK fails. | `SqlException 547` |
| 20 | No stock row for the product: undo the INSERT too. |  |
| 26 | Both, at once. |  |
| 29 | Not enough stock. Roll back: the shipment row disappears as well. | `Shipments: 0 rows`<br>`Nut M8: 40`<br>`returns false` |

**Why it is written this way**

- Both databases are on one instance, so one connection reaches both and one `SqlTransaction` covers both. No `TransactionScope`, no MSDTC, nothing to configure: the transaction is exactly as cheap as one inside a single database.
- The stock check is the `UPDATE` itself plus the `CHECK (Qty >= 0)` constraint. A `SELECT` first and an `UPDATE` after would leave a gap in which another shipment takes the parts.
- Without `SET XACT_ABORT ON`, a failed statement does not roll back the transaction by itself. The explicit `Rollback()` in both failure paths makes the outcome clear: nothing happened.
- Only error 547 becomes `false`. A timeout, a lost connection or a bug is not "not enough stock" and is thrown to the caller; the `using` blocks still roll back the uncommitted transaction.

## Exercise 3

### ChangeSync.SyncAsync

*Traced after the first sync (version 41): order 1 updated, 5 inserted, 4 deleted*

![Line-by-line walkthrough of ChangeSync.SyncAsync](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
        public static async Task<int> SyncAsync(string mesConnectionString,
            string erpConnectionString)
        {
            long? last;
            using (var erp = new SqlConnection(erpConnectionString))
            {
                last = await erp.QuerySingleOrDefaultAsync<long?>(
                    "SELECT LastVersion FROM dbo.SyncState WHERE Name = @SyncName;",
                        new { SyncName }).ConfigureAwait(false);
            }

            long current;
            bool full;
            List<OrderChange> changes;
            using (var mes = new SqlConnection(mesConnectionString))
            {
                await mes.OpenAsync().ConfigureAwait(false);
                using (var transaction = mes.BeginTransaction(IsolationLevel.Snapshot))
                {
                    current = await mes.QuerySingleAsync<long>(
                        "SELECT CHANGE_TRACKING_CURRENT_VERSION();",
                            transaction: transaction).ConfigureAwait(false);
                    var min = await mes.QuerySingleAsync<long>(
                        "SELECT CHANGE_TRACKING_MIN_VALID_VERSION(OBJECT_ID(N'dbo.Orders'));",
                            transaction: transaction).ConfigureAwait(false);

                    full = last == null || last.Value < min;
                    var rows = full
                        ? await mes.QueryAsync<OrderChange>(
                            "SELECT 'I' AS Operation, Id, Product, Qty, Status FROM dbo.Orders;",
                            transaction: transaction).ConfigureAwait(false)
                        : await mes.QueryAsync<OrderChange>(@"
SELECT ct.SYS_CHANGE_OPERATION AS Operation, ct.Id, o.Product, o.Qty, o.Status
FROM CHANGETABLE(CHANGES dbo.Orders, @last) AS ct
LEFT JOIN dbo.Orders AS o ON o.Id = ct.Id;", new { last }, transaction).ConfigureAwait(false);
                    changes = rows.ToList();
                    transaction.Commit();
                }
            }

            using (var erp = new SqlConnection(erpConnectionString))
            {
                await erp.OpenAsync().ConfigureAwait(false);
                using (var transaction = erp.BeginTransaction())
                {
                    if (full)
                    {
                        await erp.ExecuteAsync("DELETE dbo.OrderCopy;",
                            transaction: transaction).ConfigureAwait(false);
                    }

                    await erp.ExecuteAsync("DELETE dbo.OrderCopy WHERE Id = @Id;",
                        changes.Where(c => c.Operation == "D"), transaction).ConfigureAwait(false);

                    await erp.ExecuteAsync(@"
UPDATE dbo.OrderCopy SET Product = @Product, Qty = @Qty, Status = @Status WHERE Id = @Id;
IF @@ROWCOUNT = 0
    INSERT dbo.OrderCopy (Id, Product, Qty, Status) VALUES (@Id, @Product, @Qty, @Status);",
                        changes.Where(c => c.Operation != "D"), transaction).ConfigureAwait(false);

                    await erp.ExecuteAsync(@"
UPDATE dbo.SyncState SET LastVersion = @current WHERE Name = @SyncName;
IF @@ROWCOUNT = 0
    INSERT dbo.SyncState (Name, LastVersion) VALUES (@SyncName, @current);",
                        new { current, SyncName }, transaction).ConfigureAwait(false);

                    transaction.Commit();
                }
            }

            return changes.Count;
        }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 8 | How far the copy got, read from the TARGET. | `last = 41` |
| 18 | One snapshot of the MES: the version and the changes belong to the same moment. |  |
| 21 | Read first. Everything up to it is in this snapshot. | `current = 44` |
| 24 | The oldest version whose history is still kept. | `min = 12` |
| 27 | Never synced, or history gone: copy everything. | `full = false` |
| 30 | Only on a full copy: every order, treated as an insert. | `(not this time)` |
| 34 | Only the keys changed since 41, each once, with I, U or D. | `1 U`<br>`5 I`<br>`4 D` |
| 35 | Current values. A deleted order has none: LEFT keeps it. | `4 D  Product NULL` |
| 44 | Now the ERP, in one transaction. |  |
| 48 | Full copy only: start from empty. |  |
| 52 | Dapper runs it once per 'D' change. | `delete 4` |
| 56 | Upsert: update, and insert when there was nothing to update. | `update 1, insert 5` |
| 62 | The version, in the same transaction as the data. | `SyncState = 44` |
| 67 | Data and version, committed together. |  |
| 71 |  | `3` |

**Why it is written this way**

- The version is stored in the target, inside the transaction that applies the changes. Either both commit or neither does, so a crash at any point leaves the target consistent with the version it records, and the next run continues from there.
- Applying is idempotent: deletes of rows that are not there do nothing, and upserts work whether the row exists or not. Running a sync twice, or after a crash, gives the same copy.
- The source is read in a snapshot transaction, as Microsoft recommends for change tracking. Without it, a change committed between reading the current version and reading the changes could be counted as done without ever being read.
- `CHANGE_TRACKING_MIN_VALID_VERSION` protects against a silent gap: after a long outage the history may have been cleaned up, and `CHANGETABLE` would return only part of what changed. Below the minimum, only a full copy is correct.
- Change tracking reports keys and operations, not old values. The current values come from the table itself, which is why the `LEFT JOIN` is there, and why several updates to one row arrive as one change.

## Exercise 4

### Reconciler.CompareDaysAsync

*Traced with 1 to 5 March 2026: production 15 missing in the ERP, 27 different, 31 only in the ERP*

![Line-by-line walkthrough of Reconciler.CompareDaysAsync](../media/sol4a.gif)

<sub>[Open as a video](../media/sol4a.mp4) to pause on any step.</sub>

```csharp
        public static async Task<List<DayDifference>> CompareDaysAsync(string mesConnectionString,
            string erpConnectionString, DateTime from, DateTime to)
        {
            const string perDay = @"
SELECT CAST(ProducedAt AS date) AS Day, COUNT(*) AS Rows, SUM(Qty) AS Qty
FROM {0}
WHERE ProducedAt >= @from AND ProducedAt < @to
GROUP BY CAST(ProducedAt AS date);";

            Dictionary<DateTime, DayTotal> mes, erp;
            using (var connection = new SqlConnection(mesConnectionString))
            {
                mes = (await connection.QueryAsync<DayTotal>(string.Format(perDay,
                    "dbo.Production"), new { from, to }).ConfigureAwait(false))
                    .ToDictionary(d => d.Day);
            }

            using (var connection = new SqlConnection(erpConnectionString))
            {
                erp = (await connection.QueryAsync<DayTotal>(string.Format(perDay, "dbo.Postings"),
                    new { from, to }).ConfigureAwait(false))
                    .ToDictionary(d => d.Day);
            }

            var none = new DayTotal();
            var differences = new List<DayDifference>();
            foreach (var day in mes.Keys.Union(erp.Keys).OrderBy(d => d))
            {
                DayTotal m, e;
                if (!mes.TryGetValue(day, out m)) m = none;
                if (!erp.TryGetValue(day, out e)) e = none;
                if (m.Rows != e.Rows || m.Qty != e.Qty)
                {
                    differences.Add(new DayDifference { Day = day, MesCount = m.Rows,
                        MesQty = m.Qty, ErpCount = e.Rows, ErpQty = e.Qty });
                }
            }

            return differences;
        }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | One query for both sides; only the table name differs. |  |
| 8 | Each database adds up its own days. A few rows travel, not thousands. |  |
| 14 | The MES side, into a dictionary by day. | `03-01 10/100`<br>`03-02 10/100`<br>`03-03 10/100` |
| 20 | The ERP side, on its own connection (another server, in real life). | `03-01 10/100  03-02 9/90`<br>`03-03 10/102  03-04 1/10` |
| 27 | Days from EITHER side, sorted. | `03-01 .. 03-04` |
| 30 | A day missing on one side counts as zero there. | `03-04: MES 0/0` |
| 32 | Count AND sum: day 3 has the same count and a different sum. |  |
| 39 |  | `03-02, 03-03, 03-04` |

**Why it is written this way**

- Aggregates are computed where the data is. Each server returns one row per day, so comparing a year costs 365 rows per side instead of millions.
- Count and sum catch different mistakes: a missing record changes both, a wrong quantity changes only the sum, and a missing record plus a duplicated one cancel in the sum but not in the count. Many shops add a third number, such as a checksum of the ids.
- The table name is the only part pasted into the SQL, and it is a constant in the code, never user input. The dates are parameters.
- Days are taken from both dictionaries. A day that exists only in the ERP (postings with no production behind them) is often the most important finding.

### Reconciler.FindDifferencesAsync

*Traced with day = 2 March 2026*

![Line-by-line walkthrough of Reconciler.FindDifferencesAsync](../media/sol4b.gif)

<sub>[Open as a video](../media/sol4b.mp4) to pause on any step.</sub>

```csharp
public static async Task<List<RowDifference>> FindDifferencesAsync(string mesConnectionString,
    string erpConnectionString, DateTime day)
{
    var from = day.Date;
    var to = from.AddDays(1);

    Dictionary<int, int> mes, erp;
    using (var connection = new SqlConnection(mesConnectionString))
    {
        mes = (await connection.QueryAsync<Row>(
                "SELECT Id, Qty FROM dbo.Production WHERE ProducedAt >= @from AND ProducedAt < @to;", new { from, to }).ConfigureAwait(false))
            .ToDictionary(r => r.Id, r => r.Qty);
    }

    using (var connection = new SqlConnection(erpConnectionString))
    {
        erp = (await connection.QueryAsync<Row>(
                "SELECT ProductionId AS Id,
                    Qty FROM dbo.Postings WHERE ProducedAt >= @from AND ProducedAt < @to;",
                    new { from, to }).ConfigureAwait(false))
            .ToDictionary(r => r.Id, r => r.Qty);
    }

    var differences = new List<RowDifference>();
    foreach (var id in mes.Keys.Union(erp.Keys).OrderBy(i => i))
    {
        int m, e;
        var inMes = mes.TryGetValue(id, out m);
        var inErp = erp.TryGetValue(id, out e);
        if (inMes && inErp && m == e) continue;

        differences.Add(new RowDifference
        {
            ProductionId = id,
            MesQty = inMes ? m : (int?)null,
            ErpQty = inErp ? e : (int?)null,
        });
    }

    return differences;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Whatever time was passed, the whole calendar day. | `[03-02 00:00, 03-03 00:00)` |
| 11 | Only that day's rows, only two columns. | `11..20 -> 10` |
| 18 | The ERP names the column differently; AS makes both sides alike. | `11..14, 16..20 -> 10` |
| 25 | A full outer join, in C#: every id from either side. |  |
| 30 | Records that agree are not listed. |  |
| 35 | null marks the side where it is missing. | `15: MES 10, ERP missing` |

**Why it is written this way**

- Rows are fetched only for a day that already differs, so the expensive step runs where it is needed. That is the whole idea of drilling down.
- Dictionaries make the join one pass: each lookup is constant time, whatever the number of rows.
- `int?` carries three states, there with a quantity, or missing, which a plain `int` with 0 cannot: a posting of 0 parts is not the same as no posting.

## Exercise 5

### ConsistencyRouter

*Traced with a 30 s maximum lag: station-3 wrote at 06:00:00, reads at 06:00:02 with a 5 s lag*

![Line-by-line walkthrough of ConsistencyRouter](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public static string ReplicaConnectionString(string primaryConnectionString)
{
    var builder = new SqlConnectionStringBuilder(primaryConnectionString)
    {
        ApplicationIntent = ApplicationIntent.ReadOnly,
    };
    return builder.ConnectionString;
}

public void RecordWrite(string session)
{
    if (string.IsNullOrEmpty(session)) return;
    _lastWrite[session] = _clock();
}

public string ChooseFor(string session, Freshness freshness, TimeSpan? replicaLag)
{
    if (freshness == Freshness.MustBeCurrent) return _primary;
    if (replicaLag == null || replicaLag.Value > _maxLag) return _primary;

    DateTime wroteAt;
    if (!string.IsNullOrEmpty(session)
        && _lastWrite.TryGetValue(session, out wroteAt)
        && _clock() - wroteAt <= replicaLag.Value)
    {
        return _primary;
    }

    return _replica;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Parse the primary's connection string, keep every setting. |  |
| 5 | Ask the availability group listener for a readable secondary. | `...;Application Intent=ReadOnly` |
| 12 | No session, nothing to remember. |  |
| 13 | The time of this session's latest write. Safe from many threads. | `station-3 -> 06:00:00` |
| 18 | Decisions read the source of truth. |  |
| 19 | Unknown lag, or too much: the replica is not trusted. | `lag 5 s <= 30 s: go on` |
| 23 | Did this session write? | `wroteAt 06:00:00` |
| 24 | Wrote 2 s ago, the replica is 5 s behind: it does not have the write yet. | `2 s <= 5 s: primary` |
| 29 | Everything else reads the replica. |  |

**Why it is written this way**

- The rule compares two durations: how long ago the session wrote, and how far behind the replica is. A fixed "primary for five seconds after a write" is right only while the lag stays under five seconds; this rule follows the actual lag.
- An unknown lag (the monitoring query failed, the replica is restarting) is treated as "too far behind". When in doubt, the read goes where the data is certainly correct.
- `MustBeCurrent` is the caller's statement of what the read is for. A stock check before shipping, a balance before booking: anything that decides something irreversible reads the primary, whatever the lag.
- `ConcurrentDictionary` because many requests record writes at once; a plain `Dictionary` can be corrupted by concurrent writes. The clock is injected (`Func<DateTime>`) so the tests can move time without waiting.
- `SqlConnectionStringBuilder` parses and rebuilds the string, so existing settings such as `MultiSubnetFailover` (needed for availability group listeners) are kept, and no `;` or quoting mistakes are possible.

## Exercise 6

### RemoteLookup.GetOrdersAsync

*Traced with 5,000 ids from the MES, some repeated*

![Line-by-line walkthrough of RemoteLookup.GetOrdersAsync](../media/sol6a.gif)

<sub>[Open as a video](../media/sol6a.mp4) to pause on any step.</sub>

```csharp
public static async Task<Dictionary<int, ErpOrder>> GetOrdersAsync(string erpConnectionString,
    IEnumerable<int> ids)
{
    var unique = ids.Distinct().ToList();
    var orders = new Dictionary<int, ErpOrder>();
    if (unique.Count == 0) return orders;

    using (var connection = new SqlConnection(erpConnectionString))
    {
        await connection.OpenAsync().ConfigureAwait(false);
        for (var start = 0; start < unique.Count; start += ChunkSize)
        {
            var chunk = unique.Skip(start).Take(ChunkSize).ToList();
            var rows = await connection.QueryAsync<ErpOrder>(
                "SELECT Id, Customer, Qty, DueDate FROM dbo.ErpOrders WHERE Id IN @chunk;",
                    new { chunk }).ConfigureAwait(false);
            foreach (var order in rows)
            {
                orders[order.Id] = order;
            }
        }
    }

    return orders;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Each id once: the MES list has repeats. | `5,000 distinct ids` |
| 6 | Nothing to fetch: no connection at all. |  |
| 10 | One connection for every chunk. |  |
| 11 | Steps of ChunkSize: 0, 1000, 2000, ... | `start = 0` |
| 13 | At most 1,000 ids: 1,000 parameters, under the 2,100 limit. | `ids 1..1000` |
| 15 | Dapper expands @chunk into @chunk1, @chunk2, ... |  |
| 19 | Into the dictionary by id. | `5 queries, 5,000 orders` |
| 6 |  |  |

**Why it is written this way**

- Dapper's list expansion creates one SQL parameter per item. SQL Server accepts at most 2,100 parameters in one request (error 8003), so long lists must be split. 1,000 leaves room for other parameters in the same query.
- A table-valued parameter (module 36) sends any number of ids as one parameter, and is the better tool when the lists are always long or the query is complex. Chunking needs nothing created on the server, which matters when the other server belongs to another team.
- One connection for all chunks: opening is cheap with pooling, but not free, and on another server every open is a network round trip.
- Ids that do not exist simply do not appear. The caller decides what a missing order means (exercise 6b shows it).

### ProgressReport.Build

*Traced with orders 10, 11, 12 in the ERP, and production for 10, 11, 12 (twice) and 77*

![Line-by-line walkthrough of ProgressReport.Build](../media/sol6b.gif)

<sub>[Open as a video](../media/sol6b.mp4) to pause on any step.</sub>

```csharp
public static List<OrderProgress> Build(IEnumerable<ProducedTotal> produced,
    IDictionary<int, ErpOrder> orders)
{
    var lines = new List<OrderProgress>();
    foreach (var group in produced.GroupBy(p => p.OrderId).OrderBy(g => g.Key))
    {
        ErpOrder order;
        var known = orders.TryGetValue(group.Key, out order);
        var done = group.Sum(p => p.Produced);
        var ordered = known ? order.Qty : 0;

        lines.Add(new OrderProgress
        {
            OrderId = group.Key,
            Customer = known ? order.Customer : NotInErp,
            Ordered = ordered,
            Produced = done,
            Remaining = Math.Max(0, ordered - done),
        });
    }

    return lines;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | One group per order, sorted. Order 12 has two totals. | `10, 11, 12, 77` |
| 8 | The join: a dictionary lookup, one per order. | `77: not found` |
| 9 |  | `12: 40 + 30 = 70` |
| 15 | Missing in the ERP: still listed, clearly marked. | `77 (not in ERP)` |
| 18 | Over-production is not 'minus 20 remaining'. | `11: 100 - 120 -> 0` |

**Why it is written this way**

- This is a left join written by hand: every produced order appears, with ERP data where it exists. LINQ's `Join` is an inner join and would silently drop order 77, which is exactly the line someone needs to investigate.
- Grouping first makes the report correct even when the MES sends several totals per order (per shift, per line).
- The ERP data is looked up, not searched: `TryGetValue` on a dictionary is constant time, so the report is one pass over the MES data however many orders the ERP returned.
- The join is pure C# with no database, so it is tested without a server, with exactly the awkward cases (repeats, missing partners, over-production) written out.
