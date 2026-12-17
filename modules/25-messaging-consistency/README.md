# 25 · Messaging and eventual consistency

**Level:** advanced · **Time:** 5–6 hours · **Prerequisites:** 04, 06, 22, 24 (10 or 21 help)

> **Who this is for:** your data lives in more than one system. The ERP plans the order, the MES
> runs it, a warehouse system moves the material, and a queue or a broker carries messages
> between them. No single database transaction spans all of that. This module is about building
> correct software anyway: the **outbox** and **inbox** patterns, queues and dead letters,
> **sagas** for multi-step operations, and **reconciliation** as the safety net.

<!-- real-world:start -->
## Real-world example

**The situation.** An order is saved in the MES, and a message must tell the ERP. The save works;
the message is lost when the broker restarts. The ERP never hears about the order, and nobody
notices until the customer calls.

**What goes wrong.** Two writes, to two systems, cannot both be guaranteed by one transaction. Send
first and the save may fail; save first and the send may fail. Either way, the systems disagree, and
nothing finds out.

**The solved pattern.** **Write the message into your own database with the data, then deliver it
until it arrives.** The outbox stores the message in the same transaction as the order. A relay
sends it, again if needed. The receiver's inbox ignores repeats. Work across systems that cannot be
rolled back is undone step by step (a saga). A reconciler compares both sides every night as the
last safety net. NServiceBus and MassTransit package the outbox and inbox for .NET. Exercises 1 to 6
build each piece in that order.

**Interview version:** "Explain the CAP theorem."
**Job version:** the MES and the ERP agree on every order by morning, even after a broker restart.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

Inside **one** database you have a wonderful tool, the **transaction**: several changes happen
together or not at all. Book the material out *and* mark the order as started. If anything fails
in between, the database undoes everything, and nobody ever sees a half-finished state.

The moment a **second system** is involved, that tool is gone. Your service saves an order in its
database and must tell the MES about it. Those are two writes to two systems, and there is always
a moment between them at which the process can crash or the network can fail:

```mermaid
flowchart TB
    subgraph A["Save first, then send"]
        direction LR
        A1["save order ✔"] --> A2["💥 crash, or broker down"] --> A3["message never sent<br/><b>the MES never hears of the order</b>"]
    end
    subgraph B["Send first, then save"]
        direction LR
        B1["send message ✔"] --> B2["💥 crash, or database error"] --> B3["order never saved<br/><b>the MES builds an order that does not exist</b>"]
    end
```

This is called the **dual-write problem**, and no ordering of the two lines fixes it. The fix is
to stop doing two writes. Write the message **into your own database**, in the same transaction
as the order, in a table called the **outbox**. A small background job then carries the messages
from that table to the broker, and retries until each one is delivered:

```mermaid
sequenceDiagram
    participant S as Your service
    participant DB as Your database
    participant R as Relay (background job)
    participant Q as Broker / queue
    participant C as Consumer (other system)
    S->>DB: BEGIN
    S->>DB: INSERT order
    S->>DB: INSERT outbox row (the message)
    S->>DB: COMMIT   (both, or neither)
    loop every few seconds
        R->>DB: read unsent outbox rows
        R->>Q: publish
        R->>DB: mark row as sent
    end
    Q->>C: deliver (at least once)
    C->>C: seen this message id? then skip (inbox)
```

Two consequences follow, and the rest of the module deals with them:

1. **Messages can arrive twice.** If the relay crashes after "publish" and before "mark as sent",
   it publishes that message again. So the consumer keeps a list of the message ids it has
   processed, the **inbox**, and skips repeats. (This is module 24's idempotency, applied to
   messages.)
2. **The other system knows a little later.** For a few seconds the ERP says "released" and the
   MES still says "planned". Both are correct for their moment. The systems are not consistent
   *now*, but they will be *soon*. That is **eventual consistency**, and it is the normal state of
   every factory's IT landscape.

### Strong and eventual consistency

| | Strong consistency | Eventual consistency |
|---|---|---|
| Promise | Everybody sees the same data at the same moment | Everybody will see the same data once the messages have arrived |
| Where you have it | Inside one database transaction | Between systems that talk through messages, files or APIs |
| What it costs | Both parties must be up and reachable at the same time | You must handle "not yet", duplicates and disorder |
| When the network between them fails | The operation fails (nothing works) | Each side keeps working; they catch up afterwards |

