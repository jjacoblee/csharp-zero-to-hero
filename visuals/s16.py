from lib import *


class S16E1(Sol):
    title = "16 · Solution 1 · HitCounter"
    goal = "Two threads call Increment() at the same moment"
    module, anchor = "16", "class HitCounter"
    steps = [
        ("private long _value", "One shared number, touched by many threads.", "_value = 5"),
        ("Interlocked.Increment", "A plain _value++ is THREE steps: read, add, write. Two threads can both read 5 and both write 6.", "_value++ :  5 -> 6   (one hit lost)"),
        ("Interlocked.Increment", "Interlocked.Increment does all three as ONE indivisible processor instruction.", "thread A: 5 -> 6\nthread B: 6 -> 7"),
        ("Interlocked.Add", "Add is the same idea for any amount.", "Add(10): 7 -> 17"),
        ("Interlocked.Read", "Even READING a 64-bit number is not atomic on a 32-bit processor. Interlocked.Read makes it safe everywhere.", "Value = 17"),
    ]
    why = [
        "For a single number, `Interlocked` is the lightest correct tool: no lock object, no waiting, no chance of deadlock.",
        "It only protects **one** operation on **one** variable. As soon as two values must change together (exercise 2), you need a lock.",
        "`volatile` is not enough here: it makes reads fresh but does not make `++` atomic.",
    ]


class S16E2a(Sol):
    title = "16 · Solution 2 · BankAccount: one account"
    goal = "Traced with balance = 100 and two threads withdrawing 80"
    module, anchor = "16", "class BankAccount("
    rows = (0, 27)
    steps = [
        ("Lock _gate", "One private lock object per account. Only one thread at a time can be inside lock (_gate).", "balance = 100"),
        ("get { lock (_gate) return _balance; }", "Even reading takes the lock: decimal is 16 bytes and could be read half-written.", ""),
        ("lock (_gate) _balance += amount", "Deposit: validate outside, change inside.", ""),
        ("lock (_gate)@3", "TryWithdraw: thread A enters. Thread B arrives and must wait at the door.", "A: inside\nB: waiting"),
        ("if (_balance < amount)", "A checks and withdraws. The check and the change form ONE unit.", "A: 100 >= 80, balance = 20"),
        ("if (_balance < amount)", "Now B gets in, and sees the new balance.", "B: 20 < 80  -> false\nbalance = 20"),
    ]
    why = [
        "The bug a lock prevents is *check-then-act*: both threads see 100, both decide \"enough\", both subtract, and the balance is −60. The rule \"never negative\" holds only if check and change cannot be interleaved.",
        "The lock object is private. Locking on `this` or on a public object lets outside code take the same lock and cause deadlocks.",
        "`System.Threading.Lock` (.NET 9+) is the dedicated lock type; older code locks on a plain `object`.",
    ]


class S16E2b(Sol):
    title = "16 · Solution 2 · BankAccount.Transfer: two locks"
    goal = "Traced with Transfer(A→B) and Transfer(B→A) running at the same time"
    module, anchor = "16", "static bool Transfer("
    steps = [
        ("ReferenceEquals", "Same account on both sides: nothing to move, and locking it twice is pointless.", "from != to"),
        ("from.Id < to.Id", "The key line. Decide the lock ORDER by account id, not by direction of the transfer.", "A.Id = 1, B.Id = 2\nfirst = A, second = B  (for BOTH transfers)"),
        ("lock (first._gate)", "Both threads try A first. One gets it, the other waits. Nobody holds B while waiting for A.", "thread 1: holds A\nthread 2: waits for A"),
        ("lock (second._gate)", "The winner takes B as well.", "thread 1: holds A and B"),
        ("if (from._balance < amount)", "Inside both locks the two balances can be checked and changed as one unit.", "A: 100 -> 70\nB: 50 -> 80"),
        ("return true", "Leaving the blocks releases B, then A. Now thread 2 proceeds.", "thread 2: holds A ..."),
    ]
    why = [
        "If each transfer locked `from` then `to`, thread 1 would hold A and want B while thread 2 holds B and wants A. Both wait forever: a **deadlock**. A single global order makes that cycle impossible.",
        "The total of both balances is the same before and after, and no other thread can ever observe the money \"in flight\".",
        "Never do slow work, and never `await`, while holding a lock.",
    ]


class S16E3(Sol):
    title = "16 · Solution 3 · AsyncCache"
    goal = 'Traced with 50 callers asking for key "user:7" at the same moment'
    module, anchor = "16", "class AsyncCache<TKey, TValue>"
    steps = [
        ("Lazy<Task<TValue>>", "The dictionary does not store values. It stores a LAZY TASK: a promise that is started at most once.", "_entries = { }"),
        ("_entries.GetOrAdd", "All 50 callers call GetOrAdd. Several Lazy objects may be created, but only ONE is stored and all get that one.", '_entries = { "user:7": Lazy }'),
        ("await entry.Value", "The first .Value starts the factory. The other 49 get the SAME task.", "factory calls: 1\n50 callers awaiting one task"),
        ("await entry.Value", "The load finishes; everyone receives the same result. Later callers get it instantly.", "factory calls: 1\nvalue = Ada"),
        ("TryRemove", "If the load FAILED, remove the entry so that the next caller tries again...", "(on failure) entry removed"),
        ("throw;", "...and let the waiting callers see the exception.", "(on failure) exception to callers"),
    ]
    why = [
        "`ConcurrentDictionary.GetOrAdd` may run its value factory more than once under contention. Wrapping in `Lazy` makes those extra objects harmless: creating a `Lazy` does nothing, and only the stored one is ever started.",
        "Caching the **task** rather than the value is what lets concurrent callers share one load in flight. This prevents a *cache stampede* when a popular key expires.",
        "Removing only if the entry is still the same one avoids deleting a newer, healthy entry created by a retry.",
    ]


