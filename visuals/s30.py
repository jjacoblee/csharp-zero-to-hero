from lib import *


class S30E1a(Sol):
    title = "30 · Solution 1a · DeviceOwner.Ask"
    goal = "Traced with the HMI thread asking for 'write 80 to register 50' while the owner is busy"
    module, anchor = "30", "private Task<ushort> Ask"
    steps = [
        ("new TaskCompletionSource<ushort>", "Make a promise of an answer. Nobody has the answer yet.", "answer: pending"),
        ("var request = new Request", "Pack what to do with the device, and where the answer goes.", "Action = write 50 := 80"),
        ("if (!_mailbox.Post(request))", "Drop it in the owner's mailbox. That is all the HMI thread does.", "posted: true\nqueue: 3 requests"),
        ("return answer.Task;", "Hand back the task. The HMI awaits it; its thread is free meanwhile.", "HMI: await ..."),
        ("answer.SetException(new ObjectDisposedException", "The other path: the owner has stopped, so Post said no. Fail at once.", "posted: false"),
    ]
    why = [
        "`Ask` never touches the device. It runs on the caller's thread (the HMI, the poller, a web request), and the whole design depends on only the owner's loop calling `_device`.",
        "`TaskCompletionSource` is the C# version of creating a `Promise` and keeping its `resolve` and `reject` for later. The owner will complete it from its own loop.",
        "`RunContinuationsAsynchronously`: when the owner calls `TrySetResult`, the caller's code after its `await` is scheduled elsewhere instead of running inside the owner's loop. Without it, a slow caller would hold up the device for everyone.",
        "A closed mailbox is reported as `ObjectDisposedException`, the usual .NET way of saying 'this object has been shut down'. The caller gets an immediate, clear failure instead of a task that never completes.",
    ]


class S30E1b(Sol):
    title = "30 · Solution 1b · DeviceOwner.RunAsync"
    goal = "Traced over three requests (a read, a read of a broken register, a write), then a stop"
    module, anchor, file = "30", "public async Task RunAsync", "DeviceOwner.cs"
    steps = [
        ("request = await _mailbox.TakeAsync(stop)", "Wait for the next request. Nothing to do: the loop sleeps here, using no thread.", "request 1: read 40001"),
        ("var result = await request.Action(_device, stop)", "Carry it out. This is the only line in the program that talks to the press.", "device answers 4120"),
        ("request.Answer.TrySetResult(result)", "Fulfil the promise. The poller's await continues, on another thread.", "poller gets 4120"),
        ("request = await _mailbox.TakeAsync(stop)", "Next request: register 13, which the device rejects.", "request 2: read 13"),
        ("catch (Exception error)", "The device threw.", "DeviceException"),
        ("request.Answer.TrySetException(error)", "That caller's await throws. Nobody else is affected, and the loop goes on.", "caller 2 sees the error"),
        ("var result = await request.Action(_device, stop)", "Request 3 runs as if nothing had happened.", "write 50 := 80"),
        ("catch (OperationCanceledException)", "Windows asks the service to stop: the take is cancelled.", "stop requested"),
        ("foreach (var left in _mailbox.Close())", "Close the mailbox. It hands back the requests nobody served.", "1 request left"),
        ("left.Answer.TrySetCanceled()", "Cancel each one, so that no caller waits for ever.", "its caller: cancelled"),
    ]
    why = [
        "One loop, one request at a time: two requests can never be on the wire together, which is the bug this exercise removes. No lock is needed, because nothing is shared: only this loop ever sees `_device`.",
        "Two separate `try` blocks, as in module 29. A cancelled take means 'stop'. An exception from the action belongs to that one request and must never end the loop.",
        "`TrySet...` rather than `Set...`: the `Try` versions do nothing if the task is already complete, so a request can never crash the owner by being answered twice.",
        "The `stop` token is passed into the action too, so a device call that is waiting can give up when the service stops.",
        "On modern .NET the mailbox would be a bounded `Channel<Request>`. The loop stays exactly the same: `await reader.ReadAsync(stop)` instead of `TakeAsync`.",
    ]


