from lib import *


class S25E1(Sol):
    title = "25 · Solution 1 · OrderService.PlaceOrder"
    goal = 'Traced with order PO-1001 (5 valves). Then with a commit that fails'
    module, anchor = "25", "public void PlaceOrder(Order order)"
    steps = [
        ("order == null", "Refuse nonsense before a transaction is even opened.", "order = PO-1001: fine"),
        ("using (var tx = _db.Begin())", "Start a transaction. From here on, nothing is visible to anyone else until Commit.", "Orders: 0 rows\nOutbox: 0 rows"),
        ("tx.AddOrder(order)", "The order is pending inside the transaction.", "pending: order PO-1001"),
        ("tx.AddToOutbox", "The message is pending in the SAME transaction. Its id is built from the order number.", "pending: message\n order-placed:PO-1001"),
        ("tx.Commit()", "Both become visible at the same instant.", "Orders: 1 row\nOutbox: 1 row (not sent)"),
        ("tx.Commit()", "Second run: the commit throws. The 'using' disposes the transaction; both pending changes are discarded.", "Orders: 0 rows\nOutbox: 0 rows"),
    ]
    why = [
        "There is no broker in this class, by design. The request that places an order depends on one thing only: its own database. The broker can be down all morning and orders are still accepted.",
        "One transaction means one outcome. There is no line in this method at which a crash leaves an order without a message, or a message without an order.",
        "The message id `order-placed:PO-1001` is derived from business data. Whoever receives it twice can recognise the repeat. A random GUID could not be recognised if this method itself were retried.",
        "The exception from `Commit` is not caught. The caller must learn that the order was not placed, and can simply try again.",
        "With EF Core or EF6 the same thing is `db.Orders.Add(order); db.Outbox.Add(message); db.SaveChanges();`: one `SaveChanges`, one transaction.",
    ]


class S25E2(Sol):
    title = "25 · Solution 2 · OutboxRelay.DispatchPending"
    goal = "Traced with four waiting rows m1 to m4, while the broker goes down at m3"
    module, anchor = "25", "public int DispatchPending(int batchSize)"
    steps = [
        ("var sent = 0", "Count what this run manages to send.", "sent = 0"),
        ("_db.ReadUnsent(batchSize)", "The waiting rows, oldest first, at most one batch.", "m1, m2, m3, m4"),
        ("_broker.Publish(row.Message)", "Step one for a row: hand its message to the broker.", "m1 published"),
        (("using (var tx", "tx.Commit()"), "Step two: mark exactly this row as sent, in a small transaction of its own.", "m1: sent"),
        ("sent++", "", "sent = 1, then 2 after m2"),
        ("_broker.Publish(row.Message)", "Third row: the broker is down. Publish throws.", "m3: BrokerUnavailableException"),
        ("break", "Stop the loop at once. m3 and m4 stay 'waiting', in their order.", "m3, m4: still waiting"),
        ("return sent", "Report what was achieved. The next run starts with m3.", "returns 2"),
    ]
    why = [
        "Publish first, mark second. If the process dies between the two, the row is still 'waiting' and the message is published again on the next run: a duplicate. The other order (mark, then publish) would lose the message silently, and nothing could ever detect that.",
        "`break`, not `continue`. Skipping the failed message and sending the later ones would let 'order released' overtake 'order created'.",
        "Only `BrokerUnavailableException` is caught. If marking the row fails, the exception leaves the method: whoever hosts the job logs it and calls again later.",
        "One transaction per row keeps the damage of a crash to a single duplicate. Marking the whole batch at the end would resend the whole batch.",
        "The batch size bounds how long one run takes and how much memory it uses, however large the backlog after an outage.",
        "This method gives **at-least-once** delivery. Exactly-once *processing* is the receiver's half of the job (exercise 3).",
    ]


