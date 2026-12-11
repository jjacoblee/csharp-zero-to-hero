# Solutions explained · 25 · Messaging and eventual consistency

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### OrderService.PlaceOrder

*Traced with order PO-1001 (5 valves). Then with a commit that fails*

![Line-by-line walkthrough of OrderService.PlaceOrder](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
public void PlaceOrder(Order order)
{
    if (order == null) throw new ArgumentNullException(nameof(order));

    using (var tx = _db.Begin())
    {
        tx.AddOrder(order);
        tx.AddToOutbox(new Message("order-placed:" + order.OrderNo, "order.placed", order.OrderNo));
        tx.Commit();
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Refuse nonsense before a transaction is even opened. | `order = PO-1001: fine` |
| 5 | Start a transaction. From here on, nothing is visible to anyone else until Commit. | `Orders: 0 rows`<br>`Outbox: 0 rows` |
| 7 | The order is pending inside the transaction. | `pending: order PO-1001` |
| 8 | The message is pending in the SAME transaction. Its id is built from the order number. | `pending: message`<br>` order-placed:PO-1001` |
| 9 | Both become visible at the same instant. | `Orders: 1 row`<br>`Outbox: 1 row (not sent)` |
| 9 | Second run: the commit throws. The 'using' disposes the transaction; both pending changes are discarded. | `Orders: 0 rows`<br>`Outbox: 0 rows` |

**Why it is written this way**

- There is no broker in this class, by design. The request that places an order depends on one thing only: its own database. The broker can be down all morning and orders are still accepted.
- One transaction means one outcome. There is no line in this method at which a crash leaves an order without a message, or a message without an order.
- The message id `order-placed:PO-1001` is derived from business data. Whoever receives it twice can recognise the repeat. A random GUID could not be recognised if this method itself were retried.
- The exception from `Commit` is not caught. The caller must learn that the order was not placed, and can simply try again.
- With EF Core or EF6 the same thing is `db.Orders.Add(order); db.Outbox.Add(message); db.SaveChanges();`: one `SaveChanges`, one transaction.

## Exercise 2

### OutboxRelay.DispatchPending

*Traced with four waiting rows m1 to m4, while the broker goes down at m3*

![Line-by-line walkthrough of OutboxRelay.DispatchPending](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public int DispatchPending(int batchSize)
{
    var sent = 0;

    foreach (var row in _db.ReadUnsent(batchSize))
    {
        try
        {
            _broker.Publish(row.Message);
        }
        catch (BrokerUnavailableException)
        {
            break;
        }

        using (var tx = _db.Begin())
        {
            tx.MarkSent(row.Sequence);
            tx.Commit();
        }

        sent++;
    }

    return sent;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Count what this run manages to send. | `sent = 0` |
| 5 | The waiting rows, oldest first, at most one batch. | `m1, m2, m3, m4` |
| 9 | Step one for a row: hand its message to the broker. | `m1 published` |
| 16–19 | Step two: mark exactly this row as sent, in a small transaction of its own. | `m1: sent` |
| 22 |  | `sent = 1, then 2 after m2` |
| 9 | Third row: the broker is down. Publish throws. | `m3: BrokerUnavailableException` |
| 13 | Stop the loop at once. m3 and m4 stay 'waiting', in their order. | `m3, m4: still waiting` |
| 25 | Report what was achieved. The next run starts with m3. | `returns 2` |

**Why it is written this way**

- Publish first, mark second. If the process dies between the two, the row is still 'waiting' and the message is published again on the next run: a duplicate. The other order (mark, then publish) would lose the message silently, and nothing could ever detect that.
- `break`, not `continue`. Skipping the failed message and sending the later ones would let 'order released' overtake 'order created'.
- Only `BrokerUnavailableException` is caught. If marking the row fails, the exception leaves the method: whoever hosts the job logs it and calls again later.
- One transaction per row keeps the damage of a crash to a single duplicate. Marking the whole batch at the end would resend the whole batch.
- The batch size bounds how long one run takes and how much memory it uses, however large the backlog after an outage.
- This method gives **at-least-once** delivery. Exactly-once *processing* is the receiver's half of the job (exercise 3).

## Exercise 3

### InboxConsumer.Handle

*Traced with message m1 ("5 valves used"), delivered twice*

![Line-by-line walkthrough of InboxConsumer.Handle](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public bool Handle(Message message, Action<FakeDatabase.Transaction> effect)
{
    using (var tx = _db.Begin())
    {
        if (!tx.TryAddToInbox(message.Id)) return false;

        effect(tx);
        tx.Commit();
        return true;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | One transaction for everything this message causes. | `Inbox: empty`<br>`valves: 0` |
| 5 | Record the id. True means: never seen before. | `m1: true` |
| 7 | Run the caller's effect with the SAME transaction. | `pending: valves -5` |
| 8 | The inbox entry and the stock change are stored together. | `Inbox: m1`<br>`valves: -5` |
| 9 |  | `handled` |
| 5 | Second delivery of m1: the id is already there. | `m1: false` |
| 5 | Leave without Commit. Nothing changes, and the effect was not even called. | `valves: -5` |

**Why it is written this way**

- The inbox entry and the effect share one transaction. Either both are stored or neither is. That is the only arrangement with no crash point that loses or doubles the work.
- There is no `catch`. If the effect throws, the `using` disposes the transaction without a commit and the inbox entry vanishes with everything else. The redelivered message then gets a genuine second attempt.
- `TryAddToInbox` is the duplicate check, and it is an insert, not a read. In SQL Server it is `INSERT INTO Inbox (MessageId)` against a primary key; two simultaneous deliveries cannot both succeed.
- The effect is passed in as `Action<Transaction>`. The consumer owns the once-only mechanics; the business code only says what should happen and never sees message ids.
- The inbox only needs to remember ids for as long as a duplicate can still arrive, typically days. A clean-up job deletes older rows.

## Exercise 4

### MessagePump.ProcessOne

*Traced with maxDeliveries 3 and a message whose handler times out every time*

![Line-by-line walkthrough of MessagePump.ProcessOne](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public bool ProcessOne()
{
    var delivery = _queue.Receive();
    if (delivery == null) return false;

    try
    {
        _handler(delivery.Message);
        _queue.Complete(delivery);
    }
    catch (InvalidMessageException error)
    {
        _queue.DeadLetter(delivery, error.Message);
    }
    catch (Exception error)
    {
        if (delivery.DeliveryCount >= _maxDeliveries)
        {
            _queue.DeadLetter(delivery, "gave up after " + delivery.DeliveryCount + " deliveries: " + error.Message);
        }
        else
        {
            _queue.Abandon(delivery);
        }
    }

    return true;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Take the next message. It is now reserved for us. | `m1, delivery 1` |
| 4 | An empty queue is reported to the caller, which then waits a moment. | `not null` |
| 8 | Do the work. | `throws TimeoutException` |
| 11 | Not an invalid message, so this block is skipped. |  |
| 15 | Every other failure arrives here. | `"printer did not answer"` |
| 17 | Has it used up its deliveries? | `1 >= 3: no` |
| 23 | Give it back. It will be delivered again with a higher count. | `m1 back in the queue`<br>`as delivery 2` |
| 17 | Two calls later the same message arrives for the third time, and fails again. | `3 >= 3: yes` |
| 13 | Set it aside, with the reason. The queue is free for other messages. | `"gave up after 3 deliveries:`<br>` printer did not answer"` |
| 27 | A message was processed, whatever became of it. |  |

**Why it is written this way**

- `Complete` is inside the `try`, after the handler. The message is removed only when the work is done. If the process dies during the work, the broker's lock expires and the message is delivered again.
- Two kinds of failure, two answers. 'Might work later' is abandoned and retried, a bounded number of times. 'Can never work' (`InvalidMessageException`) goes to the dead-letter queue immediately.
- The specific `catch` comes first. C# tries them top to bottom, and `Exception` would match everything.
- No exception leaves this method. A pump that dies on the first bad message stops the whole service; one that sets it aside keeps the plant running.
- The reason on the dead letter is for the person who opens that queue days later. Azure Service Bus has `DeadLetterReason` and `DeadLetterErrorDescription` for exactly this; with RabbitMQ you add headers.
- Real brokers count deliveries for you (`DeliveryCount` in Service Bus, `x-delivery-count` on RabbitMQ quorum queues) and can dead-letter automatically at a limit. The decision logic is the same.

## Exercise 5

### Saga.RunAsync

*Traced with: reserve material, book machine, confirm to ERP (which fails)*

![Line-by-line walkthrough of Saga.RunAsync](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public static async Task<SagaResult> RunAsync(IReadOnlyList<ISagaStep> steps)
{
    var completed = new Stack<ISagaStep>();

    foreach (var step in steps)
    {
        try
        {
            await step.ExecuteAsync().ConfigureAwait(false);
            completed.Push(step);
        }
        catch (Exception error)
        {
            var compensated = new List<string>();
            var failures = new List<string>();

            while (completed.Count > 0)
            {
                var done = completed.Pop();
                try
                {
                    await done.CompensateAsync().ConfigureAwait(false);
                    compensated.Add(done.Name);
                }
                catch (Exception)
                {
                    failures.Add(done.Name);
                }
            }

            return new SagaResult(false, step.Name, error, compensated, failures);
        }
    }

    return new SagaResult(true, null, null, new List<string>(), new List<string>());
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | A stack remembers completed steps so that the newest comes out first. | `completed: (empty)` |
| 9 | Run the first step. | `reserve material: done` |
| 10 | Only AFTER it succeeded is it remembered. | `completed:`<br>` reserve material` |
| 9 | Second step works too. The third one throws. | `completed:`<br>` book machine`<br>` reserve material` |
| 12 | The failing step is 'step'. It was never pushed, so it will not be compensated. | `failed: confirm to ERP` |
| 19 | Take the newest completed step. | `book machine` |
| 22 | Undo it, and note that it was undone. | `compensated:`<br>` book machine` |
| 19 | Then the one before it. | `compensated:`<br>` book machine`<br>` reserve material` |
| 27 | Had an undo thrown, its name would be recorded here and the loop would carry on. | `failures: (none)` |
| 31 | Report: what failed, why, what was undone, what could not be undone. | `Succeeded = false` |

**Why it is written this way**

- `Push` comes after the `await`. A step that throws is never on the stack, which is exactly the rule 'compensate what completed'.
- A `Stack` gives reverse order for free. Undoing in the original order would release the material while the machine booking that depends on it still exists.
- Each compensation has its own `try`. One failed undo must not prevent the others, and it must not get lost: its name goes into the result so that someone can be alerted.
- The method returns a result and does not throw for a failed saga. A failed step is an expected business outcome here, and the caller needs all four pieces of information.
- What this version cannot do: survive a restart. If the process dies after step two, nothing remembers that two steps need undoing. A production saga stores its progress in a table after every step. That is module 26.
- Compensations must be idempotent and harmless when there is nothing to undo. After a timeout you do not know whether the step happened, and you may run its compensation anyway.

## Exercise 6

### Reconciler.Plan

*Traced with ERP: PO-1 v3, PO-2 v1, PO-7 v2 (3 minutes old) and MES: PO-1 v2, PO-9 v1*

![Line-by-line walkthrough of Reconciler.Plan](../media/sol6.gif)

<sub>[Open as a video](../media/sol6.mp4) to pause on any step.</sub>

```csharp
public static List<Fix> Plan(IEnumerable<OrderSnapshot> erp, IEnumerable<OrderSnapshot> mes,
    DateTimeOffset now, TimeSpan grace)
{
    var erpByNo = erp.ToDictionary(order => order.OrderNo);
    var mesByNo = mes.ToDictionary(order => order.OrderNo);
    var fixes = new List<Fix>();

    foreach (var owner in erpByNo.Values)
    {
        if (now - owner.ChangedAt < grace) continue;

        if (!mesByNo.TryGetValue(owner.OrderNo, out var copy))
        {
            fixes.Add(new Fix(FixKind.CreateInMes, owner.OrderNo));
        }
        else if (owner.Version > copy.Version)
        {
            fixes.Add(new Fix(FixKind.UpdateMes, owner.OrderNo));
        }
        else if (owner.Version < copy.Version)
        {
            fixes.Add(new Fix(FixKind.Investigate, owner.OrderNo));
        }
    }

    foreach (var copy in mesByNo.Values)
    {
        if (!erpByNo.ContainsKey(copy.OrderNo)) fixes.Add(new Fix(FixKind.Investigate,
            copy.OrderNo));
    }

    return fixes.OrderBy(fix => fix.OrderNo, StringComparer.Ordinal).ToList();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4–5 | Two lookups by order number. Finding an order is now one step, however many there are. | `erp: PO-1, PO-2, PO-7`<br>`mes: PO-1, PO-9` |
| 10 | Changed only minutes ago? Then its message may still be travelling. Skip it. | `PO-7: 3 min < 10 min`<br>`skipped` |
| 12 | PO-2: the MES does not have it at all. | `CreateInMes PO-2` |
| 16 | PO-1: both have it, the owner is ahead. | `v3 > v2`<br>`UpdateMes PO-1` |
| 20 | A copy ahead of its owner would be flagged for a person. | `not the case here` |
| 28 | Second pass, from the MES side: anything the owner does not know? | `Investigate PO-9` |
| 32 | Sort the result so that the report is the same on every run and every machine. | `UpdateMes PO-1`<br>`CreateInMes PO-2`<br>`Investigate PO-9` |

**Why it is written this way**

- Two dictionaries and two passes: the work grows in step with the number of orders. A nested loop would grow with the square of it and is the classic reason a nightly job runs into the morning shift.
- The grace period separates 'not yet' from 'never'. Without it the job reports and 're-sends' changes that are simply in flight, creating duplicates and noise until people stop reading the report.
- Only differences that are certain are repaired automatically. A copy that is ahead of its owner, or an order the owner does not know, means something unexpected happened. Guessing there destroys data.
- Versions are compared, not contents. The owner increments the version with every change, so one number answers 'who is behind?' without comparing twenty fields.
- `StringComparer.Ordinal` sorts by character code. The default comparer depends on the server's culture, and a report whose order changes between servers is hard to diff.
- The method only *plans*. It returns a list and changes nothing, which makes it trivially testable and lets operations review the plan before anything is applied.
