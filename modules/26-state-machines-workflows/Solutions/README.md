# Solutions explained · 26 · State machines and durable workflows

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### OrderStateMachine.TryNext

*Traced with (Running, Pause), then (Running, Cancel), then (Completed, Start)*

![Line-by-line walkthrough of OrderStateMachine.TryNext](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
public static bool TryNext(OrderState state, OrderTrigger trigger, out OrderState next)
{
    switch (state)
    {
        case OrderState.Planned:
            switch (trigger)
            {
                case OrderTrigger.Release: next = OrderState.Released; return true;
                case OrderTrigger.Cancel: next = OrderState.Cancelled; return true;
            }

            break;

        case OrderState.Released:
            switch (trigger)
            {
                case OrderTrigger.Start: next = OrderState.Running; return true;
                case OrderTrigger.Cancel: next = OrderState.Cancelled; return true;
            }

            break;

        case OrderState.Running:
            switch (trigger)
            {
                case OrderTrigger.Pause: next = OrderState.Paused; return true;
                case OrderTrigger.Complete: next = OrderState.Completed; return true;
            }

            break;

        case OrderState.Paused:
            switch (trigger)
            {
                case OrderTrigger.Resume: next = OrderState.Running; return true;
                case OrderTrigger.Cancel: next = OrderState.Cancelled; return true;
            }

            break;
    }

    next = state;
    return false;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | First question: where is the order now? | `state = Running`<br>`trigger = Pause` |
| 23 | Jump to the block for that state. The other blocks are not looked at. |  |
| 26 | Second question, inside that block: what is happening? There is an arrow for Pause. | `next = Paused`<br>`returns true` |
| 23 | Second call: Running again, but the trigger is Cancel. | `state = Running`<br>`trigger = Cancel` |
| 27 | The inner switch has cases for Pause and Complete only. Nothing matches, so it does nothing. | `no case for Cancel` |
| 42 | The break left the outer switch. No arrow was found. | `next = Running`<br>`(unchanged)` |
| 43 |  | `returns false` |
| 3 | Third call: a completed order. The outer switch has no case for Completed at all. | `state = Completed`<br>`trigger = Start` |
| 42 | It falls straight through to the same two lines. That is all a final state needs. | `next = Completed`<br>`returns false` |

**Why it is written this way**

- The outer `switch` is on the state because that is how the diagram is drawn and read: stand on a box, look at the arrows leaving it. Each `case` block is one box.
- An inner `switch` with no matching `case` and no `default` simply does nothing. That is used on purpose here: 'not in the table' needs no code.
- `Completed` and `Cancelled` have no `case`. Adding a state to the enum without adding a case makes it a final state, which is the safe default: a forgotten state refuses everything.
- The method assigns `next` on every path, as the compiler demands for an `out` parameter. On refusal it is the unchanged state, so a caller that ignores the `bool` still cannot move the order by accident.
- No `default: throw`. Asking 'may I?' is not an error. `TryNext` is used to grey out buttons and to validate requests, and both ask about moves that are not allowed all the time.
- The function is pure: no fields, no clock, no database. The test that walks all 36 pairs of state and trigger takes microseconds, and the function can be called from anywhere without setup.

### OrderStateMachine.Next

*Traced with (Released, Start), then with (Completed, Start)*

![Line-by-line walkthrough of OrderStateMachine.Next](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
public static OrderState Next(OrderState state, OrderTrigger trigger)
{
    OrderState next;
    if (!TryNext(state, trigger, out next)) throw new InvalidTransitionException(state, trigger);
    return next;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | A variable for TryNext to fill in. C# 7.3 also allows 'out var next' inline. |  |
| 4 | Ask the one table. | `Released + Start:`<br>`true, next = Running` |
| 5 |  | `returns Running` |
| 4 | Second call. The table says no. | `Completed + Start:`<br>`false` |
| 4 | For this caller a wrong trigger is an error. The exception carries both values. | `"Cannot Start an order`<br>` that is Completed."` |

**Why it is written this way**

- There is still exactly one table. `Next` is three lines on top of `TryNext`, the same pairing as `int.Parse` and `int.TryParse`.
- Two entry points because there are two kinds of caller. A screen asks 'may I?' (`TryNext`). A message handler that receives 'Start' for a completed order has found a real problem and wants it to surface (`Next`).
- The exception has `State` and `Trigger` properties, not just a message. Code that catches it can log them as fields or answer an API call with 409 Conflict and a body that says exactly what was refused.

## Exercise 2

### OrderWorkflow.Fire

*Traced with Complete on a running order with 99 of 100 parts, then with 100 of 100*

![Line-by-line walkthrough of OrderWorkflow.Fire](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public static void Fire(ProductionOrder order, OrderTrigger trigger, DateTime now)
{
    if (order == null) throw new ArgumentNullException(nameof(order));

    var next = OrderRules.Next(order.State, trigger);
    if (next == null) throw new InvalidTransitionException(order.State, trigger);

    switch (trigger)
    {
        case OrderTrigger.Release:
            if (order.PlannedQuantity <= 0)
            {
                throw new GuardFailedException(order.OrderNo + " has no planned quantity.");
            }

            if (!order.MaterialAvailable)
            {
                throw new GuardFailedException("Material for " + order.OrderNo + " is not at the line yet.");
            }

            break;

        case OrderTrigger.Complete:
            if (order.ProducedQuantity < order.PlannedQuantity)
            {
                var progress = order.ProducedQuantity + " of " + order.PlannedQuantity;
                throw new GuardFailedException(order.OrderNo + " has produced " + progress + ".");
            }

            break;

        case OrderTrigger.Cancel:
            if (order.ProducedQuantity > 0)
            {
                throw new GuardFailedException(order.OrderNo + " already has parts and cannot be cancelled.");
            }

            break;
    }

    order.History.Add(new Transition(order.State, trigger, next.Value, now));
    order.State = next.Value;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Refuse nonsense first. | `order = PO-1` |
| 5 | Question one, to the table: does this move exist? | `Running + Complete`<br>`next = Completed` |
| 6 | A nullable enum: a state, or null for 'no such arrow'. | `not null: carry on` |
| 8 | Question two, the guards for this trigger. | `trigger = Complete` |
| 24 | All parts produced? | `99 < 100: true` |
| 27 | The throw ends the method. Nothing below it has run, so the order is untouched. | `"PO-1 has produced`<br>` 99 of 100."` |
| 24 | Second call, one part later. | `100 < 100: false` |
| 41 | Every check has passed. Now the changes. The history line first, while order.State is still the OLD state. | `Running -Complete->`<br>`Completed, 06:00` |
| 42 | Last of all, the state itself. | `State = Completed` |

**Why it is written this way**

- Table first, guards second. For 'Complete' on a planned order the helpful error is 'you cannot complete a planned order', not '0 of 100 produced'. The more fundamental refusal wins.
- All checks come before the first change. There is no line at which an exception can leave the order half changed, so the method needs no cleanup code and no transaction of its own.
- The history line is added before the state is overwritten because it needs the old state as `From`. Swap the two lines and every history entry says 'Completed to Completed'.
- Two exception types: `InvalidTransitionException` means the caller is confused about the life cycle; `GuardFailedException` means the order is not ready yet. An API maps the first to 409 Conflict and the second to 422 with the message for the user.
- Guard messages name the order and the numbers. They are read by planners and operators, and 'guard failed' sends them to you instead of to the missing part.
- The guards are a `switch` on the trigger here because there are three. When they grow, give each transition its own small guard function and keep `Fire` as short as it is now.
- `now` is a parameter. The method never asks the system clock, so a test can assert the exact timestamp in the history.

## Exercise 3

### OrderTransitions.Apply

*Traced with Cancel on a released order, while the operator starts it in between*

![Line-by-line walkthrough of OrderTransitions.Apply](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public OrderState Apply(string orderNo, OrderTrigger trigger)
{
    for (var attempt = 1; attempt <= _maxAttempts; attempt++)
    {
        var row = _table.Read(orderNo);
        if (row == null) throw new KeyNotFoundException("There is no order " + orderNo + ".");

        var next = OrderRules.Next(row.State, trigger);
        if (next == null) throw new InvalidTransitionException(row.State, trigger);

        if (_table.TryUpdate(orderNo, row.Version, next.Value)) return next.Value;
    }

    throw new ConcurrencyException("Order " + orderNo + " kept changing. Gave up.");
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | A bounded number of tries. | `attempt = 1 of 3` |
| 5 | Read the row: state AND version. | `Released, version 1` |
| 8 | Is Cancel allowed from what we just read? | `Released + Cancel`<br>`next = Cancelled` |
| 11 | Write, but only if the row is still version 1. Meanwhile the operator pressed Start. | `row is now`<br>`Running, version 2`<br>`TryUpdate: false` |
| 3 | No row was changed. Nothing to clean up: go round again. | `attempt = 2 of 3` |
| 5 | Read again. Everything we knew is out of date. | `Running, version 2` |
| 8 | Decide again, with the fresh state. | `Running + Cancel`<br>`next = null` |
| 9 | A running order cannot be cancelled. The planner is told so. | `"Cannot Cancel an order`<br>` that is Running."` |
| 14 | Only reached when the row changed on every single attempt. | `not reached here` |

**Why it is written this way**

- The read is inside the loop. A retry that reuses the first read would send the same stale version again and fail the same way three times.
- After a conflict the *decision* is repeated, not only the write. The state may have moved to one from which the trigger is no longer allowed, exactly as in this trace.
- `TryUpdate` is one SQL statement: `UPDATE ... WHERE OrderNo = @no AND Version = @expected`. The database checks and writes in one atomic step; your code only looks at whether a row was affected.
- No lock is held between the read and the write. When nobody interferes, which is almost always, this costs one read and one update and nobody ever waits.
- The attempts are limited. A row that changes every time you look means something is hammering it, and a clear `ConcurrencyException` is more useful than a loop that never ends.
- With Entity Framework the same pattern is a `[Timestamp]` property and a `catch (DbUpdateConcurrencyException)` around `SaveChanges`, followed by reloading the entity and deciding again.

## Exercise 4

### CheckpointRunner.RunAsync

*Traced with steps reserve, print, confirm. The process dies during 'confirm'*

![Line-by-line walkthrough of CheckpointRunner.RunAsync](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public async Task RunAsync(string instanceId)
{
    var instance = _table.Load(instanceId);

    while (instance.Status == WorkflowStatus.Running)
    {
        var step = _steps[instance.StepIndex];
        await step.ExecuteAsync(new StepContext(instance.Id, step.Name, 1)).ConfigureAwait(false);

        instance.StepIndex++;
        if (instance.StepIndex == _steps.Count) instance.Status = WorkflowStatus.Completed;

        _table.Save(instance);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Always start from the table. Here: a fresh instance. | `Status = Running`<br>`StepIndex = 0` |
| 5 | Keep going while the instance says it is not finished. | `true` |
| 7 | The next step is whatever the ROW says, not a counter of our own. | `step = reserve` |
| 8 | Do the work. | `reserve: done` |
| 10 | Move the position on, in our copy. | `StepIndex = 1` |
| 13 | The checkpoint. Only now does the table know. | `table: StepIndex = 1` |
| 13 | Round two: 'print' runs, and its checkpoint is written. | `table: StepIndex = 2` |
| 8 | Round three: 'confirm' throws. Nothing catches it. This run is over. | `table still says`<br>`StepIndex = 2` |
| 3 | A NEW process calls RunAsync. It loads the row. | `Status = Running`<br>`StepIndex = 2` |
| 7 | It goes straight to 'confirm'. 'reserve' and 'print' are never touched again. | `step = confirm` |
| 11 | That was the last step. | `3 == 3`<br>`Status = Completed` |
| 13 | The final checkpoint ends the loop. | `table: Completed` |

**Why it is written this way**

- There is no `for (var i = 0; ...)`. The position lives in the row and is read from the row. A counter in a local variable is precisely the thing that does not survive a restart.
- The save comes *after* the step. If the process dies between the two, the step runs again on resume: at least once. Saving before the step would risk skipping it: at most once. A repeated step can be made harmless; a skipped one cannot be detected.
- That is why `StepContext.IdempotencyKey` is built from the instance id and the step name. It is the same on every execution, and the system on the other side uses it to recognise the repeat (module 24).
- No `try`/`catch`. In this exercise an exception stands for the process dying, and the table must then show the last checkpoint. Exercise 5 handles a failing step properly.
- `Completed` is set in the same save as the last step's checkpoint. Two saves would leave a window in which all steps are done and the status still says `Running`.
- One save per step is the price: a small write to one row. For steps that call other systems this is nothing next to the call itself.

## Exercise 5

### StepExecutor.ExecuteAsync

*Traced with a failure (attempt 1 of 4), then a success that asks for a 30 minute wait*

![Line-by-line walkthrough of StepExecutor.ExecuteAsync](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public async Task ExecuteAsync(WorkflowInstance instance, DateTime now)
{
    var step = _steps[instance.StepIndex];

    try
    {
        var result = await step.ExecuteAsync(new StepContext(instance.Id, step.Name,
            instance.Attempts + 1)).ConfigureAwait(false);

        instance.StepIndex++;
        instance.Attempts = 0;
        instance.LastError = null;
        instance.RunAt = now + result.Delay;
        if (instance.StepIndex == _steps.Count) instance.Status = WorkflowStatus.Completed;
    }
    catch (Exception error)
    {
        instance.Attempts++;
        instance.LastError = error.Message;

        if (instance.Attempts >= _retry.MaxAttempts)
        {
            instance.Status = WorkflowStatus.Compensating;
            instance.Attempts = 0;
            instance.RunAt = now;
        }
        else
        {
            instance.RunAt = now + _retry.DelayAfter(instance.Attempts);
        }
    }

    _table.Save(instance);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | One call, one step. | `step = apply coating`<br>`Attempts = 0` |
| 7 | The step is told that this is attempt 1. It throws. | `TimeoutException:`<br>`MES did not answer` |
| 18 | Count the failure and keep the reason. | `Attempts = 1` |
| 21 | Out of attempts? | `1 >= 4: no` |
| 29 | Not yet. Write down WHEN to try again. Then stop. | `RunAt = now + 10 s` |
| 33 | The single save. The method returns; nothing waits in memory. | `saved` |
| 7 | Ten seconds later the poller calls again. Attempt 2 works, and asks for a wait. | `Delay = 30 min` |
| 10 | The step is done: move on and clear the failure bookkeeping. | `StepIndex = 1`<br>`Attempts = 0` |
| 13 | The durable timer: the next step is not due for 30 minutes. | `RunAt = now + 30 min` |
| 14 | Not the last step, so the status stays Running. | `1 == 2: no` |
| 23 | Had this been the 4th failure: give up, and let the undoing begin at once. | `not reached here` |
| 33 |  | `saved` |

**Why it is written this way**

- There is no `Task.Delay` and no loop. Every 'later' becomes a value in `RunAt`, and the method returns. A restart one second afterwards loses nothing, because nothing was held in memory.
- One column serves two purposes. After a failure `RunAt` is the retry time; after a success it is `now` plus whatever wait the step asked for. The poller does not need to know which.
- Count first, then compare: after `Attempts++` the value is the number of failures including this one, and `>= MaxAttempts` means the allowance is used up.
- On giving up, `StepIndex` is left alone. It says how many steps completed, which is exactly what the compensator needs. `Attempts` is reset so that the undo gets a fresh allowance.
- One `Save`, after the `try`/`catch`. Both outcomes change several fields; saving in one place means no path can forget one.
- `catch (Exception)` is right here, unusually. The engine cannot know which exceptions a step throws, and every failure of a step gets the same planned treatment. A step that wants no retries for a hopeless error should return a result that says so, which is a natural next feature.
- `now` is passed in. The tests move time forward by passing a later value, and the whole retry schedule is checked without a single real second of waiting.

## Exercise 6

### Compensator.CompensateAsync

*Traced with StepIndex 2 (reserve and book completed, confirm failed), over two calls*

![Line-by-line walkthrough of Compensator.CompensateAsync](../media/sol6.gif)

<sub>[Open as a video](../media/sol6.mp4) to pause on any step.</sub>

```csharp
public async Task CompensateAsync(WorkflowInstance instance, DateTime now)
{
    if (instance.StepIndex == 0)
    {
        instance.Status = WorkflowStatus.Failed;
        _table.Save(instance);
        return;
    }

    var step = _steps[instance.StepIndex - 1];

    try
    {
        await step.CompensateAsync(new StepContext(instance.Id, step.Name,
            instance.Attempts + 1)).ConfigureAwait(false);

        instance.StepIndex--;
        instance.Attempts = 0;
        instance.RunAt = now;
        if (instance.StepIndex == 0) instance.Status = WorkflowStatus.Failed;
    }
    catch (Exception error)
    {
        instance.Attempts++;
        instance.LastError = error.Message;

        if (instance.Attempts >= _retry.MaxAttempts)
        {
            instance.Status = WorkflowStatus.NeedsAttention;
        }
        else
        {
            instance.RunAt = now + _retry.DelayAfter(instance.Attempts);
        }
    }

    _table.Save(instance);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Anything to undo? | `StepIndex = 2: yes` |
| 10 | The newest COMPLETED step. Not the one at StepIndex: that one failed. | `step = book machine` |
| 14 | Undo it. Same instance id and step name, so the same idempotency key as the step had. | `booking released` |
| 17 | One fewer step to undo. | `StepIndex = 1` |
| 20 | Not at the start yet. | `1 == 0: no` |
| 37 | Checkpoint the undo. A restart here continues with 'reserve'. | `saved: StepIndex 1` |
| 10 | Second call, from the poller. | `step = reserve` |
| 17 |  | `StepIndex = 0` |
| 20 | Everything is undone. | `Status = Failed` |
| 29 | Had the undo kept throwing: stop retrying and ask for a person. | `not reached here` |

**Why it is written this way**

- `StepIndex - 1`, never `StepIndex`. In status `Compensating` the index points at the step that failed, and a step that did not happen must not be undone.
- One step per call, then a save. This is module 25's saga with its `Stack` replaced by a number in a row, and that replacement is what lets a rollback survive a restart half way.
- It mirrors exercise 5 on purpose: `--` for `++`, `Failed` for `Completed`, `NeedsAttention` for `Compensating`. Forwards and backwards are the same machine running in two directions.
- `LastError` is not cleared when an undo succeeds. It still holds the reason the workflow failed in the first place, and that is what support needs to see on a `Failed` row.
- A failing undo is retried with the same backoff, and after the limit the status becomes `NeedsAttention`. It keeps `StepIndex`, so the row says precisely which steps are still not undone.
- The early return for `StepIndex == 0` covers a workflow whose very first step failed: nothing completed, so it goes to `Failed` without calling any compensation.

## Exercise 7

### WorkflowPoller.RunDueAsync

*Traced with wf-1 and wf-2 due, while another worker takes wf-2*

![Line-by-line walkthrough of WorkflowPoller.RunDueAsync](../media/sol7.gif)

<sub>[Open as a video](../media/sol7.mp4) to pause on any step.</sub>

```csharp
public async Task<int> RunDueAsync(DateTime now)
{
    var advanced = 0;

    foreach (var id in _table.FindDue(now, _batchSize))
    {
        if (!_table.TryClaim(id, _worker, now, _lease)) continue;

        try
        {
            var instance = _table.Load(id);
            await _advance(instance, now).ConfigureAwait(false);

            advanced++;
            _table.Release(id, _worker);
        }
        catch (Exception)
        {
        }
    }

    return advanced;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Count what this round achieves. | `advanced = 0` |
| 5 | Still going, RunAt reached, not claimed. Oldest first, at most one batch. | `wf-1, wf-2` |
| 7 | Put our name on wf-1, for a limited time. | `wf-1: claimed by A`<br>`until now + 2 min` |
| 11 | Load AFTER the claim. Nobody else can change it now. | `wf-1, StepIndex 3` |
| 12 | Execute or compensate one step. Failures of the step are handled in there. | `one step done` |
| 14 |  | `advanced = 1` |
| 15 | Give the row back at once. If it is due again, the next round takes it. | `wf-1: free` |
| 7 | wf-2: worker B claimed it a moment ago. | `false` |
| 7 | Not ours. Skip it without a word. |  |
| 17 | Had advance thrown: no release, no count. The lease runs out on its own. | `not reached here` |
| 22 |  | `returns 1` |

**Why it is written this way**

- `FindDue` and `TryClaim` are two steps, and another worker can get in between. `TryClaim` is the one that decides, atomically, in the database. `FindDue` is only a list of candidates.
- The instance is loaded after the claim. Loading before it could hand `_advance` a copy that another worker has already moved on.
- The release is inside the `try`, after the work, and not in a `finally`. After an unexpected exception the claim stays, which gives a broken instance a pause of one lease before anyone touches it again, instead of a tight failure loop.
- The empty `catch` is deliberate and commented. A real implementation logs there. It must not rethrow: the other due instances are healthy and waiting.
- A lease instead of a lock: it has an end time, so a worker that dies cannot block a row for ever, and nobody has to detect that it died.
- One step per instance per round. A long workflow cannot starve the short ones, and a restart never loses more than the one step that was in flight.
- `_advance` is a function passed in. The poller knows about claiming and scheduling and nothing about steps, which is why the same class drives both the executor and the compensator.