A factory cannot stop the line because the ERP is being patched. That is why plant-floor
integration is almost always eventual: the MES keeps running on what it knows and the two sides
catch up when the connection is back.

### Key terms

| Term | Meaning |
|---|---|
| **Message** | A small packet of data with an id, sent from one system to another through a queue. |
| **Command / event** | A command asks for something ("release order 7"). An event states that something happened ("order 7 was released"). |
| **Queue** | A waiting line for messages. Each message goes to **one** consumer. |
| **Topic / publish-subscribe** | Each **subscriber** gets its own copy of every message. |
| **Broker** | The server that holds the queues: RabbitMQ, Azure Service Bus, MSMQ. |
| **Dual write** | Writing to two systems without a common transaction. One of them will be missed some day. |
| **Outbox** | A table in your own database that holds messages to send, written in the same transaction as the business data. |
| **Relay / dispatcher** | The background job that moves outbox rows to the broker. |
| **Inbox** | A table of processed message ids, written in the same transaction as the message's effect. |
| **Acknowledge (ack)** | Telling the broker "I am done with this message, remove it". |
| **Poison message** | A message that fails every time it is processed. |
| **Dead-letter queue (DLQ)** | Where the broker puts messages that could not be processed, for a human to inspect. |
| **Saga** | A multi-step operation across systems where each step has an "undo" in place of a rollback. |
| **Compensation** | The action that undoes a completed step: release the reservation, cancel the booking. |
| **Read model / projection** | A copy of data, shaped for reading, kept up to date by events. It lags a little. |
| **Reconciliation** | Regularly comparing two systems and repairing the differences. |
| **System of record** | The one system that **owns** a piece of data. Everybody else has copies. |
<!-- plain-words:end -->

> **On .NET Framework:** all the patterns here are plain C# and SQL and work unchanged. The
> brokers differ. **MSMQ** (`System.Messaging`) exists only on .NET Framework and is the classic
> on-premises choice; it ships with Windows and gets no new features. **RabbitMQ.Client**
> (version 6 targets Framework 4.6.2 directly, version 7 through .NET Standard 2.0) and
> **Azure.Messaging.ServiceBus** (.NET Standard 2.0) both run on Framework 4.6.2 and later.
> The relay runs in a Windows service where modern .NET would use a `BackgroundService`
> (modules 14 and 29).

## What you need

Nothing to install. The exercises use a small in-memory database with real transaction behaviour
(`Support/FakeDatabase.cs`: everything becomes visible at `Commit`, or never), a fake broker and a
fake queue. Each has a switch that tests use to make it fail at exactly the wrong moment.

## The short version, for experienced developers

- Never write to your database and to a broker (or another API) in sequence and hope. Use a
  **transactional outbox**: business rows and message rows in one local transaction.
- A **relay** polls the outbox, publishes in order, and marks rows as sent. It gives
  **at-least-once** delivery; duplicates are part of the contract.
- Consumers are **idempotent**: an **inbox** row (unique message id) is inserted in the same
  transaction as the effect.
- Settle every received message: complete, abandon (retry), or **dead-letter** with a reason.
  Bound the retries. Monitor the dead-letter queue.
- There is no distributed rollback. Multi-system operations are **sagas**: each step has a
  **compensation**, run in reverse order on failure. Compensations must be idempotent and can
  themselves fail, so they need an alarm.
- Decide the **system of record** for every field. Copies are updated by events and corrected
  by a periodic **reconciliation** job that tolerates in-flight changes.
- Ordering is not guaranteed in general. Carry a version, or treat events as hints and fetch
  the current state.

## Which broker?