class S30E2a(Sol):
    title = "30 · Solution 2a · TagTable.Publish and Current"
    goal = "Traced with the poller publishing scan 812 while a screen reads"
    module, anchor = "30", "public void Publish"
    steps = [
        ("var next = new TagSnapshot(scan, values)", "Build the new snapshot on the side. Its constructor copies the values.", "scan 812: Pressure 4.3, Temp 72.5"),
        ("Volatile.Write(ref _current, next)", "Swap one reference. From now on every reader gets scan 812.", "_current: scan 811 -> scan 812"),
    ]
    why = [
        "The snapshot is complete before anybody can see it. The only shared change is one reference, and writing a reference is a single indivisible step, so a reader gets scan 811 or scan 812, never a mixture.",
        "`Volatile.Write` (and `Volatile.Read` in `Current`) make the new reference visible to readers on other cores at once, and stop the compiler and CPU from reordering the building of the snapshot after the swap.",
        "The snapshot copies the dictionary it is given. The poller may reuse its own dictionary for the next scan without changing what readers see.",
        "There is no lock at all. Fifty screens can read at the same time as the poller writes, and none of them waits.",
    ]


class S30E2b(Sol):
    title = "30 · Solution 2b · TagTable.Set"
    goal = "Traced with the HMI (Setpoint = 80) and the recipe loader (Speed = 140) changing tags at the same moment"
    module, anchor, file = "30", "public void Set", "TagTable.cs"
    steps = [
        ("var before = Volatile.Read(ref _current)", "HMI: take the current snapshot.", "before = v7"),
        ("var after = before.With(tag, value)", "Build a copy with the one change.", "after = v7 + Setpoint 80"),
        ("Interlocked.CompareExchange(ref _current, after, before) == before", "Store it only if the table still holds v7. It does: done.", "_current = v8 (HMI)"),
        ("var before = Volatile.Read(ref _current)", "Recipe thread, which had also read v7, now tries to store.", "before = v7"),
        ("Interlocked.CompareExchange(ref _current, after, before) == before", "The table holds v8, not v7. Nothing is stored; the loop goes round.", "returned v8: lost the race"),
        ("var before = Volatile.Read(ref _current)", "Start again from the HMI's snapshot.", "before = v8"),
        ("Interlocked.CompareExchange(ref _current, after, before) == before", "This time it wins. Both changes are in.", "_current = v9: Setpoint 80, Speed 140"),
    ]
    why = [
        "`_current = _current.With(...)` reads and writes in two steps. Two threads that read the same snapshot would each write their own copy, and the first change would silently vanish.",
        "`Interlocked.CompareExchange` does 'compare, then store' as one indivisible step in the processor. The thread that loses learns it from the return value, and simply tries again from the winner's snapshot.",
        "The loop is short and rarely repeats: a retry only happens when two writers hit the same microsecond. Readers are never involved.",
        "This only works because snapshots are never changed after they are built. Compare-and-swap on a mutable object would compare the same reference and miss the change inside it.",
    ]


