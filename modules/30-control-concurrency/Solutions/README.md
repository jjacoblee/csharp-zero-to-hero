# Solutions explained · 30 · Concurrency in control software

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### DeviceOwner.Ask

*Traced with the HMI thread asking for 'write 80 to register 50' while the owner is busy*

![Line-by-line walkthrough of DeviceOwner.Ask](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
private Task<ushort> Ask(Func<IDeviceConnection, CancellationToken, Task<ushort>> action)
{
    var answer = new TaskCompletionSource<ushort>(TaskCreationOptions.RunContinuationsAsynchronously);
    var request = new Request { Action = action, Answer = answer };

    if (!_mailbox.Post(request))
    {
        answer.SetException(new ObjectDisposedException("DeviceOwner"));
    }

    return answer.Task;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Make a promise of an answer. Nobody has the answer yet. | `answer: pending` |
| 4 | Pack what to do with the device, and where the answer goes. | `Action = write 50 := 80` |
| 6 | Drop it in the owner's mailbox. That is all the HMI thread does. | `posted: true`<br>`queue: 3 requests` |
| 11 | Hand back the task. The HMI awaits it; its thread is free meanwhile. | `HMI: await ...` |
| 8 | The other path: the owner has stopped, so Post said no. Fail at once. | `posted: false` |

**Why it is written this way**

- `Ask` never touches the device. It runs on the caller's thread (the HMI, the poller, a web request), and the whole design depends on only the owner's loop calling `_device`.
- `TaskCompletionSource` is the C# version of creating a `Promise` and keeping its `resolve` and `reject` for later. The owner will complete it from its own loop.
- `RunContinuationsAsynchronously`: when the owner calls `TrySetResult`, the caller's code after its `await` is scheduled elsewhere instead of running inside the owner's loop. Without it, a slow caller would hold up the device for everyone.
- A closed mailbox is reported as `ObjectDisposedException`, the usual .NET way of saying 'this object has been shut down'. The caller gets an immediate, clear failure instead of a task that never completes.

### DeviceOwner.RunAsync

*Traced over three requests (a read, a read of a broken register, a write), then a stop*

![Line-by-line walkthrough of DeviceOwner.RunAsync](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
public async Task RunAsync(CancellationToken stop)
{
    while (true)
    {
        Request request;
        try
        {
            request = await _mailbox.TakeAsync(stop).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            break;
        }

        try
        {
            var result = await request.Action(_device, stop).ConfigureAwait(false);
            request.Answer.TrySetResult(result);
        }
        catch (Exception error)
        {
            request.Answer.TrySetException(error);
        }
    }

    foreach (var left in _mailbox.Close())
    {
        left.Answer.TrySetCanceled();
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 8 | Wait for the next request. Nothing to do: the loop sleeps here, using no thread. | `request 1: read 40001` |
| 17 | Carry it out. This is the only line in the program that talks to the press. | `device answers 4120` |
| 18 | Fulfil the promise. The poller's await continues, on another thread. | `poller gets 4120` |
| 8 | Next request: register 13, which the device rejects. | `request 2: read 13` |
| 20 | The device threw. | `DeviceException` |
| 22 | That caller's await throws. Nobody else is affected, and the loop goes on. | `caller 2 sees the error` |
| 17 | Request 3 runs as if nothing had happened. | `write 50 := 80` |
| 10 | Windows asks the service to stop: the take is cancelled. | `stop requested` |
| 26 | Close the mailbox. It hands back the requests nobody served. | `1 request left` |
| 28 | Cancel each one, so that no caller waits for ever. | `its caller: cancelled` |

**Why it is written this way**

- One loop, one request at a time: two requests can never be on the wire together, which is the bug this exercise removes. No lock is needed, because nothing is shared: only this loop ever sees `_device`.
- Two separate `try` blocks, as in module 29. A cancelled take means 'stop'. An exception from the action belongs to that one request and must never end the loop.
- `TrySet...` rather than `Set...`: the `Try` versions do nothing if the task is already complete, so a request can never crash the owner by being answered twice.
- The `stop` token is passed into the action too, so a device call that is waiting can give up when the service stops.
- On modern .NET the mailbox would be a bounded `Channel<Request>`. The loop stays exactly the same: `await reader.ReadAsync(stop)` instead of `TakeAsync`.

## Exercise 2

### TagTable.Publish and Current

*Traced with the poller publishing scan 812 while a screen reads*

![Line-by-line walkthrough of TagTable.Publish and Current](../media/sol2a.gif)

<sub>[Open as a video](../media/sol2a.mp4) to pause on any step.</sub>

```csharp
public void Publish(long scan, IDictionary<string, double> values)
{
    var next = new TagSnapshot(scan, values);
    Volatile.Write(ref _current, next);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Build the new snapshot on the side. Its constructor copies the values. | `scan 812: Pressure 4.3, Temp 72.5` |
| 4 | Swap one reference. From now on every reader gets scan 812. | `_current: scan 811 -> scan 812` |

**Why it is written this way**

- The snapshot is complete before anybody can see it. The only shared change is one reference, and writing a reference is a single indivisible step, so a reader gets scan 811 or scan 812, never a mixture.
- `Volatile.Write` (and `Volatile.Read` in `Current`) make the new reference visible to readers on other cores at once, and stop the compiler and CPU from reordering the building of the snapshot after the swap.
- The snapshot copies the dictionary it is given. The poller may reuse its own dictionary for the next scan without changing what readers see.
- There is no lock at all. Fifty screens can read at the same time as the poller writes, and none of them waits.

### TagTable.Set

*Traced with the HMI (Setpoint = 80) and the recipe loader (Speed = 140) changing tags at the same moment*

![Line-by-line walkthrough of TagTable.Set](../media/sol2b.gif)

<sub>[Open as a video](../media/sol2b.mp4) to pause on any step.</sub>

```csharp
public void Set(string tag, double value)
{
    while (true)
    {
        var before = Volatile.Read(ref _current);
        var after = before.With(tag, value);
        if (Interlocked.CompareExchange(ref _current, after, before) == before) return;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | HMI: take the current snapshot. | `before = v7` |
| 6 | Build a copy with the one change. | `after = v7 + Setpoint 80` |
| 7 | Store it only if the table still holds v7. It does: done. | `_current = v8 (HMI)` |
| 5 | Recipe thread, which had also read v7, now tries to store. | `before = v7` |
| 7 | The table holds v8, not v7. Nothing is stored; the loop goes round. | `returned v8: lost the race` |
| 5 | Start again from the HMI's snapshot. | `before = v8` |
| 7 | This time it wins. Both changes are in. | `_current = v9: Setpoint 80, Speed 140` |

**Why it is written this way**

- `_current = _current.With(...)` reads and writes in two steps. Two threads that read the same snapshot would each write their own copy, and the first change would silently vanish.
- `Interlocked.CompareExchange` does 'compare, then store' as one indivisible step in the processor. The thread that loses learns it from the return value, and simply tries again from the winner's snapshot.
- The loop is short and rarely repeats: a retry only happens when two writers hit the same microsecond. Readers are never involved.
- This only works because snapshots are never changed after they are built. Compare-and-swap on a mutable object would compare the same reference and miss the change inside it.

## Exercise 3

### ScanLoop.RunAsync

*Traced with a period of 10 ms, Skip, and scan 1 taking 25 ms*

![Line-by-line walkthrough of ScanLoop.RunAsync](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public async Task RunAsync(Action<long> scan, CancellationToken stop)
{
    var next = _clock.Elapsed;
    long n = 0;

    while (!stop.IsCancellationRequested)
    {
        scan(n);
        Scans++;
        n++;
        next += _period;

        var now = _clock.Elapsed;
        if (now > next)
        {
            Overruns++;
            if (_policy == OverrunPolicy.Skip)
            {
                var missed = ((now - next).Ticks + _period.Ticks - 1) / _period.Ticks;
                Skipped += missed;
                n += missed;
                next += TimeSpan.FromTicks(_period.Ticks * missed);
            }
        }

        var wait = next - now;
        if (wait <= TimeSpan.Zero) continue;

        try
        {
            await _clock.Delay(wait, stop).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            break;
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The grid starts now. | `next = 0 ms` |
| 8 | Scan 0. It takes 3 ms. | `n = 0` |
| 11 | The following scan is due at 10. | `next = 10` |
| 13 | What time is it? | `now = 3` |
| 26 | Wait until the due time, not a whole period. | `wait = 7 ms` |
| 31 | Sleep 7 ms. | `now = 10` |
| 8 | Scan 1, at 10. It takes 25 ms. | `n = 1, ends at 35` |
| 14 | Due at 20, it is 35: an overrun. | `now = 35, next = 20` |
| 19 | How many periods until next is at or after now? (15 + 9) / 10, rounded up. | `missed = 2 (due at 20 and 30)` |
| 22 | Skip them: the next scan is scan 4, at 40, back on the grid. | `next = 40, n = 4`<br>`Skipped = 2` |
| 31 | Wait 5 ms, and scan 4 starts at exactly 40. | `wait = 5 ms` |
| 33 | When the service stops, the wait is cancelled and the loop ends normally. | `stopped` |

**Why it is written this way**

- `next` is moved by exactly one period per scan, so the due times are 0, 10, 20 ... for ever. The time a scan takes never accumulates: no drift.
- The clock is injected and monotonic. In production it is a `Stopwatch`, which is never adjusted. `DateTime.Now` jumps when the time is synchronized or at a daylight-saving change, and a loop based on it would wait a minute or not at all.
- Rounding the missed count up, `(a + b - 1) / b`, puts `next` at or after `now`. Rounding down could leave `next` in the past and run a scan that is already late.
- With `CatchUp`, `next` stays in the past, the computed wait is zero or negative, and `continue` runs the next scan at once. No second code path is needed.
- `wait <= TimeSpan.Zero` is never passed to `Delay`. `Task.Delay` throws for most negative values, and a zero wait would still give the thread away for nothing.
- Overruns and skips are counted, not hidden. In a real service they go to a metric (module 12) so a slow PLC or an overloaded server shows up on a graph.

## Exercise 4

### PerLineSequencer.EnqueueAsync

*Traced with 'set speed' arriving for Line 1 while 'start batch' is still running there*

![Line-by-line walkthrough of PerLineSequencer.EnqueueAsync](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public Task EnqueueAsync(string line, Func<Task> work)
{
    Task mine;
    lock (_gate)
    {
        Task previous;
        if (!_tails.TryGetValue(line, out previous)) previous = Task.CompletedTask;
        mine = RunAfter(previous, work);
        _tails[line] = mine;
    }

    mine.ContinueWith(done =>
    {
        lock (_gate)
        {
            Task last;
            if (_tails.TryGetValue(line, out last) && last == mine) _tails.Remove(line);
        }
    }, TaskContinuationOptions.ExecuteSynchronously);

    return mine;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Look up and change the dictionary under the lock, as one step. |  |
| 7 | Line 1's last task: 'start batch', still running. | `previous = start batch` |
| 8 | Chain the new item behind it. RunAfter awaits 'start batch', then runs 'set speed'. | `mine = set speed (waiting)` |
| 9 | Now 'set speed' is Line 1's last task. The next item will hang on to it. | `Line 1 -> set speed` |
| 12 | When 'set speed' has ended, however it ended ... |  |
| 17 | ... forget Line 1, unless something newer was queued meanwhile. | `Line 1 forgotten` |
| 21 | The caller awaits its own item and sees its own result or error. |  |

**Why it is written this way**

- The dictionary holds one task per line: the last one. Every new item awaits the item before it, so the items of a line form a chain and run one after another, in order.
- Different lines have different chains, so they run in parallel. This is how Kafka keeps order per partition and still scales.
- Looking up `previous` and storing `mine` happen under one lock. Without it, two items for the same line could both find the same `previous` and run side by side.
- `RunAfter` awaits the previous item inside a `try`/`catch` that ignores its failure. That failure was already reported to its own caller; the next command must still run.
- The clean-up only removes the line if the last task is still `mine`. If another item was queued in the meantime, the line is still busy and must stay.
- `ExecuteSynchronously` keeps the tiny clean-up from being scheduled as a separate piece of work. It runs on whichever thread completed the item.

## Exercise 5

### ScreenUpdater

*Traced with 1,000 changes to Temp arriving from the poller while the UI thread is busy*

![Line-by-line walkthrough of ScreenUpdater](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
    {
        bool post;
        lock (_gate)
        {
            _pending[tag] = value;
            post = !_posted;
            _posted = true;
        }

        if (post) _ui.Post(Flush, null);
    }

    private void Flush(object state)
    {
        Dictionary<string, double> batch;
        lock (_gate)
        {
            batch = _pending;
            _pending = new Dictionary<string, double>();
            _posted = false;
        }

        if (batch.Count > 0) _repaint(batch);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | Change 1: remember Temp = 71.0. | `pending: Temp 71.0` |
| 6 | No repaint is waiting yet, so this caller will post one. | `post = true` |
| 10 | Outside the lock: queue ONE repaint on the UI thread. | `UI queue: 1 repaint` |
| 5 | Changes 2 to 1,000 overwrite the same entry. | `pending: Temp 73.9` |
| 6 | A repaint is already waiting: post nothing. | `post = false (999 times)` |
| 18 | On the UI thread at last. Take everything that piled up ... | `batch: Temp 73.9` |
| 20 | ... and say 'no repaint waiting' BEFORE painting. |  |
| 23 | Paint once, with the latest values, on the right thread. | `1 repaint for 1,000 changes` |

**Why it is written this way**

- At most one repaint is ever waiting. However fast the values change, the UI thread's queue cannot grow, so the window stays responsive.
- A dictionary keyed by tag means 'latest value wins'. Showing 1,000 intermediate temperatures in one second helps nobody.
- `Post`, not `Send`. `Send` would block the poller until the UI thread is free, which ties the poller's timing to the screen.
- `Post` and `_repaint` are both called outside the lock. Calling out while holding a lock is how deadlocks start: the UI thread may be waiting for something the poller holds.
- `_posted` is cleared before painting, under the lock, at the moment the batch is taken. A value that arrives during the paint then posts the next repaint; clearing it afterwards would leave that value unpainted until the next change.
- A real HMI often adds a short timer so that it repaints at most every 100 ms. The structure stays the same: the timer callback is the `Flush`.

## Exercise 6

### BinTransfer.TryMove

*Traced with the WMS moving 5 from bin 2 to bin 1, while the forklift moves the other way*

![Line-by-line walkthrough of BinTransfer.TryMove](../media/sol6.gif)

<sub>[Open as a video](../media/sol6.mp4) to pause on any step.</sub>

```csharp
public static TransferResult TryMove(Bin from, Bin to, int quantity, TimeSpan timeout)
{
    if (from == to || from.Id == to.Id) throw new ArgumentException("Cannot move stock from a bin to itself.");

    var first = from.Id < to.Id ? from : to;
    var second = first == from ? to : from;
    bool tookFirst = false, tookSecond = false;

    try
    {
        Monitor.TryEnter(first.Gate, timeout, ref tookFirst);
        if (!tookFirst) return TransferResult.TimedOut;

        Monitor.TryEnter(second.Gate, timeout, ref tookSecond);
        if (!tookSecond) return TransferResult.TimedOut;

        if (from.Quantity < quantity) return TransferResult.NotEnoughStock;

        from.Quantity -= quantity;
        to.Quantity += quantity;
        return TransferResult.Moved;
    }
    finally
    {
        if (tookSecond) Monitor.Exit(second.Gate);
        if (tookFirst) Monitor.Exit(first.Gate);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | The WMS moves 2 to 1, but locks the LOWER id first: bin 1. | `first = bin 1, second = bin 2` |
| 11 | The forklift holds bin 1 right now. Wait, but at most the timeout. | `waiting for bin 1 ...` |
| 11 | The forklift (which also locked 1, then 2) finishes and lets go. Got it. | `tookFirst = true` |
| 14 | Now bin 2. Nobody can be holding 2 while waiting for 1: it is free. | `tookSecond = true` |
| 17 | Holding both: is there enough in bin 2? | `bin 2: 12, need 5` |
| 20 | Move it. Nobody sees the stock in neither bin or in both. | `bin 2: 7, bin 1: 13` |
| 25 | finally: release only what was taken, second first. | `both released` |

**Why it is written this way**

- The deadlock needs a circle: A holds 1 and wants 2 while B holds 2 and wants 1. If everybody locks the lower id first, nobody ever holds 2 while waiting for 1, and the circle cannot form.
- `Monitor.TryEnter` with a timeout instead of `lock`: a lock held far too long by somebody else turns into a `TimedOut` result to report, not a frozen terminal.
- The `ref bool taken` form sets the flag even if an exception interrupts at the worst moment, so the `finally` block knows exactly what to release.
- `Monitor.Exit` is only called for locks that were taken. Exiting a lock you do not hold throws `SynchronizationLockException`.
- Returning `TimedOut` from inside the `try` still runs the `finally`, so a half-taken pair is always released.
- The bin's `Gate` is a private object made for locking. Locking on the bin itself, `this` or a string lets unrelated code take the same lock by accident.

## Exercise 7

### Supervisor.SuperviseAsync

*Traced with press-1, whose socket closes twice before the press comes back*

![Line-by-line walkthrough of Supervisor.SuperviseAsync](../media/sol7a.gif)

<sub>[Open as a video](../media/sol7a.mp4) to pause on any step.</sub>

```csharp
private async Task SuperviseAsync(string name, Func<CancellationToken, Task> loop,
    CancellationToken stop)
{
    var backoff = FirstBackoff;
    while (!stop.IsCancellationRequested)
    {
        try
        {
            await loop(stop).ConfigureAwait(false);
            if (!stop.IsCancellationRequested) _log(name + " ended");
            return;
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            return;
        }
        catch (Exception error)
        {
            _log(name + " crashed: " + error.Message);
            lock (_gate)
            {
                int count;
                _restarts.TryGetValue(name, out count);
                _restarts[name] = count + 1;
            }
        }

        try
        {
            await _delay(backoff, stop).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        backoff = TimeSpan.FromTicks(Math.Min(backoff.Ticks * 2, MaxBackoff.Ticks));
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | The first restart will wait 1 s. | `backoff = 1 s` |
| 9 | Run press-1's loop. It runs for an hour, then the socket closes. | `throws: socket closed` |
| 13 | Are we stopping? No. So this is not a stop. | `stop requested: no` |
| 19 | A crash: log it with the loop's name ... | `press-1 crashed: socket closed` |
| 24 | ... and count the restart. | `restarts = 1` |
| 30 | Wait before restarting, so a dead press is not hammered. | `wait 1 s` |
| 37 | Next time, wait twice as long, never more than 30 s. | `backoff = 2 s` |
| 9 | Restart. It crashes again; this time the wait is 2 s. Then the press answers. | `running` |
| 11 | Later, Windows stops the service: the loop is cancelled, and that is not a crash. | `stopped, not restarted` |

**Why it is written this way**

- Each loop has its own `SuperviseAsync` and its own backoff, so a crashing loop never slows down or stops the others.
- The `when (stop.IsCancellationRequested)` filter is what tells 'we are stopping' from 'the loop failed with a cancellation of its own', exactly as in module 29.
- A loop that returns normally is not restarted: it chose to finish. Only crashes are.
- The wait grows (1, 2, 4 ... 30 s) like the backoff of module 24. A device that is unplugged for an hour costs about 120 log lines, not a million.
- The wait itself takes the stop token, so a stop during a 30-second backoff ends at once.
- The restart counter is a metric worth exposing: a loop that restarts every few minutes is broken even if it looks 'up'.

### Supervisor.StopAsync

*Traced with four loops, one of which is stuck in a vendor DLL call that ignores the token*

![Line-by-line walkthrough of Supervisor.StopAsync](../media/sol7b.gif)

<sub>[Open as a video](../media/sol7b.mp4) to pause on any step.</sub>

```csharp
public async Task<IReadOnlyList<string>> StopAsync(TimeSpan deadline)
{
    _stop.Cancel();

    var all = Task.WhenAll(_running.Values);
    await Task.WhenAny(all, Task.Delay(deadline)).ConfigureAwait(false);

    var stuck = _running.Where(pair => !pair.Value.IsCompleted).Select(pair =>
        pair.Key).OrderBy(name => name, StringComparer.Ordinal).ToList();
    foreach (var name in stuck) _log(name + " did not stop");
    return stuck;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | One cancellation reaches every loop at once. | `stop requested` |
| 5 | A task that ends when ALL supervised loops have ended. | `4 loops` |
| 6 | Wait for that, or for the deadline, whichever comes first. | `deadline wins after 20 s` |
| 8 | Which loops are still running? | `stuck = [legacy-dll]` |
| 10 | Name them in the log. That line is how the stuck call is found. | `legacy-dll did not stop` |
| 11 | The host logs it and lets Windows end the process. |  |

**Why it is written this way**

- One `CancellationTokenSource` for the whole service is the simplest stop there is: one `Cancel`, every loop sees it.
- `Task.WhenAny` with `Task.Delay` is a wait with a limit. Windows does not wait for ever (module 29), so neither may the supervisor.
- Returning the names is honest. 'Stopped, except legacy-dll' is actionable; a service stuck in 'Stopping' is not.
- The names are sorted, so the log and the tests are the same every time.
- A loop that ignores its token cannot be stopped from outside in .NET: there is no safe way to kill a thread. The fix is in that loop (pass the token, use timeouts), and this log line points to it.