| | MSMQ | RabbitMQ | Azure Service Bus |
|---|---|---|---|
| Runs | on each Windows machine | a server you operate (on-premises or cloud) | Microsoft's cloud |
| .NET Framework | yes (`System.Messaging`), and **only** there | yes | yes |
| Modern .NET | no official client | yes | yes |
| Publish-subscribe | no (queues only) | yes (exchanges) | yes (topics and subscriptions) |
| Acknowledge | transactional receive | `BasicAck` / `BasicNack` | `CompleteMessageAsync` / `AbandonMessageAsync` |
| Dead letters | dead-letter queues, handling is up to you | dead-letter exchange; delivery limit on quorum queues | built in, after `MaxDeliveryCount` (default 10) |
| Ordering | per queue | per queue, lost on requeue | per **session** if you use sessions |
| Duplicate detection | no | no | optional, by `MessageId` within a time window |
| Typical use in a plant | older line-of-business apps on the same domain | on-premises integration hub | cloud and plant-to-cloud |

On top of a raw client, many teams use a messaging library that implements outbox, inbox,
retries and sagas for them, for example MassTransit or NServiceBus. Check which versions support
.NET Framework and what their licences require before relying on one. Either way, you need to
understand what they do, and that is what the exercises build.

**A database table as a queue** is also a legitimate choice, and a common one on-premises: no
extra server, and the "queue" takes part in your SQL transactions. The outbox is exactly that.
It works well up to some hundreds of messages per second.

## The outbox and inbox in SQL Server

```sql
CREATE TABLE Outbox (
    Sequence   bigint IDENTITY PRIMARY KEY,     -- gives the sending order
    MessageId  nvarchar(100) NOT NULL UNIQUE,   -- never changes, the receiver deduplicates on it
    Type       nvarchar(100) NOT NULL,
    Body       nvarchar(max) NOT NULL,
    CreatedAt  datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
    SentAt     datetime2 NULL                   -- NULL = still waiting
);
CREATE INDEX IX_Outbox_Unsent ON Outbox (Sequence) WHERE SentAt IS NULL;

CREATE TABLE Inbox (
    MessageId   nvarchar(100) NOT NULL PRIMARY KEY,
    ProcessedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
);
```

Writing (exercise 1), with Dapper from module 21:

```csharp
using (var tx = connection.BeginTransaction())
{
    connection.Execute("INSERT INTO Orders (OrderNo, Material, Quantity) VALUES (@OrderNo, @Material, @Quantity)", order, tx);
    connection.Execute("INSERT INTO Outbox (MessageId, Type, Body) VALUES (@id, 'order.placed', @body)",
        new { id = "order-placed:" + order.OrderNo, body = JsonConvert.SerializeObject(order) }, tx);
    tx.Commit();
}
```

Reading in the relay (exercise 2):

```sql
SELECT TOP (@batch) Sequence, MessageId, Type, Body
FROM   Outbox
WHERE  SentAt IS NULL
ORDER  BY Sequence;
-- publish each row, then:
UPDATE Outbox SET SentAt = SYSUTCDATETIME() WHERE Sequence = @sequence;
```

Run **one** relay per outbox if the order of messages matters. If you need several for
throughput, each must lock the rows it takes (`WITH (UPDLOCK, READPAST, ROWLOCK)` inside a
transaction), and you give up strict ordering. Delete or archive sent rows on a schedule, or the
table grows without limit.

With EF Core or EF6 the outbox row is one more entity added before `SaveChanges()`: one call,
one transaction.

## Who owns what: ERP and MES

Most consistency arguments end when someone writes this table down. Each piece of data has
**one** owner. Only the owner changes it; everybody else holds a copy and asks the owner for
changes.

| Data | System of record | The other side |
|---|---|---|
| Production order, planned quantity, due date | ERP | MES holds a copy; never edits it |
| Order status on the line (started, paused, finished) | MES | ERP receives events |
| Produced and scrapped quantities | MES | ERP receives confirmations and books them |
| Bill of materials, routing | ERP (or PLM) | MES holds a copy per order, frozen at release |
| Stock levels in the warehouse | ERP / WMS | MES reports consumption; does not set levels |
| Machine state, counters, alarms | Machine / MES | ERP gets aggregates at most |

When both sides can change the same field, you need a **conflict rule**, chosen per field and
agreed with the business:

