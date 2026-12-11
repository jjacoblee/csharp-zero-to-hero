from lib import *


class S26E1a(Sol):
    title = "26 · Solution 1a · OrderStateMachine.TryNext"
    goal = "Traced with (Running, Pause), then (Running, Cancel), then (Completed, Start)"
    module, anchor = "26", "public static bool TryNext"
    steps = [
        ("switch (state)", "First question: where is the order now?", "state = Running\ntrigger = Pause"),
        ("case OrderState.Running:", "Jump to the block for that state. The other blocks are not looked at.", ""),
        ("case OrderTrigger.Pause:", "Second question, inside that block: what is happening? There is an arrow for Pause.", "next = Paused\nreturns true"),
        ("case OrderState.Running:", "Second call: Running again, but the trigger is Cancel.", "state = Running\ntrigger = Cancel"),
        ("case OrderTrigger.Complete:", "The inner switch has cases for Pause and Complete only. Nothing matches, so it does nothing.", "no case for Cancel"),
        ("next = state;", "The break left the outer switch. No arrow was found.", "next = Running\n(unchanged)"),
        ("return false;", "", "returns false"),
        ("switch (state)", "Third call: a completed order. The outer switch has no case for Completed at all.", "state = Completed\ntrigger = Start"),
        ("next = state;", "It falls straight through to the same two lines. That is all a final state needs.", "next = Completed\nreturns false"),
    ]
    why = [
        "The outer `switch` is on the state because that is how the diagram is drawn and read: stand on a box, look at the arrows leaving it. Each `case` block is one box.",
        "An inner `switch` with no matching `case` and no `default` simply does nothing. That is used on purpose here: 'not in the table' needs no code.",
        "`Completed` and `Cancelled` have no `case`. Adding a state to the enum without adding a case makes it a final state, which is the safe default: a forgotten state refuses everything.",
        "The method assigns `next` on every path, as the compiler demands for an `out` parameter. On refusal it is the unchanged state, so a caller that ignores the `bool` still cannot move the order by accident.",
        "No `default: throw`. Asking 'may I?' is not an error. `TryNext` is used to grey out buttons and to validate requests, and both ask about moves that are not allowed all the time.",
        "The function is pure: no fields, no clock, no database. The test that walks all 36 pairs of state and trigger takes microseconds, and the function can be called from anywhere without setup.",
    ]


class S26E1b(Sol):
    title = "26 · Solution 1b · OrderStateMachine.Next"
    goal = "Traced with (Released, Start), then with (Completed, Start)"
    module, anchor = "26", "public static OrderState Next"
    steps = [
        ("OrderState next;", "A variable for TryNext to fill in. C# 7.3 also allows 'out var next' inline.", ""),
        ("!TryNext(state, trigger, out next)", "Ask the one table.", "Released + Start:\ntrue, next = Running"),
        ("return next;", "", "returns Running"),
        ("!TryNext(state, trigger, out next)", "Second call. The table says no.", "Completed + Start:\nfalse"),
        ("throw new InvalidTransitionException", "For this caller a wrong trigger is an error. The exception carries both values.", '"Cannot Start an order\n that is Completed."'),
    ]
    why = [
        "There is still exactly one table. `Next` is three lines on top of `TryNext`, the same pairing as `int.Parse` and `int.TryParse`.",
        "Two entry points because there are two kinds of caller. A screen asks 'may I?' (`TryNext`). A message handler that receives 'Start' for a completed order has found a real problem and wants it to surface (`Next`).",
        "The exception has `State` and `Trigger` properties, not just a message. Code that catches it can log them as fields or answer an API call with 409 Conflict and a body that says exactly what was refused.",
    ]


