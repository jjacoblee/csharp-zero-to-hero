# 38 · Across databases and servers

**Level:** advanced · **Time:** 5–6 hours · **Prerequisites:** 21, 25, 36 (24 and 37 help)

> **Who this is for:** the plant does not have one database. The MES has one, the ERP has one,
> the historian, the quality system and the label printer software each have their own, often on
> different servers, sometimes from different vendors. Real work crosses them: ship a pallet
> (MES) and take it off stock (ERP); show order progress (ERP orders, MES counts); prove at
> month end that both systems agree. This module is about doing that **safely**: what one
> statement or one transaction can reach, what it cannot, how to keep copies in sync, how to
> find where they disagree, and how to decide, read by read, whether "a few seconds old" is
> acceptable or not.

<!-- real-world:start -->
## Real-world example

**The situation.** Shipping a pallet must record it in the MES and take it off the ERP's stock.
The ERP needs a copy of the MES orders. Finance asks at month end whether production in both systems
agrees. Reports should run on the readable secondary, not on the server the lines use.

**What goes wrong.** Two separate writes: one succeeds, one times out, and the systems disagree for
ever. `TransactionScope` with two connection strings quietly needs MSDTC, which the new server does
not have. A "changed since" sync misses deletes. The operator saves an order, refreshes, and does
not see it, because the screen reads a replica that is three seconds behind.

**The solved pattern.** **Give each fact one owner, and choose consistency per read.** On one
server, one connection and one transaction cover several databases (synonyms keep the names out of
the code). Across servers, each side commits its own work and the other learns of it: an outbox,
or a change-tracking sync that stores its version with the data. Reconcile regularly with totals
per day. Decisions read the primary; displays may read a copy. Exercises 1 and 2 are one server,
3, 4 and 6 two systems that must agree, 5 choosing where to read.

**Interview version:** "Explain the CAP theorem."
**Job version:** the ERP's stock matches what left the dock, and you can prove it at month end.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

One SQL Server (an **instance**) holds many **databases**. Inside one instance, a query can read
any database by its full name, `ErpDb.dbo.Stock`, and one **transaction** can change tables in
several databases: either all the changes happen, or none. This is cheap and safe, and it is the
first thing to use when two systems share a server.

Once the data is on **another server**, it is different. A query can still reach it through a
**linked server**, but it is slow in surprising ways. A transaction that changes both servers needs
a **distributed transaction**: a coordinator (MSDTC on Windows) asks both servers "can you commit?"
and then tells both "commit". It works, it is slow, it needs firewall rules and a Windows service
on both machines, and when the coordinator or the network fails at the wrong moment, rows stay
locked until someone resolves it by hand. Most modern systems avoid it.

What they do instead: each system changes **its own** database in its own transaction, and the
other system is told afterwards (an **outbox** and a message, module 25), or copies the changes
on a schedule (**change tracking**, exercise 3). For a while the two disagree. That is
**eventual consistency**: they will agree, soon, and you design for the gap. The opposite,
**strong consistency**, means every reader sees every committed write at once; you get it inside
one database, and you pay for it everywhere else.

```mermaid
flowchart TB
    Q{"where is the other data?"} -->|"same server,<br/>another database"| A["three-part names or a synonym<br/>one connection, one transaction<br/><b>exercises 1 and 2</b>"]
    Q -->|"another server"| B{"must both change<br/>together, at once?"}
    B -->|"no (almost always)"| C["own transaction on each side<br/>then outbox, sync or reconcile<br/><b>exercises 3, 4, 6, module 25</b>"]
    B -->|"really yes"| D["distributed transaction (MSDTC)<br/>or redesign so one side owns it"]
```

A copy that lags is fine for some reads and wrong for others. A dashboard that is three seconds
behind is fine. A stock check before promising a customer 500 parts is not. The skill is to
decide **per read**, which exercise 5 turns into code.

Finally, even systems that are meant to agree drift: a message was lost, someone corrected a
posting by hand, an interface ran twice. Mature plants **reconcile**: they compare the two sides
regularly, cheaply (a few totals per day), and look closely only where the totals differ
(exercise 4).

### Key terms