class S30E3(Sol):
    title = "30 · Solution 3 · ScanLoop.RunAsync"
    goal = "Traced with a period of 10 ms, Skip, and scan 1 taking 25 ms"
    module, anchor, file = "30", "public async Task RunAsync", "ScanLoop.cs"
    steps = [
        ("var next = _clock.Elapsed", "The grid starts now.", "next = 0 ms"),
        ("scan(n)", "Scan 0. It takes 3 ms.", "n = 0"),
        ("next += _period", "The following scan is due at 10.", "next = 10"),
        ("var now = _clock.Elapsed", "What time is it?", "now = 3"),
        ("var wait = next - now", "Wait until the due time, not a whole period.", "wait = 7 ms"),
        ("await _clock.Delay(wait, stop)", "Sleep 7 ms.", "now = 10"),
        ("scan(n)", "Scan 1, at 10. It takes 25 ms.", "n = 1, ends at 35"),
        ("if (now > next)", "Due at 20, it is 35: an overrun.", "now = 35, next = 20"),
        ("var missed = ((now - next).Ticks + _period.Ticks - 1) / _period.Ticks", "How many periods until next is at or after now? (15 + 9) / 10, rounded up.", "missed = 2 (due at 20 and 30)"),
        ("next += TimeSpan.FromTicks(_period.Ticks * missed)", "Skip them: the next scan is scan 4, at 40, back on the grid.", "next = 40, n = 4\nSkipped = 2"),
        ("await _clock.Delay(wait, stop)", "Wait 5 ms, and scan 4 starts at exactly 40.", "wait = 5 ms"),
        ("catch (OperationCanceledException)", "When the service stops, the wait is cancelled and the loop ends normally.", "stopped"),
    ]
    why = [
        "`next` is moved by exactly one period per scan, so the due times are 0, 10, 20 ... for ever. The time a scan takes never accumulates: no drift.",
        "The clock is injected and monotonic. In production it is a `Stopwatch`, which is never adjusted. `DateTime.Now` jumps when the time is synchronized or at a daylight-saving change, and a loop based on it would wait a minute or not at all.",
        "Rounding the missed count up, `(a + b - 1) / b`, puts `next` at or after `now`. Rounding down could leave `next` in the past and run a scan that is already late.",
        "With `CatchUp`, `next` stays in the past, the computed wait is zero or negative, and `continue` runs the next scan at once. No second code path is needed.",
        "`wait <= TimeSpan.Zero` is never passed to `Delay`. `Task.Delay` throws for most negative values, and a zero wait would still give the thread away for nothing.",
        "Overruns and skips are counted, not hidden. In a real service they go to a metric (module 12) so a slow PLC or an overloaded server shows up on a graph.",
    ]


class S30E4(Sol):
    title = "30 · Solution 4 · PerLineSequencer.EnqueueAsync"
    goal = "Traced with 'set speed' arriving for Line 1 while 'start batch' is still running there"
    module, anchor = "30", "public Task EnqueueAsync"
    steps = [
        ("lock (_gate)", "Look up and change the dictionary under the lock, as one step.", ""),
        ("if (!_tails.TryGetValue(line, out previous)) previous = Task.CompletedTask", "Line 1's last task: 'start batch', still running.", "previous = start batch"),
        ("mine = RunAfter(previous, work)", "Chain the new item behind it. RunAfter awaits 'start batch', then runs 'set speed'.", "mine = set speed (waiting)"),
        ("_tails[line] = mine", "Now 'set speed' is Line 1's last task. The next item will hang on to it.", "Line 1 -> set speed"),
        ("mine.ContinueWith(done =>", "When 'set speed' has ended, however it ended ...", ""),
        ("if (_tails.TryGetValue(line, out last) && last == mine) _tails.Remove(line)", "... forget Line 1, unless something newer was queued meanwhile.", "Line 1 forgotten"),
        ("return mine;", "The caller awaits its own item and sees its own result or error.", ""),
    ]
    why = [
        "The dictionary holds one task per line: the last one. Every new item awaits the item before it, so the items of a line form a chain and run one after another, in order.",
        "Different lines have different chains, so they run in parallel. This is how Kafka keeps order per partition and still scales.",
        "Looking up `previous` and storing `mine` happen under one lock. Without it, two items for the same line could both find the same `previous` and run side by side.",
        "`RunAfter` awaits the previous item inside a `try`/`catch` that ignores its failure. That failure was already reported to its own caller; the next command must still run.",
        "The clean-up only removes the line if the last task is still `mine`. If another item was queued in the meantime, the line is still busy and must stay.",
        "`ExecuteSynchronously` keeps the tiny clean-up from being scheduled as a separate piece of work. It runs on whichever thread completed the item.",
    ]