class S26E2(Sol):
    title = "26 · Solution 2 · OrderWorkflow.Fire"
    goal = "Traced with Complete on a running order with 99 of 100 parts, then with 100 of 100"
    module, anchor = "26", "public static void Fire"
    steps = [
        ("order == null", "Refuse nonsense first.", "order = PO-1"),
        ("OrderRules.Next(order.State, trigger)", "Question one, to the table: does this move exist?", "Running + Complete\nnext = Completed"),
        ("next == null", "A nullable enum: a state, or null for 'no such arrow'.", "not null: carry on"),
        ("switch (trigger)", "Question two, the guards for this trigger.", "trigger = Complete"),
        ("order.ProducedQuantity < order.PlannedQuantity", "All parts produced?", "99 < 100: true"),
        ("throw new GuardFailedException(order.OrderNo + \" has produced", "The throw ends the method. Nothing below it has run, so the order is untouched.", '"PO-1 has produced\n 99 of 100."'),
        ("order.ProducedQuantity < order.PlannedQuantity", "Second call, one part later.", "100 < 100: false"),
        ("order.History.Add", "Every check has passed. Now the changes. The history line first, while order.State is still the OLD state.", "Running -Complete->\nCompleted, 06:00"),
        ("order.State = next.Value", "Last of all, the state itself.", "State = Completed"),
    ]
    why = [
        "Table first, guards second. For 'Complete' on a planned order the helpful error is 'you cannot complete a planned order', not '0 of 100 produced'. The more fundamental refusal wins.",
        "All checks come before the first change. There is no line at which an exception can leave the order half changed, so the method needs no cleanup code and no transaction of its own.",
        "The history line is added before the state is overwritten because it needs the old state as `From`. Swap the two lines and every history entry says 'Completed to Completed'.",
        "Two exception types: `InvalidTransitionException` means the caller is confused about the life cycle; `GuardFailedException` means the order is not ready yet. An API maps the first to 409 Conflict and the second to 422 with the message for the user.",
        "Guard messages name the order and the numbers. They are read by planners and operators, and 'guard failed' sends them to you instead of to the missing part.",
        "The guards are a `switch` on the trigger here because there are three. When they grow, give each transition its own small guard function and keep `Fire` as short as it is now.",
        "`now` is a parameter. The method never asks the system clock, so a test can assert the exact timestamp in the history.",
    ]


class S26E3(Sol):
    title = "26 · Solution 3 · OrderTransitions.Apply"
    goal = "Traced with Cancel on a released order, while the operator starts it in between"
    module, anchor = "26", "public OrderState Apply"
    steps = [
        ("for (var attempt = 1", "A bounded number of tries.", "attempt = 1 of 3"),
        ("_table.Read(orderNo)", "Read the row: state AND version.", "Released, version 1"),
        ("OrderRules.Next(row.State, trigger)", "Is Cancel allowed from what we just read?", "Released + Cancel\nnext = Cancelled"),
        ("_table.TryUpdate(orderNo, row.Version", "Write, but only if the row is still version 1. Meanwhile the operator pressed Start.", "row is now\nRunning, version 2\nTryUpdate: false"),
        ("for (var attempt = 1", "No row was changed. Nothing to clean up: go round again.", "attempt = 2 of 3"),
        ("_table.Read(orderNo)", "Read again. Everything we knew is out of date.", "Running, version 2"),
        ("OrderRules.Next(row.State, trigger)", "Decide again, with the fresh state.", "Running + Cancel\nnext = null"),
        ("throw new InvalidTransitionException", "A running order cannot be cancelled. The planner is told so.", '"Cannot Cancel an order\n that is Running."'),
        ("throw new ConcurrencyException", "Only reached when the row changed on every single attempt.", "not reached here"),
    ]
    why = [
        "The read is inside the loop. A retry that reuses the first read would send the same stale version again and fail the same way three times.",
        "After a conflict the *decision* is repeated, not only the write. The state may have moved to one from which the trigger is no longer allowed, exactly as in this trace.",
        "`TryUpdate` is one SQL statement: `UPDATE ... WHERE OrderNo = @no AND Version = @expected`. The database checks and writes in one atomic step; your code only looks at whether a row was affected.",
        "No lock is held between the read and the write. When nobody interferes, which is almost always, this costs one read and one update and nobody ever waits.",
        "The attempts are limited. A row that changes every time you look means something is hammering it, and a clear `ConcurrencyException` is more useful than a loop that never ends.",
        "With Entity Framework the same pattern is a `[Timestamp]` property and a `catch (DbUpdateConcurrencyException)` around `SaveChanges`, followed by reloading the entity and deciding again.",
    ]