| Rule | How it works | Fits |
|---|---|---|
| Owner wins | changes from the non-owner are rejected or overwritten | master data |
| Version check | "update if the version is still N", otherwise reload and decide again | edits by people |
| Last writer wins | the newest timestamp replaces the older value | low-value settings; dangerous for quantities (and clocks differ) |
| Merge | combine both, for example sum independent counters | counts reported by several stations |
| Ask a human | park both versions and show them to someone | anything where a wrong guess costs money |

## Run it

```bash
make examples M=25     # Windows: .\course examples 25    the tour in Examples/MessagingTour.cs
make test M=25         # Windows: .\course test 25        your exercises
make solutions M=25    # Windows: .\course solutions 25   the reference solutions
```

Read `Examples/MessagingTour.cs` first. It breaks a dual write in both directions, shows a
transaction rolling back, the difference between a queue and a topic, a retried message being
overtaken, a read model that is right but late, and a version check stopping a lost update.

## Exercises, step by step

The files are in `Exercises/`. Everything is C# 7.3, and on Windows every test runs on .NET
Framework 4.8 and on .NET 10.

Exercises 1 to 3 are one chain: write to the **outbox**, **relay** it to the broker, and receive
through an **inbox**. The last test of exercise 3 runs the whole chain with a crash in the
middle. Exercise 4 is the consumer's loop with retries and dead letters, exercise 5 a saga, and
exercise 6 the reconciliation job.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

Read `Support/FakeDatabase.cs` once before you start. The one thing to take from it:
`using (var tx = db.Begin()) { ...; tx.Commit(); }`. Whatever you do through `tx` is stored at
`Commit`, all together. Leave the block without `Commit` and it is as if nothing happened.

### Exercise 1 · One write, not two: `OrderService.PlaceOrder`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Store an order and the message that announces it so that it is impossible to have one without
the other. Notice what the class does **not** have: a broker. File: `Exercises/OrderService.cs`.

**New ideas you will use**

- `using (var tx = _db.Begin()) { ... }`: a transaction. Disposing it without `Commit` is a rollback.
- `tx.AddOrder(order)` and `tx.AddToOutbox(message)` are both only *pending* until `tx.Commit()`.
- `new Message(id, type, body)`. The **id** is built from the order number, so the same order always produces the same message id.
- `throw new ArgumentNullException(nameof(order))` before anything else happens.

**A plan in plain words**

1. Refuse `null`.
2. Begin a transaction in a `using`.
3. Add the order.
4. Add the outbox message: id `"order-placed:" + order.OrderNo`, type `"order.placed"`, body the order number.
5. Commit.

<details>
<summary>Hint 1</summary>

```csharp
using (var tx = _db.Begin())
{
    ...
    tx.Commit();
}
```

</details>

<details>
<summary>Hint 2</summary>

`tx.AddToOutbox(new Message("order-placed:" + order.OrderNo, "order.placed", order.OrderNo));`

</details>

**Common mistakes**

- Two transactions, one for the order and one for the outbox row. That is the dual-write problem again, just inside one database. One test counts the commits.
- A random message id (`Guid.NewGuid()`) when a meaningful one exists. If this method is ever retried after an unclear failure, a derived id lets the receiver recognise the repeat; a random one does not.
- Catching the exception from `Commit` and carrying on. The caller must know the order was **not** placed.
- Publishing to the broker "as well, to be faster". Then you have both mechanisms and the bugs of both.