class S30E5(Sol):
    title = "30 · Solution 5 · ScreenUpdater"
    goal = "Traced with 1,000 changes to Temp arriving from the poller while the UI thread is busy"
    rows = (15, 39)
    module, anchor = "30", "public sealed class ScreenUpdater"
    steps = [
        ("_pending[tag] = value", "Change 1: remember Temp = 71.0.", "pending: Temp 71.0"),
        ("post = !_posted", "No repaint is waiting yet, so this caller will post one.", "post = true"),
        ("if (post) _ui.Post(Flush, null)", "Outside the lock: queue ONE repaint on the UI thread.", "UI queue: 1 repaint"),
        ("_pending[tag] = value", "Changes 2 to 1,000 overwrite the same entry.", "pending: Temp 73.9"),
        ("post = !_posted", "A repaint is already waiting: post nothing.", "post = false (999 times)"),
        ("batch = _pending", "On the UI thread at last. Take everything that piled up ...", "batch: Temp 73.9"),
        ("_posted = false", "... and say 'no repaint waiting' BEFORE painting.", ""),
        ("if (batch.Count > 0) _repaint(batch)", "Paint once, with the latest values, on the right thread.", "1 repaint for 1,000 changes"),
    ]
    why = [
        "At most one repaint is ever waiting. However fast the values change, the UI thread's queue cannot grow, so the window stays responsive.",
        "A dictionary keyed by tag means 'latest value wins'. Showing 1,000 intermediate temperatures in one second helps nobody.",
        "`Post`, not `Send`. `Send` would block the poller until the UI thread is free, which ties the poller's timing to the screen.",
        "`Post` and `_repaint` are both called outside the lock. Calling out while holding a lock is how deadlocks start: the UI thread may be waiting for something the poller holds.",
        "`_posted` is cleared before painting, under the lock, at the moment the batch is taken. A value that arrives during the paint then posts the next repaint; clearing it afterwards would leave that value unpainted until the next change.",
        "A real HMI often adds a short timer so that it repaints at most every 100 ms. The structure stays the same: the timer callback is the `Flush`.",
    ]


class S30E6(Sol):
    title = "30 · Solution 6 · BinTransfer.TryMove"
    goal = "Traced with the WMS moving 5 from bin 2 to bin 1, while the forklift moves the other way"
    module, anchor = "30", "public static TransferResult TryMove"
    steps = [
        ("var first = from.Id < to.Id ? from : to", "The WMS moves 2 to 1, but locks the LOWER id first: bin 1.", "first = bin 1, second = bin 2"),
        ("Monitor.TryEnter(first.Gate, timeout, ref tookFirst)", "The forklift holds bin 1 right now. Wait, but at most the timeout.", "waiting for bin 1 ..."),
        ("Monitor.TryEnter(first.Gate, timeout, ref tookFirst)", "The forklift (which also locked 1, then 2) finishes and lets go. Got it.", "tookFirst = true"),
        ("Monitor.TryEnter(second.Gate, timeout, ref tookSecond)", "Now bin 2. Nobody can be holding 2 while waiting for 1: it is free.", "tookSecond = true"),
        ("if (from.Quantity < quantity)", "Holding both: is there enough in bin 2?", "bin 2: 12, need 5"),
        ("to.Quantity += quantity", "Move it. Nobody sees the stock in neither bin or in both.", "bin 2: 7, bin 1: 13"),
        ("if (tookSecond) Monitor.Exit(second.Gate)", "finally: release only what was taken, second first.", "both released"),
    ]
    why = [
        "The deadlock needs a circle: A holds 1 and wants 2 while B holds 2 and wants 1. If everybody locks the lower id first, nobody ever holds 2 while waiting for 1, and the circle cannot form.",
        "`Monitor.TryEnter` with a timeout instead of `lock`: a lock held far too long by somebody else turns into a `TimedOut` result to report, not a frozen terminal.",
        "The `ref bool taken` form sets the flag even if an exception interrupts at the worst moment, so the `finally` block knows exactly what to release.",
        "`Monitor.Exit` is only called for locks that were taken. Exiting a lock you do not hold throws `SynchronizationLockException`.",
        "Returning `TimedOut` from inside the `try` still runs the `finally`, so a half-taken pair is always released.",
        "The bin's `Gate` is a private object made for locking. Locking on the bin itself, `this` or a string lets unrelated code take the same lock by accident.",
    ]