class S26E4(Sol):
    title = "26 · Solution 4 · CheckpointRunner.RunAsync"
    goal = "Traced with steps reserve, print, confirm. The process dies during 'confirm'"
    module, anchor = "26", "public async Task RunAsync"
    steps = [
        ("_table.Load(instanceId)", "Always start from the table. Here: a fresh instance.", "Status = Running\nStepIndex = 0"),
        ("instance.Status == WorkflowStatus.Running", "Keep going while the instance says it is not finished.", "true"),
        ("_steps[instance.StepIndex]", "The next step is whatever the ROW says, not a counter of our own.", "step = reserve"),
        ("await step.ExecuteAsync", "Do the work.", "reserve: done"),
        ("instance.StepIndex++", "Move the position on, in our copy.", "StepIndex = 1"),
        ("_table.Save(instance)", "The checkpoint. Only now does the table know.", "table: StepIndex = 1"),
        ("_table.Save(instance)", "Round two: 'print' runs, and its checkpoint is written.", "table: StepIndex = 2"),
        ("await step.ExecuteAsync", "Round three: 'confirm' throws. Nothing catches it. This run is over.", "table still says\nStepIndex = 2"),
        ("_table.Load(instanceId)", "A NEW process calls RunAsync. It loads the row.", "Status = Running\nStepIndex = 2"),
        ("_steps[instance.StepIndex]", "It goes straight to 'confirm'. 'reserve' and 'print' are never touched again.", "step = confirm"),
        ("instance.StepIndex == _steps.Count", "That was the last step.", "3 == 3\nStatus = Completed"),
        ("_table.Save(instance)", "The final checkpoint ends the loop.", "table: Completed"),
    ]
    why = [
        "There is no `for (var i = 0; ...)`. The position lives in the row and is read from the row. A counter in a local variable is precisely the thing that does not survive a restart.",
        "The save comes *after* the step. If the process dies between the two, the step runs again on resume: at least once. Saving before the step would risk skipping it: at most once. A repeated step can be made harmless; a skipped one cannot be detected.",
        "That is why `StepContext.IdempotencyKey` is built from the instance id and the step name. It is the same on every execution, and the system on the other side uses it to recognise the repeat (module 24).",
        "No `try`/`catch`. In this exercise an exception stands for the process dying, and the table must then show the last checkpoint. Exercise 5 handles a failing step properly.",
        "`Completed` is set in the same save as the last step's checkpoint. Two saves would leave a window in which all steps are done and the status still says `Running`.",
        "One save per step is the price: a small write to one row. For steps that call other systems this is nothing next to the call itself.",
    ]


class S26E5(Sol):
    title = "26 · Solution 5 · StepExecutor.ExecuteAsync"
    goal = "Traced with a failure (attempt 1 of 4), then a success that asks for a 30 minute wait"
    module, anchor = "26", "public async Task ExecuteAsync"
    steps = [
        ("_steps[instance.StepIndex]", "One call, one step.", "step = apply coating\nAttempts = 0"),
        ("await step.ExecuteAsync", "The step is told that this is attempt 1. It throws.", "TimeoutException:\nMES did not answer"),
        ("instance.Attempts++", "Count the failure and keep the reason.", "Attempts = 1"),
        ("instance.Attempts >= _retry.MaxAttempts", "Out of attempts?", "1 >= 4: no"),
        ("_retry.DelayAfter(instance.Attempts)", "Not yet. Write down WHEN to try again. Then stop.", "RunAt = now + 10 s"),
        ("_table.Save(instance)", "The single save. The method returns; nothing waits in memory.", "saved"),
        ("await step.ExecuteAsync", "Ten seconds later the poller calls again. Attempt 2 works, and asks for a wait.", "Delay = 30 min"),
        ("instance.StepIndex++", "The step is done: move on and clear the failure bookkeeping.", "StepIndex = 1\nAttempts = 0"),
        ("instance.RunAt = now + result.Delay", "The durable timer: the next step is not due for 30 minutes.", "RunAt = now + 30 min"),
        ("instance.StepIndex == _steps.Count", "Not the last step, so the status stays Running.", "1 == 2: no"),
        ("instance.Status = WorkflowStatus.Compensating", "Had this been the 4th failure: give up, and let the undoing begin at once.", "not reached here"),
        ("_table.Save(instance)", "", "saved"),
    ]
    why = [
        "There is no `Task.Delay` and no loop. Every 'later' becomes a value in `RunAt`, and the method returns. A restart one second afterwards loses nothing, because nothing was held in memory.",
        "One column serves two purposes. After a failure `RunAt` is the retry time; after a success it is `now` plus whatever wait the step asked for. The poller does not need to know which.",
        "Count first, then compare: after `Attempts++` the value is the number of failures including this one, and `>= MaxAttempts` means the allowance is used up.",
        "On giving up, `StepIndex` is left alone. It says how many steps completed, which is exactly what the compensator needs. `Attempts` is reset so that the undo gets a fresh allowance.",
        "One `Save`, after the `try`/`catch`. Both outcomes change several fields; saving in one place means no path can forget one.",
        "`catch (Exception)` is right here, unusually. The engine cannot know which exceptions a step throws, and every failure of a step gets the same planned treatment. A step that wants no retries for a hopeless error should return a result that says so, which is a natural next feature.",
        "`now` is passed in. The tests move time forward by passing a later value, and the whole retry schedule is checked without a single real second of waiting.",
    ]