**Check it:** `make test M=25 EX=1` &nbsp;·&nbsp; Windows: `.\course test 25 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Carry the messages out: `OutboxRelay.DispatchPending`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

The background job that empties the outbox. It is called every few seconds, forever, so it must
be safe to interrupt at any line. File: `Exercises/OutboxRelay.cs`.

**New ideas you will use**

- `_db.ReadUnsent(batchSize)` returns the waiting rows, oldest first.
- `_broker.Publish(message)` throws `BrokerUnavailableException` when the broker is down.
- `break` leaves a `foreach` loop at once.
- `tx.MarkSent(row.Sequence)` in a small transaction of its own, per row.
- The order of the two steps is the whole design: **publish first, then mark**.

**A plan in plain words**

1. Start a counter at 0.
2. For each unsent row, oldest first:
3. Try to publish its message. If the broker is unavailable, stop the loop.
4. Mark the row as sent, in its own transaction, and commit.
5. Count it.
6. Return the counter.

<details>
<summary>Hint 1</summary>

Put only the `Publish` call inside the `try`. The `catch (BrokerUnavailableException)` contains
just `break;`.

</details>

<details>
<summary>Hint 2</summary>

```csharp
using (var tx = _db.Begin())
{
    tx.MarkSent(row.Sequence);
    tx.Commit();
}
```

</details>

**Common mistakes**

- **Mark first, then publish.** If the process dies between the two, the row says "sent" and the message was never sent. It is lost for good, and nothing will ever notice. Publish first, and the worst case is a duplicate, which the receiver can handle.
- Skipping a failed message and continuing with the next ones. Later messages would overtake it ("order released" before "order created").
- Marking all rows in one transaction at the end. A crash half way then re-sends the whole batch.
- Catching every exception around the loop. A failing database must be seen by whoever runs the job.
- Treating the duplicate after a crash as a bug to fix here. It cannot be fixed here. It is the price of never losing a message, and the last test documents it.

**Check it:** `make test M=25 EX=2` &nbsp;·&nbsp; Windows: `.\course test 25 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · Process each message once: `InboxConsumer.Handle`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

The receiving end of the chain. The same message will arrive more than once (exercise 2 showed
why). Its effect, here a stock booking, must happen once. File: `Exercises/InboxConsumer.cs`.

**New ideas you will use**

- `tx.TryAddToInbox(message.Id)` returns `false` if that id was recorded before.
- `Action<FakeDatabase.Transaction> effect`: the caller hands in *what to do* as a method that receives the transaction, so the effect and the inbox entry share it.
- A `return` inside a `using` block still disposes the transaction (that is what `using` guarantees).

**A plan in plain words**

1. Begin a transaction in a `using`.
2. Try to add the message id to the inbox. If that returns false, return false.
3. Run the effect with the transaction.
4. Commit, and return true.

<details>
<summary>Hint 1</summary>

`if (!tx.TryAddToInbox(message.Id)) return false;`

</details>

<details>
<summary>Hint 2</summary>

There is no `try`/`catch` in the solution. If the effect throws, the `using` disposes the
transaction without a commit, and the inbox entry disappears together with everything else.

</details>

**Common mistakes**

- Recording the id in one transaction and applying the effect in another. Crash between them and you have "processed" recorded with no effect (a lost message), or an effect with no record (a double booking on redelivery).
- Catching the effect's exception and committing anyway "so the message does not come back". It will not come back, and its work was never done.
- Checking for duplicates with a separate read before the transaction. Two deliveries at the same moment both read "not seen". The insert into a table with a unique key **is** the check.
- An in-memory `HashSet` of seen ids in production. It is empty after every restart.

**Check it:** `make test M=25 EX=3` &nbsp;·&nbsp; Windows: `.\course test 25 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · Complete, retry or set aside: `MessagePump.ProcessOne`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Every broker works the same way: you **receive** a message, it stays reserved for you, and you
must **settle** it. This method is the decision between the three ways to settle.
File: `Exercises/MessagePump.cs`. The queue is in `Support/FakeQueue.cs`.

**New ideas you will use**

- `_queue.Receive()` returns a `Delivery` (the message and its `DeliveryCount`), or `null` when the queue is empty.
- `_queue.Complete(delivery)`: done. `_queue.Abandon(delivery)`: give it back for another try. `_queue.DeadLetter(delivery, reason)`: set it aside with an explanation.
- Several `catch` blocks are tried from top to bottom; the more specific exception type goes first (module 06).
- `InvalidMessageException` (in `Support/Messages.cs`) means: this message can never work.

**A plan in plain words**

1. Receive. Nothing there: return false.
2. In a `try`: call the handler, then complete the delivery.
3. `catch (InvalidMessageException)`: dead-letter it, with the exception's message as the reason.
4. `catch (Exception)`: if the delivery count has reached the maximum, dead-letter it with the reason `"gave up after N deliveries: <message>"`. Otherwise abandon it.
5. Return true.

<details>
<summary>Hint 1</summary>

`Complete` belongs **inside** the `try`, after the handler. If it were after the `try`/`catch`,
a failed message would be dead-lettered or abandoned and then completed as well.

</details>

<details>
<summary>Hint 2</summary>

```csharp
if (delivery.DeliveryCount >= _maxDeliveries)
    _queue.DeadLetter(delivery, "gave up after " + delivery.DeliveryCount + " deliveries: " + error.Message);