class S16E4(Sol):
    title = "16 · Solution 4 · AsyncLock"
    goal = "Traced with two async callers"
    module, anchor = "16", "class AsyncLock"
    steps = [
        ("new(1, 1)", "A semaphore with ONE permit behaves like a lock, and unlike 'lock' it can be awaited.", "permits = 1"),
        ("await _semaphore.WaitAsync", "Caller A takes the permit.", "permits = 0\nA: inside"),
        ("return new Releaser", "A receives a small disposable object. Disposing it gives the permit back.", "A holds a Releaser"),
        ("await _semaphore.WaitAsync", "Caller B waits, WITHOUT blocking a thread: its method is simply paused.", "B: awaiting (no thread used)"),
        ("Interlocked.Exchange", "A's 'using' block ends: Dispose runs. Exchange sets the flag to 1 and tells whether it was 0 before.", "_released: 0 -> 1\nRelease()  permits = 1"),
        ("await _semaphore.WaitAsync", "B continues.", "permits = 0\nB: inside"),
        ("Interlocked.Exchange", "A second Dispose finds the flag already 1 and does nothing.", "double Dispose: ignored"),
    ]
    why = [
        "The `lock` statement cannot contain `await`: a lock belongs to a thread, and after an await the method may continue on a different one.",
        "Returning an `IDisposable` lets callers write `using (await asyncLock.AcquireAsync())`, so the permit is released even when an exception is thrown.",
        "Guarding `Dispose` against a second call matters: releasing twice would create a second permit and let two callers in at once.",
    ]


class S16E5a(Sol):
    title = "16 · Solution 5 · ProcessAsync: the producing half"
    goal = "Traced with workers = 3"
    module, anchor = "16", "ProcessAsync<TIn, TOut>("
    rows = (0, 27)
    steps = [
        ("IAsyncEnumerable<TOut>", "Input is a stream, output is a stream: results are handed out as they become ready.", ""),
        ("CreateLinkedTokenSource", "A cancellation source of our own, linked to the caller's token. It lets US stop the workers too.", "cts: linked to ct"),
        ("Channel.CreateBounded", "A small bounded channel between the workers and the consumer.", "results: capacity 3"),
        ("Task.Run", "The 'pump' runs in the background while this method goes on to read results.", "pump started"),
        ("Parallel.ForEachAsync", "ForEachAsync pulls items from the source and runs up to 3 transforms at once.", "in flight: 3 of 3"),
        ("await transform", "Each worker transforms an item...", ""),
        ("WriteAsync", "...and writes the result. If the consumer is slow the channel is full and the worker WAITS: backpressure.", "results = [r2, r1, r3]  (full)"),
        ("results.Writer.Complete()", "Source exhausted: complete the channel, so the reader's loop ends.", "channel completed"),
        ("Complete(ex)", "A failure is passed THROUGH the channel: the reader's next read throws it.", "(on failure) completed with error"),
    ]
    why = [
        "`Parallel.ForEachAsync` gives bounded concurrency for async work in one call: no manual task list, no semaphore.",
        "The bounded channel stops fast workers from piling up results in memory when the consumer is slow.",
        "Results arrive in completion order, not input order. That is the price of streaming; keeping order would mean holding finished results back.",
    ]


class S16E5b(Sol):
    title = "16 · Solution 5 · ProcessAsync: the consuming half"
    goal = "What the caller's  await foreach  sees"
    module, anchor = "16", "ProcessAsync<TIn, TOut>("
    rows = (29, 41)
    steps = [
        ("await foreach", "Read results from the channel as they arrive...", "r2"),
        ("yield return", "...and hand each one to the caller immediately. The method pauses here until the caller asks for more.", "caller received r2, r1"),
        ("finally", "The finally block runs when all results are done, when a transform failed, AND when the caller stops early.", "caller did 'break'"),
        ("cts.Cancel()", "Cancel our own token: workers still running are told to stop.", "workers cancelled"),
        ("await pump", "Wait for the pump to finish, so no work is left running in the background.", "pump finished\nnothing left behind"),
    ]
    why = [
        "An async iterator's `finally` is the one place guaranteed to run however the consumer leaves the loop. Without it, an early `break` would leave three workers running with nobody listening.",
        "`await pump` cannot throw, because the pump reports every failure through the channel. That keeps the error path single and predictable.",
        "`[EnumeratorCancellation]` connects a token passed via `WithCancellation(...)` to the `ct` parameter.",
    ]