class S26E6(Sol):
    title = "26 · Solution 6 · Compensator.CompensateAsync"
    goal = "Traced with StepIndex 2 (reserve and book completed, confirm failed), over two calls"
    module, anchor = "26", "public async Task CompensateAsync"
    steps = [
        ("instance.StepIndex == 0", "Anything to undo?", "StepIndex = 2: yes"),
        ("_steps[instance.StepIndex - 1]", "The newest COMPLETED step. Not the one at StepIndex: that one failed.", "step = book machine"),
        ("await step.CompensateAsync", "Undo it. Same instance id and step name, so the same idempotency key as the step had.", "booking released"),
        ("instance.StepIndex--", "One fewer step to undo.", "StepIndex = 1"),
        ("instance.StepIndex == 0) instance.Status", "Not at the start yet.", "1 == 0: no"),
        ("_table.Save(instance)@2", "Checkpoint the undo. A restart here continues with 'reserve'.", "saved: StepIndex 1"),
        ("_steps[instance.StepIndex - 1]", "Second call, from the poller.", "step = reserve"),
        ("instance.StepIndex--", "", "StepIndex = 0"),
        ("instance.StepIndex == 0) instance.Status", "Everything is undone.", "Status = Failed"),
        ("instance.Status = WorkflowStatus.NeedsAttention", "Had the undo kept throwing: stop retrying and ask for a person.", "not reached here"),
    ]
    why = [
        "`StepIndex - 1`, never `StepIndex`. In status `Compensating` the index points at the step that failed, and a step that did not happen must not be undone.",
        "One step per call, then a save. This is module 25's saga with its `Stack` replaced by a number in a row, and that replacement is what lets a rollback survive a restart half way.",
        "It mirrors exercise 5 on purpose: `--` for `++`, `Failed` for `Completed`, `NeedsAttention` for `Compensating`. Forwards and backwards are the same machine running in two directions.",
        "`LastError` is not cleared when an undo succeeds. It still holds the reason the workflow failed in the first place, and that is what support needs to see on a `Failed` row.",
        "A failing undo is retried with the same backoff, and after the limit the status becomes `NeedsAttention`. It keeps `StepIndex`, so the row says precisely which steps are still not undone.",
        "The early return for `StepIndex == 0` covers a workflow whose very first step failed: nothing completed, so it goes to `Failed` without calling any compensation.",
    ]


class S26E7(Sol):
    title = "26 · Solution 7 · WorkflowPoller.RunDueAsync"
    goal = "Traced with wf-1 and wf-2 due, while another worker takes wf-2"
    module, anchor = "26", "public async Task<int> RunDueAsync"
    steps = [
        ("var advanced = 0", "Count what this round achieves.", "advanced = 0"),
        ("_table.FindDue(now, _batchSize)", "Still going, RunAt reached, not claimed. Oldest first, at most one batch.", "wf-1, wf-2"),
        ("_table.TryClaim(id, _worker, now, _lease)", "Put our name on wf-1, for a limited time.", "wf-1: claimed by A\nuntil now + 2 min"),
        ("_table.Load(id)", "Load AFTER the claim. Nobody else can change it now.", "wf-1, StepIndex 3"),
        ("await _advance(instance, now)", "Execute or compensate one step. Failures of the step are handled in there.", "one step done"),
        ("advanced++", "", "advanced = 1"),
        ("_table.Release(id, _worker)", "Give the row back at once. If it is due again, the next round takes it.", "wf-1: free"),
        ("_table.TryClaim(id, _worker, now, _lease)", "wf-2: worker B claimed it a moment ago.", "false"),
        ("continue", "Not ours. Skip it without a word.", ""),
        ("catch (Exception)", "Had advance thrown: no release, no count. The lease runs out on its own.", "not reached here"),
        ("return advanced", "", "returns 1"),
    ]
    why = [
        "`FindDue` and `TryClaim` are two steps, and another worker can get in between. `TryClaim` is the one that decides, atomically, in the database. `FindDue` is only a list of candidates.",
        "The instance is loaded after the claim. Loading before it could hand `_advance` a copy that another worker has already moved on.",
        "The release is inside the `try`, after the work, and not in a `finally`. After an unexpected exception the claim stays, which gives a broken instance a pause of one lease before anyone touches it again, instead of a tight failure loop.",
        "The empty `catch` is deliberate and commented. A real implementation logs there. It must not rethrow: the other due instances are healthy and waiting.",
        "A lease instead of a lock: it has an end time, so a worker that dies cannot block a row for ever, and nobody has to detect that it died.",
        "One step per instance per round. A long workflow cannot starve the short ones, and a restart never loses more than the one step that was in flight.",
        "`_advance` is a function passed in. The poller knows about claiming and scheduling and nothing about steps, which is why the same class drives both the executor and the compensator.",
    ]