else
    _queue.Abandon(delivery);
```

</details>

**Common mistakes**

- Retrying forever. One message that can never be processed (a **poison message**) then blocks the queue, or burns CPU around the clock.
- Retrying a message that is plainly invalid. Three more attempts will not teach the handler a label format it does not know.
- Completing the message **before** handling it ("so it does not get processed twice"). If the handler then fails, the message is gone. Handle first, complete after: at-least-once.
- Dead-lettering without a reason. The person who opens the dead-letter queue next Tuesday needs to know what happened.
- Letting an exception escape. In a real pump the loop would die, and no message would be processed until someone restarts the service.

**Check it:** `make test M=25 EX=4` &nbsp;·&nbsp; Windows: `.\course test 25 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · Undo without a rollback: `Saga.RunAsync`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Starting a production order means: reserve material in the warehouse system, book a slot on the
machine, confirm to the ERP. Three systems, no common transaction. If step 3 fails, steps 1 and
2 have already happened. Nobody will roll them back for you, so each step brings its own undo.
File: `Exercises/Saga.cs`. The step interface and result type are in `Support/Sagas.cs`.

**New ideas you will use**

- `ISagaStep` has `ExecuteAsync()` and `CompensateAsync()`.
- A `Stack<T>` returns items in reverse order: `Push` to add, `Pop` to take the newest (module 03).
- A `try`/`catch` **inside a loop** lets you record a failure and continue with the next item.
- `await` works inside `catch` blocks.

**A plan in plain words**

1. Keep a stack of completed steps.
2. For each step: execute it inside a `try`, then push it on the stack.
3. If it throws: pop the completed steps one by one. Compensate each in its own `try`. Success: add its name to "compensated". Failure: add its name to "compensation failures". Keep going either way.
4. Return a failed result with the failing step's name, its exception and both lists.
5. If the loop finishes: return a successful result with empty lists.

<details>
<summary>Hint 1</summary>

```csharp
await step.ExecuteAsync().ConfigureAwait(false);
completed.Push(step);
```

Push **after** the await: a step that threw is not on the stack, so it is not compensated.

</details>

<details>
<summary>Hint 2</summary>

```csharp
while (completed.Count > 0)
{
    var done = completed.Pop();
    try { await done.CompensateAsync().ConfigureAwait(false); compensated.Add(done.Name); }
    catch (Exception) { failures.Add(done.Name); }
}
```

</details>

**Common mistakes**

- Compensating in the original order. Undo is last-in, first-out: you cannot release the material while the machine booking that depends on it still stands.
- Stopping at the first compensation that fails. The remaining steps stay half-done **and** nobody is told.
- Compensating the step that failed. It did not complete. (In real life it *may* have happened, which is why compensations must be harmless when there is nothing to undo.)
- Thinking of compensation as a rollback. It is a new business action: the reservation existed for a while, someone may have seen it. Some things cannot be compensated at all (a printed label, a shipped pallet); put those steps **last**.
- Keeping the saga's progress only in memory. If the process dies in step 2, nothing remembers that step 1 needs undoing. Module 26 stores the progress in a table.