| Term | Meaning |
|---|---|
| **instance** | one installed SQL Server; it holds many databases |
| **three-part name** | `database.schema.table`: a table in another database of the same instance |
| **synonym** | a local name (`dbo.ErpStock`) for an object somewhere else; the SQL stays the same in every environment |
| **linked server** | a connection from one SQL Server to another, used with four-part names or `OPENQUERY` |
| **local transaction** | a transaction inside one instance, even across its databases; cheap |
| **distributed transaction** | one transaction over several servers, coordinated by MSDTC with two-phase commit |
| **MSDTC** | Microsoft Distributed Transaction Coordinator, the Windows service that runs distributed transactions |
| **escalation (promotion)** | `TransactionScope` turning a local transaction into a distributed one, for example when a second connection string joins |
| **change tracking** | SQL Server recording *which rows* of a table changed since a version number |
| **change data capture (CDC)** | SQL Server recording the *old and new values* of every change, from the log |
| **eventual consistency** | copies that disagree for a while after a change, and then agree |
| **strong consistency** | every reader sees every committed write immediately |
| **reconciliation** | comparing two systems' data to find and fix the differences |
| **readable secondary** | a copy of the database on another server (availability group) that accepts reads, a little behind |
| **read your own writes** | the guarantee that a user sees their own change right after making it |
<!-- plain-words:end -->