class S25E3(Sol):
    title = "25 · Solution 3 · InboxConsumer.Handle"
    goal = 'Traced with message m1 ("5 valves used"), delivered twice'
    module, anchor = "25", "public bool Handle(Message message"
    steps = [
        ("using (var tx = _db.Begin())", "One transaction for everything this message causes.", "Inbox: empty\nvalves: 0"),
        ("tx.TryAddToInbox(message.Id)", "Record the id. True means: never seen before.", "m1: true"),
        ("effect(tx)", "Run the caller's effect with the SAME transaction.", "pending: valves -5"),
        ("tx.Commit()", "The inbox entry and the stock change are stored together.", "Inbox: m1\nvalves: -5"),
        ("return true", "", "handled"),
        ("tx.TryAddToInbox(message.Id)", "Second delivery of m1: the id is already there.", "m1: false"),
        ("return false", "Leave without Commit. Nothing changes, and the effect was not even called.", "valves: -5"),
    ]
    why = [
        "The inbox entry and the effect share one transaction. Either both are stored or neither is. That is the only arrangement with no crash point that loses or doubles the work.",
        "There is no `catch`. If the effect throws, the `using` disposes the transaction without a commit and the inbox entry vanishes with everything else. The redelivered message then gets a genuine second attempt.",
        "`TryAddToInbox` is the duplicate check, and it is an insert, not a read. In SQL Server it is `INSERT INTO Inbox (MessageId)` against a primary key; two simultaneous deliveries cannot both succeed.",
        "The effect is passed in as `Action<Transaction>`. The consumer owns the once-only mechanics; the business code only says what should happen and never sees message ids.",
        "The inbox only needs to remember ids for as long as a duplicate can still arrive, typically days. A clean-up job deletes older rows.",
    ]


class S25E4(Sol):
    title = "25 · Solution 4 · MessagePump.ProcessOne"
    goal = "Traced with maxDeliveries 3 and a message whose handler times out every time"
    module, anchor = "25", "public bool ProcessOne()"
    steps = [
        ("_queue.Receive()", "Take the next message. It is now reserved for us.", "m1, delivery 1"),
        ("delivery == null", "An empty queue is reported to the caller, which then waits a moment.", "not null"),
        ("_handler(delivery.Message)", "Do the work.", "throws TimeoutException"),
        ("catch (InvalidMessageException", "Not an invalid message, so this block is skipped.", ""),
        ("catch (Exception error)", "Every other failure arrives here.", '"printer did not answer"'),
        ("delivery.DeliveryCount >= _maxDeliveries", "Has it used up its deliveries?", "1 >= 3: no"),
        ("_queue.Abandon(delivery)", "Give it back. It will be delivered again with a higher count.", "m1 back in the queue\nas delivery 2"),
        ("delivery.DeliveryCount >= _maxDeliveries", "Two calls later the same message arrives for the third time, and fails again.", "3 >= 3: yes"),
        ("_queue.DeadLetter(delivery,", "Set it aside, with the reason. The queue is free for other messages.", '"gave up after 3 deliveries:\n printer did not answer"'),
        ("return true", "A message was processed, whatever became of it.", ""),
    ]
    why = [
        "`Complete` is inside the `try`, after the handler. The message is removed only when the work is done. If the process dies during the work, the broker's lock expires and the message is delivered again.",
        "Two kinds of failure, two answers. 'Might work later' is abandoned and retried, a bounded number of times. 'Can never work' (`InvalidMessageException`) goes to the dead-letter queue immediately.",
        "The specific `catch` comes first. C# tries them top to bottom, and `Exception` would match everything.",
        "No exception leaves this method. A pump that dies on the first bad message stops the whole service; one that sets it aside keeps the plant running.",
        "The reason on the dead letter is for the person who opens that queue days later. Azure Service Bus has `DeadLetterReason` and `DeadLetterErrorDescription` for exactly this; with RabbitMQ you add headers.",
        "Real brokers count deliveries for you (`DeliveryCount` in Service Bus, `x-delivery-count` on RabbitMQ quorum queues) and can dead-letter automatically at a limit. The decision logic is the same.",
    ]