**Check it:** `make test M=25 EX=5` &nbsp;·&nbsp; Windows: `.\course test 25 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · The safety net: `Reconciler.Plan`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

Every mechanism above can still miss something: a bug, a restored backup, a message deleted by
hand. So every serious integration has a job that compares both sides and lists the differences.
Here the ERP owns production orders and the MES has copies. File: `Exercises/Reconciler.cs`.
The types are in `Support/Reconciliation.cs`.

**New ideas you will use**

- `list.ToDictionary(order => order.OrderNo)` builds a lookup by key (module 03).
- `dictionary.TryGetValue(key, out var value)` and `dictionary.ContainsKey(key)`.
- Subtracting two `DateTimeOffset` values gives a `TimeSpan`: `now - order.ChangedAt`.
- `continue` skips the rest of the loop body for this item.
- `fixes.OrderBy(fix => fix.OrderNo, StringComparer.Ordinal)` sorts by plain character order, the same on every machine.

**A plan in plain words**

1. Build a dictionary by order number for each side.
2. For each ERP order: if it changed less than `grace` ago, skip it.
3. Not in the MES: `CreateInMes`. In the MES with a lower version: `UpdateMes`. With a higher version: `Investigate`. Same version: nothing.
4. For each MES order that the ERP does not have: `Investigate`.
5. Return the fixes sorted by order number.

<details>
<summary>Hint 1</summary>

`if (now - owner.ChangedAt < grace) continue;`

</details>

<details>
<summary>Hint 2</summary>

```csharp
if (!mesByNo.TryGetValue(owner.OrderNo, out var copy)) { ... CreateInMes ... }
else if (owner.Version > copy.Version) { ... UpdateMes ... }
else if (owner.Version < copy.Version) { ... Investigate ... }
```

</details>

**Common mistakes**

- A nested loop ("for each ERP order, search the MES list"). With 50,000 orders on each side that is 2.5 billion comparisons. Two dictionaries make it two passes.
- No grace period. The job then "repairs" orders whose message is simply still on its way, creates duplicates, and trains everyone to ignore its report.
- Automatically deleting what only the MES knows. A missing order on the owner's side may be the *owner's* problem (a restored backup). Deleting production data on a guess is how reconciliation jobs get switched off.
- Comparing every field in place of a version. It works, but it is slow, and it reports formatting differences as conflicts. A version number (or a `rowversion` / changed-at column) on the owner's side makes the comparison cheap and exact.
- Sorting with the default, culture-dependent comparer. The report's order then depends on the server's language settings.

**Check it:** `make test M=25 EX=6` &nbsp;·&nbsp; Windows: `.\course test 25 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

---

## Things a senior would point out

- **The outbox turns a distributed problem into a local one.** That is its whole value. Your
  request path depends only on your own database; the broker can be down for an hour and no
  order is lost or refused. The price is latency (the polling interval) and a table to look after.
- **Distributed transactions exist and you should mostly avoid them.** .NET Framework with MSMQ
  and SQL Server can put a queue operation and a database write in one `TransactionScope`
  through MSDTC. It works on a single domain, is slow, hard to operate through firewalls, and is
  not available with cloud brokers. The outbox gets the same result with ordinary parts.
- **Design the messages before the code.** Events should state facts with identities and
  versions ("order PO-1001 is at version 7, status Released"), never deltas. Put the id, type,
  time, and a schema version in every message. You will be reading these in a dead-letter queue
  at some point; make them readable.
- **A dead-letter queue without an alarm is a data-loss mechanism with extra steps.** Alert on
  its length, give operations a way to inspect and **replay** messages after a fix, and decide
  who owns that task.
- **Tell users the truth about "soon".** After a save, a screen that reads from a lagging copy
  can show the old value and look broken. Common answers: show the user's own change from the
  response ("read your writes"), show "updating…" until the event arrives, or display "as of
  10:42:07" on data that is a copy.
- **Ordering is expensive, so need it rarely.** Strict order means one consumer per ordered
  stream. Prefer messages that can be applied in any order (versions, absolute values from
  module 24), and reserve ordered processing for the few streams that need it, partitioned by
  key (per order, per machine).
- **Sagas need a home.** The in-memory saga of exercise 5 shows the logic. A real one must
  survive a restart between steps, time out a step that never answers, and be visible to
  support. That is a persisted state machine, which is module 26.
- **Reconciliation is not an admission of failure.** Banks do it every night with systems far
  more reliable than yours. Run it from the first release, keep its report boring, and treat
  every difference it finds as a bug report against the real-time path.
- **In a plant, the network boundary shapes the design.** The MES often cannot be called from
  the office network, and the cloud cannot call in at all. A queue that both sides reach
  outbound, or a table that one side polls, is the usual bridge, and it makes
  store-and-forward (module 28) natural: when the link is down, messages wait.

**Where next:** module 26 gives long-running, multi-step work a memory: state machines, and
workflows that survive a crash, built in plain .NET on SQL Server.