> **On .NET Framework:** this is where Framework and modern .NET differ most. On Framework,
> `TransactionScope` silently **promotes** to a distributed transaction when a second connection
> string joins, and then works if MSDTC is running and reachable on every server, or fails with
> a `TransactionManagerCommunicationException` if not. On .NET 7 and later, promotion is refused
> (`NotSupportedException`) unless the program sets `TransactionManager.ImplicitDistributedTransactions = true`,
> and it is Windows only. Code that "works on the old server" may depend on MSDTC without anyone
> knowing. Also remember from module 37: `TransactionScope` defaults to **Serializable** on both.
> Everything else here (C# 7.3, Dapper, `SqlTransaction`, change tracking) is identical on both,
> and the tests run on .NET Framework 4.8 and .NET 10 on Windows.

## What you need

- Module 21 (connections, Dapper), module 25 (outbox, eventual consistency) and module 36 (CTEs).
- A SQL Server, as in [module 21, "Get a SQL Server"](../21-sql-server/README.md#get-a-sql-server).
  The tests create **two** databases on it, `CSharpCourse_M38_Mes` and `CSharpCourse_M38_Erp`,
  and switch on change tracking in the first.
- No server? Exercise 5, the input checks of exercise 1 and the C# part of exercise 6 run without one.
- Want to look at the data in SSMS first? `.\course db 38` creates the two databases and fills them
  ([`database/setup.sql`](database/setup.sql), then [`database/seed.sql`](database/seed.sql)), on
  LocalDB or the server in `COURSE_SQLSERVER`. `.\course db 38 seed` puts the rows back to the
  start. The tests do the same on their own, so this step is optional. Without PowerShell, open the
  two files in SSMS and run them in that order.

## The short version, for experienced developers

- Same instance: three-part names, behind **synonyms** so that database names are configuration,
  not code. One connection and `BeginTransaction()` cover several databases: no MSDTC.
- `TransactionScope`: one connection string, opened once, stays local. A second connection string
  (or two connections open at once on older servers) promotes to MSDTC. Check
  `Transaction.Current.TransactionInformation.DistributedIdentifier` in a test.
- Across servers: avoid distributed transactions. Each side commits its own transaction; use an
  outbox (module 25), change tracking or CDC to move changes; make the receiver idempotent; and
  reconcile.
- Change tracking: read `CHANGE_TRACKING_CURRENT_VERSION()` and `CHANGETABLE(CHANGES ...)` in one
  snapshot transaction; store the version **in the target, in the same transaction as the data**;
  full reload when below `CHANGE_TRACKING_MIN_VALID_VERSION`.
- Linked servers: prefer `OPENQUERY` (the remote side filters) over four-part joins (often pulls
  the whole remote table). Keep them out of hot paths.
- Combine across servers in code: ask each side for only what you need, in chunks (2,100
  parameters per request), join with dictionaries.
- Decide consistency per read: source of truth for decisions, replica or copy for display;
  read-your-own-writes for the session that just wrote.
- Reconcile with per-day aggregates first, row details only for the days that differ.

| You know (TypeScript / Node) | Here |
|---|---|
| two `pg` pools, one per database | two connection strings; or one, plus three-part names on the same instance |
| Postgres `dblink` / foreign data wrappers | linked servers and `OPENQUERY` |
| "no transactions across microservices" | the same rule across servers: outbox, sync, reconcile |
| Debezium / logical replication | change data capture; change tracking for "which keys changed" |
| read replicas with Prisma `$replica()` | readable secondaries with `ApplicationIntent=ReadOnly` |
| `Promise.all` + `Map` to join two API results | query each server, join with `Dictionary` in C# (exercise 6) |

## One server, many databases

Everything on one instance can be reached from one connection:

```sql
-- From the MES database: the ERP's stock, by its full name.
SELECT o.Id, o.Product, s.Qty
FROM dbo.Orders AS o
JOIN ERP_PROD.dbo.Stock AS s ON s.Product = o.Product;
```

That works, and it hard-codes `ERP_PROD`. On the test server the database is `ERP_TEST`, and on
a developer's laptop something else. Search-and-replace before each deployment is how production
outages start. A **synonym** fixes it:

```sql
CREATE SYNONYM dbo.ErpStock FOR ERP_PROD.dbo.Stock;   -- once per environment, by a deployment script
SELECT o.Id, s.Qty FROM dbo.Orders AS o JOIN dbo.ErpStock AS s ON s.Product = o.Product;  -- the code, everywhere
```

A synonym is checked only when used, so it can be created before its target exists, and a typo
shows up at the first query, not at creation. Exercise 1 makes them from code and refuses names
that could be SQL injection.

A **transaction** on one connection covers every database of the instance it touches. It is a
normal local transaction: same speed, same locks, no extra services. Exercise 2 relies on that.

## Another server

| Way | What it is | Good for | Watch out |
|---|---|---|---|
| **Two connections in C#** | your code queries each server and combines | almost everything | you write the join; chunk large id lists (exercise 6) |
| **Linked server, four-part name** | `ERPSRV.Erp.dbo.Stock` in a query | small lookups, admin scripts | may copy the whole remote table to filter it locally; remote statistics are poor |
| **`OPENQUERY(ERPSRV, '...')`** | sends the text to the remote server, returns its result | filtered reads from the other server | the query text is a string; no parameters (build it carefully) |
| **Replication / availability groups** | SQL Server keeps a copy on another server | read-only reporting copies | the copy lags; you choose which reads may use it (exercise 5) |
| **Change tracking / CDC + a sync job** | your job copies what changed | keeping a table in another system up to date | idempotent apply, version stored with the data (exercise 3) |
| **Outbox + messages** | the writer records an event in its own transaction, a relay sends it | "tell the other system something happened" | module 25 |

## Transactions across servers

```mermaid
sequenceDiagram
    participant App
    participant DTC as MSDTC
    participant MES as MES server
    participant ERP as ERP server
    App->>MES: INSERT shipment (enlisted)
    App->>ERP: UPDATE stock (enlisted)
    App->>DTC: commit
    DTC->>MES: prepare?
    DTC->>ERP: prepare?
    MES-->>DTC: yes (locks held)
    ERP-->>DTC: yes (locks held)
    DTC->>MES: commit
    DTC->>ERP: commit
```

Two-phase commit is correct, and it has costs that matter in a plant:

- **Locks are held across network round trips.** Every lock taken stays until the coordinator's
  final message arrives. Slow network, slow everything.
- **In-doubt transactions.** If the coordinator dies between "yes" and "commit", the servers do
  not know the outcome. The rows stay locked until a DBA resolves it in Component Services.
- **Infrastructure.** MSDTC must run on every machine, with network DTC access and firewall
  rules. It is a frequent cause of "it works on the old server" migrations failing.
- **Not on modern .NET by default**, and not in most cloud databases at all.

So the senior answer is usually: **do not need it**. Give each fact one owner. The MES owns
"what was shipped"; it commits that in its own database, plus an outbox row in the same
transaction. The ERP learns about it from a message or a sync and updates its stock, idempotently.
For a few seconds the ERP's stock is too high. If that is unacceptable for some decision, that
decision reads the MES, or the two are moved into one database.

How `TransactionScope` decides (SQL Server 2008 and later):

| Inside one `TransactionScope` | Result |
|---|---|
| one connection, opened once | local transaction |
| two connections with the **same** connection string, one after the other (closed before the next opens) | local (the pooled connection is reused) |
| two connections open **at the same time** | distributed |
| two **different** connection strings, even to the same server | distributed |
| a connection to another server, or another resource (MSMQ, a second database product) | distributed |

`Examples/CrossServerTour.cs` shows the first and the fourth row.

## Keeping a copy in sync

| Technique | Gives you | Cost | Use it when |
|---|---|---|---|
| `LastModified` column | rows touched since a time | a column, an index, discipline in every writer | simple cases; misses deletes and same-second writes |
| `rowversion` column | rows changed since a binary counter | 8 bytes per row | like `LastModified`, without clock problems; still misses deletes |
| **change tracking** | *which keys* changed (I/U/D) since a version | small, synchronous | "make my copy match", deletes included (exercise 3) |
| **change data capture** | every change with old and new values | the log reader job, more storage; not in every edition before 2016 SP1 | audit, history, event streams |
| triggers into a queue table | anything you code | runs inside every writer's transaction | last resort |
| transactional replication | a managed copy on another server | setup, monitoring | whole tables to reporting servers |

The rules for a sync job, whatever the technique:

1. **Store how far you got in the target, in the same transaction as the data.** If the data
   commits and the version does not (or the other way round), the next run either repeats or
   skips changes.
2. **Make applying idempotent.** Upsert, and delete-if-exists. A run that is repeated after a
   crash must give the same result.
3. **Read a consistent snapshot of the source.** Version and changes from the same moment.
4. **Detect lost history** and fall back to a full copy, instead of silently missing changes.
5. **Monitor the lag**: the age of the last successful run is a health check (module 29).

## Strong or eventual: deciding per read

| The read is for... | It needs | Read from |
|---|---|---|
| a decision that cannot be taken back (ship, book, promise, release) | strong | the owner's primary database |
| the user who just made the change ("did it save?") | read your own writes | primary, until the copy has caught up |
| a dashboard, a list, a report | recent is fine | replica, copy, cache |
| month-end figures | complete and agreed | the reconciled data (exercise 4) |

An availability group's readable secondary reports its lag in
`sys.dm_hadr_database_replica_states` (`secondary_lag_seconds`, SQL Server 2016 and later), and is
reached through the listener with `ApplicationIntent=ReadOnly`. Exercise 5 routes reads with
those two facts.

## Run it

```bash
make examples M=38     # Windows: .\course examples 38    the tour in Examples/CrossServerTour.cs
make test M=38         # Windows: .\course test 38        your exercises
make solutions M=38    # Windows: .\course solutions 38   the reference solutions
```

Read `Examples/CrossServerTour.cs` first. It joins across the two databases with a three-part
name, keeps a `TransactionScope` local with one connection, shows what happens when a second
connection string joins (MSDTC on Framework, an exception on .NET 10), lists change tracking's
output after a few changes, shows a copy lagging until the next sync, and prints the linked
server patterns.

## Exercises, step by step

The files are in `Exercises/`. Everything is C# 7.3. The MES database plays one system and the
ERP database the other. Exercises 1 and 2 are about **one server**; 3, 4 and 6 about **two systems
that must agree** without a shared transaction; 5 about **choosing where to read**. They do not
depend on each other: the database reset makes the synonyms of exercise 1 for you.

Each exercise starts with the situation, what goes wrong, and the pattern that solves it, then
an animation of the **idea**, a plan in plain words, and hints. Try for at least ten minutes
before opening a hint. When your tests are green, or when you are truly stuck, each exercise links
to its **solution explained line by line**.

### Exercise 1 · Database names are configuration: `Synonyms`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

**The situation.** The MES reads the ERP's stock and postings. The ERP database is `ERP_TEST` on
the test server and `ERP_PROD` in the plant. The SQL in the MES says `ERP_PROD.dbo.Stock` in
forty places.

**What goes wrong.** Every deployment to test needs forty edits, and one forgotten edit means the
test system quietly reads **production** stock. Or a database is renamed during a migration and
forty queries break at once.

**The pattern.** The code uses local names (`dbo.ErpStock`); a **synonym** per environment says
where they point. Changing environment is one script, run by the deployment. File:
`Exercises/Synonyms.cs`.

**New ideas you will use**

- `CREATE SYNONYM dbo.ErpStock FOR [ErpDb].dbo.Stock;` and `DROP SYNONYM IF EXISTS dbo.ErpStock;` (SQL Server 2016 and later).
- Object and database names **cannot be parameters**. They are pasted into the SQL text, so they must be validated first: a whitelist regex such as `^[A-Za-z_][A-Za-z0-9_]{0,127}$`.
- `connection.BeginTransaction()` and Dapper's `transaction:` argument, so both synonyms move together.
- `sys.synonyms` (`name`, `schema_id`, `base_object_name`) to ask where a synonym points.

**A plan in plain words**

1. `PointAtAsync`: if the name does not match the regex, throw `ArgumentException` (before any connection).
2. Build one batch: for each table in `Tables`, a `DROP SYNONYM IF EXISTS` and a `CREATE SYNONYM`.
3. Open, begin a transaction, execute the batch with it, commit.
4. `TargetOfAsync`: one query on `sys.synonyms` with the name as a **parameter**; `QuerySingleOrDefaultAsync<string>` gives `null` when there is no row.

<details>
<summary>Hint 1</summary>

```csharp
sql.Append("CREATE SYNONYM dbo.Erp").Append(table)
   .Append(" FOR [").Append(erpDatabase).Append("].dbo.").Append(table).Append(";\n");
```

The square brackets are not protection on their own (a name can contain `]`); the regex is.

</details>

<details>
<summary>Hint 2</summary>

```sql
SELECT base_object_name FROM sys.synonyms
WHERE name = @synonym AND schema_id = SCHEMA_ID(N'dbo');
```

</details>

**Common mistakes**

- Validating with a blacklist ("no semicolons"). There are always more tricks; allow only what a plain name looks like.
- Opening the connection before validating. The test passes a connection string that leads nowhere, on purpose.
- Creating the synonyms in two separate transactions. In between, the MES reads stock from one ERP and postings from another.

**Check it:** `make test M=38 EX=1` &nbsp;·&nbsp; Windows: `.\course test 38 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Two databases, one transaction, no MSDTC: `ShipmentPoster`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

**The situation.** Shipping a pallet writes a row in the MES (`dbo.Shipments`) and takes the
parts off the ERP's stock. Both databases are on the same server.

**What goes wrong.** Written as two separate calls, the second one sometimes fails (not enough
stock, a timeout, a deployment restart): the MES says shipped, the ERP still sells the parts.
Written with `TransactionScope` and two connection strings, it escalates to MSDTC, which on the
new server is not configured, so it fails in production on the first day.

**The pattern.** On one instance, **one connection and one ordinary transaction** cover both
databases. The ERP table is reached through the synonym from exercise 1. File:
`Exercises/ShipmentPoster.cs`.

**New ideas you will use**

- `using (var transaction = connection.BeginTransaction())` and passing `transaction` to every Dapper call. A command without it fails: "ExecuteNonQuery requires the command to have a transaction...".
- `ExecuteAsync` returns the number of rows changed: `0` from the `UPDATE` means the product has no stock row.
- Error **547**: a `CHECK` (or foreign key) constraint refused the change. Here: stock would go below zero.
- `transaction.Rollback()` undoes everything done in the transaction so far, in both databases.

**A plan in plain words**

1. Open the MES connection and begin a transaction.
2. `INSERT` the shipment, with the transaction.
3. `UPDATE dbo.ErpStock SET Qty = Qty - @qty WHERE Product = @product`, with the transaction; keep the row count.
4. Row count not 1: roll back, return `false`. Else commit, return `true`.
5. Catch `SqlException` with `Number == 547`: roll back, return `false`.

<details>
<summary>Hint 1</summary>

```csharp
var updated = await connection.ExecuteAsync(
    "UPDATE dbo.ErpStock SET Qty = Qty - @qty WHERE Product = @product;",
    new { product, qty }, transaction);
```

</details>

<details>
<summary>Hint 2</summary>

`catch (SqlException ex) when (ex.Number == 547)` inside the `using` of the transaction, so you can
still call `transaction.Rollback()`. Without `SET XACT_ABORT ON`, a failed statement does not end
the transaction by itself: the `INSERT` before it would stay, waiting for your commit or rollback.

</details>

**Common mistakes**

- Committing the `INSERT` before the `UPDATE` "to keep transactions short". Short, and wrong.
- Checking stock first with a `SELECT`, then updating. Between the two, another shipment takes the parts. Let the `UPDATE` and the `CHECK` decide, atomically.
- Catching every exception and returning `false`. A timeout is not "not enough stock"; let it fly.

**Check it:** `make test M=38 EX=2` &nbsp;·&nbsp; Windows: `.\course test 38 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · Keep a copy in sync with change tracking: `ChangeSync`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

**The situation.** The ERP needs the MES production orders, kept up to date within a minute. The
first version copied the whole table every minute; with 2 million orders it takes 50 seconds.
The second version copied rows with `LastModified > @lastRun`.

**What goes wrong.** Deleted orders never disappear from the copy (a deleted row has no
`LastModified`). Rows written in the same second as the last run are skipped. A crash after
copying but before saving `@lastRun` copies everything again; a crash the other way round loses
changes for ever.

**The pattern.** SQL Server's **change tracking** records which keys changed (insert, update,
delete) since a version number. The job reads the changes and the current version in one
snapshot, applies them **idempotently**, and stores the version **with** the data, in one
transaction. When the stored version is too old (history cleaned up), it starts again from a
full copy. File: `Exercises/ChangeSync.cs`.

**New ideas you will use**

- `CHANGE_TRACKING_CURRENT_VERSION()`: the version of the last committed change in the database.
- `CHANGETABLE(CHANGES dbo.Orders, @last) AS ct`: one row per key changed since `@last`, with `SYS_CHANGE_OPERATION` = `I`, `U` or `D`. Several changes to one row come back as one.
- `CHANGE_TRACKING_MIN_VALID_VERSION(OBJECT_ID(N'dbo.Orders'))`: older history has been cleaned up; a `@last` below it cannot be trusted.
- `BeginTransaction(IsolationLevel.Snapshot)` on the source (module 37), so the version and the changes belong to the same moment.
- Dapper runs a command once per item when given a list: `ExecuteAsync(sql, listOfChanges, transaction)`.
- Upsert: `UPDATE ...; IF @@ROWCOUNT = 0 INSERT ...;`.

**A plan in plain words**

1. Read `LastVersion` from the ERP's `dbo.SyncState` (`QuerySingleOrDefaultAsync<long?>`; `null` = never synced).
2. On the MES, in a snapshot transaction: read the current version and the minimum valid version. Full copy (every order as `'I'`) if never synced or too old; else the `CHANGETABLE` query with a `LEFT JOIN` to the orders.
3. On the ERP, in one transaction: on a full copy, delete all of `OrderCopy` first; delete the `D` rows; upsert the rest; upsert `SyncState` with the current version. Commit.
4. Return the number of changes.

<details>
<summary>Hint 1</summary>

```sql
SELECT ct.SYS_CHANGE_OPERATION AS Operation, ct.Id, o.Product, o.Qty, o.Status
FROM CHANGETABLE(CHANGES dbo.Orders, @last) AS ct
LEFT JOIN dbo.Orders AS o ON o.Id = ct.Id;
```

Read `current` **before** the changes, in the same snapshot. Read after, and a change committed in
between would be counted as synced without having been read.

</details>

<details>
<summary>Hint 2</summary>

```csharp
await erp.ExecuteAsync("DELETE dbo.OrderCopy WHERE Id = @Id;",
    changes.Where(c => c.Operation == "D"), transaction);
```

The `SyncState` upsert is the last statement before `Commit()`. If anything before it fails, the
whole transaction rolls back, and the next run starts from the same version: nothing lost.

</details>

**Common mistakes**

- Saving the version in the source database, or in a file. It must commit with the data it describes.
- An `INNER JOIN` to the orders: deleted orders vanish from the change list.
- Treating `I` as "insert" in the target. After a crash and a retry, the row is already there; upsert.
- Forgetting the minimum valid version. After a long outage the job "succeeds" with a copy that is quietly wrong.

**Check it:** `make test M=38 EX=3` &nbsp;·&nbsp; Windows: `.\course test 38 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · Prove two systems agree: `Reconciler`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

**The situation.** At month end, finance asks whether the ERP's production postings match what
the MES recorded. They are on different servers. Last year someone exported both to Excel and
compared 400,000 rows with VLOOKUP for two days.

**What goes wrong.** Pulling every row from both sides is slow and heavy on both servers, and the
result ("12 differences somewhere") is hard to act on. Without a regular check, a lost message in
March is found in December.

**The pattern.** Compare **aggregates** first: per day, how many records and how many parts,
computed by each database on its own. Only the days that differ need a closer look: for those,
fetch that day's rows from both sides and compare them in C#. File: `Exercises/Reconciler.cs`.

**New ideas you will use**

- `GROUP BY CAST(ProducedAt AS date)` with `COUNT(*)` and `SUM(Qty)`: one row per day instead of thousands.
- The half-open range `>= @from AND < @to` (module 37).
- `ToDictionary` to index each side, and `Keys.Union(...)` for a **full outer join** in C#: keys from either side.
- `int?` for "missing on this side".

**A plan in plain words**

1. `CompareDaysAsync`: the per-day query on each side (`dbo.Production` in the MES, `dbo.Postings` in the ERP), each into a dictionary by day.
2. For every day in either dictionary, sorted: the totals on each side (a missing day is 0 and 0). Different count or different sum: add a `DayDifference`.
3. `FindDifferencesAsync`: that day's `Id` and `Qty` from both sides into two dictionaries (the ERP's column is `ProductionId`).
4. For every id in either, sorted: skip it if both have it with the same quantity; else add a `RowDifference` with `null` for the missing side.

<details>
<summary>Hint 1</summary>

```sql
SELECT CAST(ProducedAt AS date) AS Day, COUNT(*) AS Rows, SUM(Qty) AS Qty
FROM dbo.Production
WHERE ProducedAt >= @from AND ProducedAt < @to
GROUP BY CAST(ProducedAt AS date);
```

</details>

<details>
<summary>Hint 2</summary>

```csharp
foreach (var day in mes.Keys.Union(erp.Keys).OrderBy(d => d))
{
    DayTotal m, e;
    if (!mes.TryGetValue(day, out m)) m = none;   // none: a DayTotal with zeros
    if (!erp.TryGetValue(day, out e)) e = none;
    ...
}
```

</details>

**Common mistakes**

- Comparing counts only. Day 3 has 10 records on both sides and still differs: one quantity is wrong.
- Looping over the MES days only. A day that exists only in the ERP (a posting with no production behind it) is the most suspicious one.
- Comparing sums only. A missing 10 and a duplicated 10 cancel out; the count catches it.

**Check it:** `make test M=38 EX=4` &nbsp;·&nbsp; Windows: `.\course test 38 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · Choose where each read goes: `ConsistencyRouter`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

**The situation.** The plant's SQL Server is in an availability group with a readable secondary.
IT asks for the dashboards and reports to read from the secondary, to keep the primary free for
the lines.

**What goes wrong.** Switch everything to the secondary and the operator who just released an
order refreshes the screen and does not see it ("did it save?", released again: a duplicate).
The stock check before shipping reads a value three seconds old and promises parts that just went
out. During an index rebuild the secondary falls minutes behind and nobody notices.

**The pattern.** Decide **per read**: reads that must be current go to the primary; a session
that wrote more recently than the replica's lag reads the primary until the replica has its
write; an unknown or excessive lag sends everything to the primary. The rest goes to the replica.
File: `Exercises/ConsistencyRouter.cs`. No server needed: the clock and the lag are given.

**New ideas you will use**

- `SqlConnectionStringBuilder` and its `ApplicationIntent` property: `ApplicationIntent.ReadOnly` asks the availability group listener for a readable secondary.
- `ConcurrentDictionary<string, DateTime>`: many threads record writes at once (module 16).
- `TimeSpan?`: `null` means "lag unknown".
- An injected clock, `Func<DateTime>`, so the tests can move time.

**A plan in plain words**

1. `ReplicaConnectionString`: a builder from the primary's string, set `ApplicationIntent`, return `ConnectionString`.
2. `RecordWrite`: ignore null or empty; else store the clock's time for that session.
3. `ChooseFor`, in order: `MustBeCurrent` → primary. Lag `null` or above the maximum → primary. The session wrote no longer ago than the lag → primary. Else the replica.

<details>
<summary>Hint 1</summary>

```csharp
var builder = new SqlConnectionStringBuilder(primaryConnectionString)
{
    ApplicationIntent = ApplicationIntent.ReadOnly,
};
return builder.ConnectionString;
```

</details>

<details>
<summary>Hint 2</summary>

The replica has everything committed up to `now - lag`. The session's write at `wroteAt` is there
when `wroteAt <= now - lag`, that is when `now - wroteAt >= lag`. Before that: primary.

</details>

**Common mistakes**

- A fixed "read the primary for 5 seconds after a write". Right until the lag is 6 seconds.
- Treating an unknown lag as zero. The monitoring query failed; that is when the replica is most likely to be far behind.
- A plain `Dictionary`: two threads writing at once can corrupt it.

**Check it:** `make test M=38 EX=5` &nbsp;·&nbsp; Windows: `.\course test 38 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · Join two servers in code: `RemoteLookup`, `ProgressReport`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

**The situation.** The order progress screen shows, per order, the customer and quantity (ERP)
next to the parts produced (MES). Two servers, no linked server (IT will not allow one).

**What goes wrong.** The first version runs one ERP query **per order**, 3,000 round trips. The
second fetches all orders with `WHERE Id IN @ids`, and works in test with 50 orders, and fails in
production: "The incoming request has too many parameters. The server supports a maximum of 2100
parameters." The third fetches the whole ERP order table every time, 2 million rows.

**The pattern.** Ask each server for exactly what is needed: the produced totals from the MES,
then the ERP orders for **those ids**, a thousand at a time. Join with a dictionary in C#. Keep
rows that have no partner, marked as such. File: `Exercises/RemoteLookup.cs`.

**New ideas you will use**

- Dapper expands `WHERE Id IN @ids` into `@ids1, @ids2, ...`: one parameter per item. SQL Server allows 2,100 per request, so chunk (or use a table-valued parameter, module 36).
- `Distinct()`, `Skip(n).Take(size)` for chunks.
- `GroupBy` and `Sum` to add up several totals per order; `TryGetValue` for the join.

**A plan in plain words**

1. `GetOrdersAsync`: distinct ids; none → empty dictionary without connecting.
2. Open one connection; for each chunk of `ChunkSize` ids, query `dbo.ErpOrders WHERE Id IN @chunk` and add the rows to the dictionary.
3. `ProgressReport.Build`: group the produced totals by order, sorted; for each, look up the ERP order. Found: its customer and quantity. Not found: `NotInErp` and 0. Remaining is `Max(0, ordered - produced)`.

<details>
<summary>Hint 1</summary>

```csharp
for (var start = 0; start < unique.Count; start += ChunkSize)
{
    var chunk = unique.Skip(start).Take(ChunkSize).ToList();
    var rows = await connection.QueryAsync<ErpOrder>(
        "SELECT Id, Customer, Qty, DueDate FROM dbo.ErpOrders WHERE Id IN @chunk;", new { chunk });
    ...
}
```

</details>

<details>
<summary>Hint 2</summary>

Keep the order that the ERP does not know. "Produced 5 for an order nobody ordered" is exactly
the line a planner needs to see; dropping it hides a data problem.

</details>

**Common mistakes**

- One query per id (the N+1 problem of module 27, across a network).
- Chunking, but opening a new connection per chunk. One connection, several queries.
- An inner join in C# (`Join` in LINQ): orders missing on one side disappear silently.

**Check it:** `make test M=38 EX=6` &nbsp;·&nbsp; Windows: `.\course test 38 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

---

## Things a senior would point out

- **Give every fact one owner.** Stock belongs to the ERP, production counts to the MES. Two
  systems that both "own" a number will disagree, and no technique fixes that. Most
  cross-system problems are ownership problems in disguise.
- **A distributed transaction is a design smell, not a tool.** If two servers must change
  together, ask whether one of them should own both facts, or whether a short delay with an outbox
  and an idempotent receiver is acceptable. It almost always is.
- **Find hidden MSDTC dependencies before a migration.** Search for `TransactionScope` and check
  which connections open inside it. Run the tests with MSDTC stopped. The Framework-to-.NET move
  turns silent promotion into an exception.
- **Linked servers are for admins, not for applications.** They run as one fixed login,
  they hide network calls inside innocent-looking joins, and they make a query's speed depend
  on another server's mood. If an application needs data from two servers, the application
  should make two calls.
- **Every copy needs an owner, a lag metric and a reconciliation.** Who fixes it when it
  breaks, how far behind is it right now, and how do we know it is correct. A sync job without
  those three is a future incident.
- **Reconcile at the level the business cares about.** Finance cares about parts and money per
  day and per order, not about rows. Start with those totals; drill down only where they differ.
- **Idempotency makes everything here safe to retry.** Upserts, delete-if-exists, messages with
  ids (module 24). A sync that can be run twice without harm can be run after every doubt.
- **Snapshot reads for change tracking are not optional in production.** Without them, a
  change committed between "read version" and "read changes" can be skipped for ever.
- **Time zones and clocks cross servers too.** Two servers' `GETDATE()` are two clocks; compare
  UTC values written by one authority, and never assume two machines agree on what time it is.
- **Know the bigger tools by name:** availability groups (high availability plus readable
  secondaries), transactional replication, CDC with a log-based connector (Debezium) feeding a
  message bus, and SQL Server's Service Broker for queued messages inside the database.

**Where next:** this completes the SQL Server depth track (36 to 38). Module 25 has the outbox
and inbox that carry changes between systems without a shared transaction; module 26 the durable
workflows that coordinate several systems step by step, with compensation when a step fails.