class S30E7a(Sol):
    title = "30 · Solution 7a · Supervisor.SuperviseAsync"
    goal = "Traced with press-1, whose socket closes twice before the press comes back"
    module, anchor = "30", "private async Task SuperviseAsync"
    steps = [
        ("var backoff = FirstBackoff", "The first restart will wait 1 s.", "backoff = 1 s"),
        ("await loop(stop)", "Run press-1's loop. It runs for an hour, then the socket closes.", "throws: socket closed"),
        ("catch (OperationCanceledException) when (stop.IsCancellationRequested)", "Are we stopping? No. So this is not a stop.", "stop requested: no"),
        ("_log(name + \" crashed: \" + error.Message)", "A crash: log it with the loop's name ...", "press-1 crashed: socket closed"),
        ("_restarts[name] = count + 1", "... and count the restart.", "restarts = 1"),
        ("await _delay(backoff, stop)", "Wait before restarting, so a dead press is not hammered.", "wait 1 s"),
        ("backoff = TimeSpan.FromTicks(Math.Min(backoff.Ticks * 2, MaxBackoff.Ticks))", "Next time, wait twice as long, never more than 30 s.", "backoff = 2 s"),
        ("await loop(stop)", "Restart. It crashes again; this time the wait is 2 s. Then the press answers.", "running"),
        ("return;", "Later, Windows stops the service: the loop is cancelled, and that is not a crash.", "stopped, not restarted"),
    ]
    why = [
        "Each loop has its own `SuperviseAsync` and its own backoff, so a crashing loop never slows down or stops the others.",
        "The `when (stop.IsCancellationRequested)` filter is what tells 'we are stopping' from 'the loop failed with a cancellation of its own', exactly as in module 29.",
        "A loop that returns normally is not restarted: it chose to finish. Only crashes are.",
        "The wait grows (1, 2, 4 ... 30 s) like the backoff of module 24. A device that is unplugged for an hour costs about 120 log lines, not a million.",
        "The wait itself takes the stop token, so a stop during a 30-second backoff ends at once.",
        "The restart counter is a metric worth exposing: a loop that restarts every few minutes is broken even if it looks 'up'.",
    ]


class S30E7b(Sol):
    title = "30 · Solution 7b · Supervisor.StopAsync"
    goal = "Traced with four loops, one of which is stuck in a vendor DLL call that ignores the token"
    module, anchor = "30", "public async Task<IReadOnlyList<string>> StopAsync"
    steps = [
        ("_stop.Cancel()", "One cancellation reaches every loop at once.", "stop requested"),
        ("var all = Task.WhenAll(_running.Values)", "A task that ends when ALL supervised loops have ended.", "4 loops"),
        ("await Task.WhenAny(all, Task.Delay(deadline))", "Wait for that, or for the deadline, whichever comes first.", "deadline wins after 20 s"),
        ("var stuck = _running.Where(pair => !pair.Value.IsCompleted)", "Which loops are still running?", "stuck = [legacy-dll]"),
        ("_log(name + \" did not stop\")", "Name them in the log. That line is how the stuck call is found.", "legacy-dll did not stop"),
        ("return stuck;", "The host logs it and lets Windows end the process.", ""),
    ]
    why = [
        "One `CancellationTokenSource` for the whole service is the simplest stop there is: one `Cancel`, every loop sees it.",
        "`Task.WhenAny` with `Task.Delay` is a wait with a limit. Windows does not wait for ever (module 29), so neither may the supervisor.",
        "Returning the names is honest. 'Stopped, except legacy-dll' is actionable; a service stuck in 'Stopping' is not.",
        "The names are sorted, so the log and the tests are the same every time.",
        "A loop that ignores its token cannot be stopped from outside in .NET: there is no safe way to kill a thread. The fix is in that loop (pass the token, use timeouts), and this log line points to it.",
    ]