class S25E5(Sol):
    title = "25 · Solution 5 · Saga.RunAsync"
    goal = "Traced with: reserve material, book machine, confirm to ERP (which fails)"
    module, anchor = "25", "public static async Task<SagaResult> RunAsync"
    steps = [
        ("new Stack<ISagaStep>()", "A stack remembers completed steps so that the newest comes out first.", "completed: (empty)"),
        ("await step.ExecuteAsync()", "Run the first step.", "reserve material: done"),
        ("completed.Push(step)", "Only AFTER it succeeded is it remembered.", "completed:\n reserve material"),
        ("await step.ExecuteAsync()", "Second step works too. The third one throws.", "completed:\n book machine\n reserve material"),
        ("catch (Exception error)", "The failing step is 'step'. It was never pushed, so it will not be compensated.", "failed: confirm to ERP"),
        ("completed.Pop()", "Take the newest completed step.", "book machine"),
        ("await done.CompensateAsync()", "Undo it, and note that it was undone.", "compensated:\n book machine"),
        ("completed.Pop()", "Then the one before it.", "compensated:\n book machine\n reserve material"),
        ("failures.Add(done.Name)", "Had an undo thrown, its name would be recorded here and the loop would carry on.", "failures: (none)"),
        ("return new SagaResult(false", "Report: what failed, why, what was undone, what could not be undone.", "Succeeded = false"),
    ]
    why = [
        "`Push` comes after the `await`. A step that throws is never on the stack, which is exactly the rule 'compensate what completed'.",
        "A `Stack` gives reverse order for free. Undoing in the original order would release the material while the machine booking that depends on it still exists.",
        "Each compensation has its own `try`. One failed undo must not prevent the others, and it must not get lost: its name goes into the result so that someone can be alerted.",
        "The method returns a result and does not throw for a failed saga. A failed step is an expected business outcome here, and the caller needs all four pieces of information.",
        "What this version cannot do: survive a restart. If the process dies after step two, nothing remembers that two steps need undoing. A production saga stores its progress in a table after every step. That is module 26.",
        "Compensations must be idempotent and harmless when there is nothing to undo. After a timeout you do not know whether the step happened, and you may run its compensation anyway.",
    ]


class S25E6(Sol):
    title = "25 · Solution 6 · Reconciler.Plan"
    goal = "Traced with ERP: PO-1 v3, PO-2 v1, PO-7 v2 (3 minutes old) and MES: PO-1 v2, PO-9 v1"
    module, anchor = "25", "public static List<Fix> Plan"
    steps = [
        (("var erpByNo", "var mesByNo"), "Two lookups by order number. Finding an order is now one step, however many there are.", "erp: PO-1, PO-2, PO-7\nmes: PO-1, PO-9"),
        ("now - owner.ChangedAt < grace", "Changed only minutes ago? Then its message may still be travelling. Skip it.", "PO-7: 3 min < 10 min\nskipped"),
        ("!mesByNo.TryGetValue", "PO-2: the MES does not have it at all.", "CreateInMes PO-2"),
        ("owner.Version > copy.Version", "PO-1: both have it, the owner is ahead.", "v3 > v2\nUpdateMes PO-1"),
        ("owner.Version < copy.Version", "A copy ahead of its owner would be flagged for a person.", "not the case here"),
        ("!erpByNo.ContainsKey", "Second pass, from the MES side: anything the owner does not know?", "Investigate PO-9"),
        ("OrderBy(fix => fix.OrderNo", "Sort the result so that the report is the same on every run and every machine.", "UpdateMes PO-1\nCreateInMes PO-2\nInvestigate PO-9"),
    ]
    why = [
        "Two dictionaries and two passes: the work grows in step with the number of orders. A nested loop would grow with the square of it and is the classic reason a nightly job runs into the morning shift.",
        "The grace period separates 'not yet' from 'never'. Without it the job reports and 're-sends' changes that are simply in flight, creating duplicates and noise until people stop reading the report.",
        "Only differences that are certain are repaired automatically. A copy that is ahead of its owner, or an order the owner does not know, means something unexpected happened. Guessing there destroys data.",
        "Versions are compared, not contents. The owner increments the version with every change, so one number answers 'who is behind?' without comparing twenty fields.",
        "`StringComparer.Ordinal` sorts by character code. The default comparer depends on the server's culture, and a report whose order changes between servers is hard to diff.",
        "The method only *plans*. It returns a list and changes nothing, which makes it trivially testable and lets operations review the plan before anything is applied.",
    ]
