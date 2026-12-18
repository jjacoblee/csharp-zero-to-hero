# 26 · State machines and durable workflows

**Level:** advanced · **Time:** 6–7 hours · **Prerequisites:** 04, 06, 22, 24, 25 (10 or 21 help)

> **Who this is for:** your code runs things that take longer than one request: an order that
> lives for days, a changeover with six steps in four systems, "wait 30 minutes, then inspect".
> Servers restart in the middle of all of them. This module gives such work a **memory**: state
> machines for things that have a life cycle, and a small **durable workflow engine** that
> survives crashes, built from a table, a loop and the ideas of modules 24 and 25. No framework,
> no extra server, and it runs on .NET Framework.

<!-- real-world:start -->
## Real-world example

**The situation.** A three-hour curing batch is half done when the server reboots for Windows
updates. The program kept the batch's progress in memory.

**What goes wrong.** After the restart the program has no idea where it was. It either starts the
batch again (the first step runs twice and adds a second dose) or forgets it (the parts stay in the
oven). Status values live in strings, and any screen can set any status.

**The solved pattern.** **Allowed moves in a table, progress in the database, timers as rows.** A
state machine lists which status can follow which, and under what condition. Each step records that
it finished, so a restart resumes at the next step. "Wait 30 minutes" is a row with a due time that
a poller picks up. Steps are safe to repeat, and failed work is undone in reverse. Temporal and
Azure Durable Functions package this; here you build it in plain .NET. Exercises 1 to 3 are the
state machine, 4 to 7 the durable workflow.

**Interview version:** "Draw a state diagram for a traffic light."
**Job version:** a batch that survives a reboot halfway through and picks up exactly where it
stopped.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

### Part one: things with a life cycle

A production order is not just data. It is somewhere in its **life**: planned, released to the
shop floor, running, paused, completed, or cancelled. What you are allowed to do with it depends
on where it is. You cannot start an order that was never released, and you cannot cancel one
that is already completed.

A **state machine** writes that down once, as a picture you can read:

```mermaid
stateDiagram-v2
    [*] --> Planned
    Planned --> Released : Release
    Planned --> Cancelled : Cancel
    Released --> Running : Start
    Released --> Cancelled : Cancel
    Running --> Paused : Pause
    Paused --> Running : Resume
    Paused --> Cancelled : Cancel
    Running --> Completed : Complete
    Completed --> [*]
    Cancelled --> [*]
```

The boxes are **states**. The arrows are **transitions**, each named after the **trigger** that
causes it. Everything that is not an arrow is forbidden, without anyone having to list it. In
code the picture becomes one function: *given this state and this trigger, what is the next
state, if any?* Every screen, API and message handler asks that one function, so they cannot
disagree.

Some arrows have a condition attached: *Complete* is only allowed when all parts are produced.
Such a condition is called a **guard**.

### Part two: work that must survive a restart

Now a different problem. Starting an order takes several steps in several systems:

1. reserve the material in the warehouse system,
2. book the machine,
3. print the labels,
4. confirm the start to the ERP.

Written as four lines of code one after another, this works until the server restarts after
line 2. Where was "we have done two of four" stored? In the memory of a process that no longer
exists. After the restart nobody knows the order is half started.

**Durable execution** means: the progress is written to a database after every step, so that
*any* process can continue the work later.

```mermaid
sequenceDiagram
    participant W as Worker (process 1)
    participant T as Workflows table
    participant W2 as Worker (process 2, after the restart)
    W->>T: load wf-1 (next step: 0)
    W->>W: step 0, reserve material
    W->>T: save: next step 1
    W->>W: step 1, book machine
    W->>T: save: next step 2
    Note over W: the server restarts here
    W2->>T: load wf-1 (next step: 2)
    W2->>W2: step 2, print labels
    W2->>T: save: next step 3
    W2->>W2: step 3, confirm to ERP
    W2->>T: save: Completed
```

Each save is called a **checkpoint**. The row in the table is the workflow's memory. Three more
things are stored in the same row, and with them you have the whole engine:

- **A time, `RunAt`:** "do nothing with this row before 10:30". That one column is a timer that
  survives restarts ("let the coating cure for 30 minutes") *and* the waiting time between
  retries (module 24's backoff).
- **A counter, `Attempts`:** how often the current step has failed.
- **A status:** going forwards (`Running`), going backwards and undoing steps (`Compensating`,
  the saga of module 25), or finished.

A background job, the **poller**, asks the table every few seconds: *which rows are due now?* It
runs one step for each and saves the result.

```mermaid
flowchart LR
    P["Poller<br/>every few seconds"] --> Q["Which rows are due?<br/>RunAt &lt;= now"]
    Q --> C["Claim the row<br/>(so no second worker takes it)"]
    C --> S["Run ONE step"]
    S -->|worked| A["next step, RunAt = now<br/>(or now + wait)"]
    S -->|failed| R["Attempts + 1<br/>RunAt = now + backoff"]
    S -->|failed too often| U["Status = Compensating<br/>undo the steps, newest first"]
    A --> SV["Save the row"]
    R --> SV
    U --> SV
    SV --> P
```

One honest consequence: a step can run and the process can die *before* the checkpoint is
written. After the restart that step runs **again**. So every step must be **idempotent**
(module 24): running it twice has the effect of running it once.

### Key terms

| Term | Meaning |
|---|---|
| **state** | where something is in its life: `Planned`, `Running`, `Completed` |
| **trigger** | something that happens to it: `Release`, `Start`, `Cancel` |
| **transition** | one allowed move: in state A, trigger T leads to state B |
| **guard** | a condition on a transition: *Complete* only when all parts are produced |
| **final state** | a state with no way out: `Completed`, `Cancelled` |
| **optimistic concurrency** | write only if the row still has the version you read; otherwise read again |
| **workflow** | a fixed list of steps that belong together and may take minutes or days |
| **instance** | one run of a workflow (start order PO-1001), one row in the table |
| **checkpoint** | saving "how far have we got" after a step |
| **durable timer** | a wait stored as a time in the table, not as a sleeping thread |
| **lease** | a claim on a row that expires by itself: "mine until 10:32" |
| **poller** | the background job that asks the table for due rows |
| **compensation** | the action that undoes a completed step |
<!-- plain-words:end -->

> **On .NET Framework:** everything in this module is plain C# 7.3 and works unchanged. The
> poller is hosted in a **Windows service** with a `System.Threading.Timer` on Framework, and in
> a `BackgroundService` on modern .NET (module 29 builds both). The table is ordinary SQL Server,
> reached with ADO.NET, Dapper or EF6. Framework also ships **Windows Workflow Foundation**
> (`System.Activities`), which solves the same problem with a designer and XAML files; it was
> not carried over to modern .NET, so new code is better off with what you learn here.

## What you need

- Modules 04 (classes, enums), 06 (async), 22 (C# 7.3 on Framework).
- Module 24 (backoff, idempotency keys) and module 25 (sagas, compensation). This module gives
  both a database row to live in.
- No database server. `Support/` contains small in-memory stand-ins for the two tables, and the
  matching SQL is shown below.

## The short version, for experienced developers

- A state machine is a **function** `(state, trigger) -> next state or nothing`. Write it as a
  `switch` or as a dictionary. Keep it pure: no I/O, no clock, no database. Guards and side
  effects sit around it.
- Persist the state with a **version column** and `UPDATE ... WHERE Version = @read`. Zero rows
  affected means somebody else changed it: read again and re-evaluate the rules.
- A durable workflow is a row: `Status, StepIndex, Attempts, RunAt, LastError`, plus a lease
  (`LockedBy, LockedUntil`). Execute one step, save, repeat.
- `RunAt` is both the durable timer and the retry schedule. Nothing ever sleeps in memory.
- Steps run **at least once**. Give each one a stable idempotency key: `instanceId:stepName`.
- Failure for good flips the status to `Compensating`, and the same loop walks `StepIndex` back
  down, undoing one step per tick.
- Multiple workers are safe because of the lease, and crash-safe because the lease expires.

| You know (TypeScript / Node) | Here |
|---|---|
| a union type `'planned' \| 'released' \| ...` and a reducer | an `enum` and a `switch` |
| XState | the `Stateless` library, or thirty lines of your own |
| BullMQ delayed jobs, `attempts` and `backoff` options | `RunAt` and `Attempts` columns and a poller |
| Temporal's TypeScript SDK | the same concept; this module builds the core by hand |

## State machines: switch, table, or library?

| | `switch` (exercise 1) | Dictionary (in `Support/Orders.cs`) | Library (`Stateless`) |
|---|---|---|---|
| Reads like | code | data | a fluent configuration |
| Good when | few states, rules rarely change | rules come from configuration, or you want to print them | you need hierarchies, entry and exit actions, diagrams |
| Watch out for | a forgotten `case` | nothing checks it at compile time | one more dependency for a small job |

All three are the same idea. What matters is that there is **one** of them, that it is pure, and
that nobody sets the state with a plain assignment anywhere else.

## The state in SQL Server

```sql
CREATE TABLE dbo.Orders (
    OrderNo  nvarchar(20) NOT NULL PRIMARY KEY,
    State    varchar(20)  NOT NULL,          -- store the NAME, not the enum's number
    RowVer   rowversion   NOT NULL           -- SQL Server changes this on every update
);

-- Exercise 3's TryUpdate:
UPDATE dbo.Orders
SET    State = @newState
WHERE  OrderNo = @orderNo AND RowVer = @rowVerYouRead;
-- @@ROWCOUNT = 0: somebody was faster. Read again.
```

With Entity Framework (6 or Core) mark the property with `[Timestamp]`. `SaveChanges` then adds
that `WHERE` for you and throws `DbUpdateConcurrencyException` when no row matched.

Store the state as text. `3` in a table means nothing to the person reading it at night, and it
silently changes meaning when somebody inserts a new enum member in the middle.

## The workflow table in SQL Server

```sql
CREATE TABLE dbo.Workflows (
    Id          nvarchar(50)  NOT NULL PRIMARY KEY,
    Definition  varchar(50)   NOT NULL,      -- which list of steps: 'StartOrder'
    Status      varchar(20)   NOT NULL,      -- Running, Completed, Compensating, Failed, NeedsAttention
    StepIndex   int           NOT NULL,
    Attempts    int           NOT NULL,
    RunAt       datetime2     NOT NULL,      -- UTC
    LastError   nvarchar(max) NULL,
    Data        nvarchar(max) NULL,          -- the workflow's input and results, as JSON
    LockedBy    nvarchar(50)  NULL,
    LockedUntil datetime2     NULL
);
CREATE INDEX IX_Workflows_Due ON dbo.Workflows (RunAt) WHERE Status IN ('Running', 'Compensating');

-- Exercise 7's FindDue and TryClaim as ONE statement: find due rows, claim them, return them.
WITH due AS (
    SELECT TOP (@batchSize) *
    FROM   dbo.Workflows WITH (UPDLOCK, READPAST, ROWLOCK)
    WHERE  Status IN ('Running', 'Compensating')
      AND  RunAt <= @now
      AND  (LockedUntil IS NULL OR LockedUntil <= @now)
    ORDER BY RunAt
)
UPDATE due
SET    LockedBy = @worker, LockedUntil = DATEADD(SECOND, @leaseSeconds, @now)
OUTPUT inserted.Id, inserted.Status, inserted.StepIndex, inserted.Attempts;
```

`READPAST` makes a second worker skip rows the first one is busy claiming, so two workers never
wait for each other. The exercises use two separate calls (`FindDue`, then `TryClaim`) so that
you can see why the claim is needed.

## How the professionals package this

You have probably heard of **Temporal**. It, **Azure Durable Functions** (built on the Durable
Task Framework), **MassTransit** sagas, **Elsa** and **Workflow Core** all solve the problem of
this module, with far more comfort: you write the workflow as ordinary code, and the product
stores the progress, timers and retries for you. Underneath there is what you build here: a
persisted record per instance, steps that may run more than once, timers kept in storage, and
workers that claim work with a lease.

Two reasons to build it by hand once. First, you may not be allowed a new server or cloud
service in a plant, and a table plus a Windows service is something every site can run. Second,
when you do use one of those products, their rules ("workflow code must be deterministic",
"activities must be idempotent") stop being folklore. Before choosing one for a Framework code
base, check which .NET versions its current release supports.

## Run it

```bash
make examples M=26     # Windows: .\course examples 26    the tour in Examples/WorkflowTour.cs
make test M=26         # Windows: .\course test 26        your exercises
make solutions M=26    # Windows: .\course solutions 26   the reference solutions
```

Read `Examples/WorkflowTour.cs` first. It builds an impossible order out of three flags, prints
the transition table as a diagram, loses an update, loses the progress of a loop in a crash,
compares a timer in memory with a time in a table, runs a step twice with one effect, and lets
two workers fight over a row.

## Exercises, step by step

The files are in `Exercises/`. Everything is C# 7.3, and on Windows every test runs on .NET
Framework 4.8 and on .NET 10.

Exercises 1 to 3 are the **state machine**: the table, the guards, and storing the state safely.
Exercises 4 to 7 are the **workflow engine**, one part at a time: checkpoints, then retries and
timers, then undoing, then the poller. The last two tests of exercise 7 run the whole engine and
need exercises 5, 6 and 7 together.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

Read `Support/Workflows.cs` once before exercise 4. The things to take from it: a
`WorkflowInstance` is one row; `table.Load(id)` gives you a **copy**, and nothing is remembered
until you `table.Save(instance)`; a step is anything with `ExecuteAsync` and `CompensateAsync`.

Every method that needs the time gets it as a parameter, `DateTime now` (UTC). Never call
`DateTime.UtcNow` inside. That is what lets a test say "30 minutes later" without waiting.

### Exercise 1 · The table of allowed moves: `OrderStateMachine.TryNext` and `Next`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Turn the diagram at the top of this page into code: one function that knows every arrow, and
nothing else. File: `Exercises/OrderStateMachine.cs`.

**New ideas you will use**

- `enum OrderState` and `enum OrderTrigger` (in `Support/Orders.cs`): closed lists of names.
- A `switch` inside a `switch`: the outer one on the state, the inner one on the trigger.
- An `out` parameter: `bool TryNext(state, trigger, out OrderState next)` answers two things at once, "is it allowed" and "where does it lead". You know the shape from `int.TryParse`.
- Every path through a method must assign an `out` parameter before returning.

**A plan in plain words**

1. `switch (state)`, with one `case` per state that has arrows going out.
2. Inside each, `switch (trigger)` with one `case` per arrow: set `next`, `return true`.
3. After the outer switch: nothing matched. Set `next = state` and `return false`.
4. `Next`: call `TryNext`. If it says no, throw `InvalidTransitionException(state, trigger)`. Otherwise return what it gave you.

<details>
<summary>Hint 1</summary>

```csharp
case OrderState.Planned:
    switch (trigger)
    {
        case OrderTrigger.Release: next = OrderState.Released; return true;
        case OrderTrigger.Cancel: next = OrderState.Cancelled; return true;
    }

    break;
```

</details>

<details>
<summary>Hint 2</summary>

`Completed` and `Cancelled` need no `case` at all. They fall through to the two lines at the
end, which is exactly what "final state" means.

</details>

**Common mistakes**

- Writing the table a second time in `Next`. Two tables drift apart with the first change.
- Thinking in triggers ("what does Cancel do?") instead of states. Start from the state: the picture is drawn that way, and so is the code.
- Adding a `default:` that throws. `TryNext` must answer "no" quietly; only `Next` throws.
- Putting conditions like "only if material is there" in here. This function knows the *shape* of the life cycle and nothing about a particular order. Conditions are exercise 2.

**Check it:** `make test M=26 EX=1` &nbsp;·&nbsp; Windows: `.\course test 26 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Allowed here, but allowed now? `OrderWorkflow.Fire`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Apply a trigger to a real order. The table says whether the move exists; **guards** say whether
this order may make it right now; and every move leaves a line in the order's history. File:
`Exercises/OrderWorkflow.cs`.

**New ideas you will use**

- `OrderRules.Next(state, trigger)` returns `OrderState?`, a *nullable* enum: either a state or `null`. Read the state out with `.Value` once you know it is not null.
- Two different exceptions for two different problems: `InvalidTransitionException` (never possible from this state) and `GuardFailedException` (possible, but a condition is not met).
- Check everything first, change things last. An exception half way must not leave a half-changed order.
- `order.History.Add(new Transition(from, trigger, to, now))`.

**A plan in plain words**

1. Refuse a `null` order.
2. Ask `OrderRules.Next`. `null` means throw `InvalidTransitionException`.
3. `switch (trigger)` for the guards: Release needs a planned quantity above zero and material at the line. Complete needs produced at least planned. Cancel needs produced equal to zero.
4. Only now: add the history line (with the *old* state as `From`), then set the new state.

<details>
<summary>Hint 1</summary>

```csharp
var next = OrderRules.Next(order.State, trigger);
if (next == null) throw new InvalidTransitionException(order.State, trigger);
```

</details>

<details>
<summary>Hint 2</summary>

Add the history line **before** you overwrite `order.State`, or `From` and `To` will be the same.

</details>

**Common mistakes**

- Checking the guards before the table. For "Complete" on a planned order the useful message is "you cannot complete a planned order", not "0 of 100 produced". One test checks the order of the checks.
- Changing the state and then checking a guard. The exception arrives too late; the order is already changed.
- A guard message like "Guard failed". A planner reads this. Say which order, and what is missing.
- Forgetting the history. In a regulated plant "who moved this order, and when" is not optional, and it can only be recorded at the one place every change passes through.

**Check it:** `make test M=26 EX=2` &nbsp;·&nbsp; Windows: `.\course test 26 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · Two people, one order: `OrderTransitions.Apply`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

The state now lives in a table that other users and services change too. Between your read and
your write, the order can move. Make the write notice. File: `Exercises/OrderTransitions.cs`.

**New ideas you will use**

- `_table.Read(orderNo)` gives an `OrderRow` with `State` and `Version`, or `null`.
- `_table.TryUpdate(orderNo, expectedVersion, newState)` writes **only if** the row still has that version, and returns whether it did. This is **optimistic concurrency**: no locks, just a check at the moment of writing.
- A `for` loop with a limited number of attempts, and a `return` from inside it on success.
- After a conflict, **everything** you know about the row is out of date, including whether the trigger is still allowed.

**A plan in plain words**

1. Loop from attempt 1 to `_maxAttempts`.
2. Read the row. Not there: `KeyNotFoundException`.
3. Ask `OrderRules.Next` with the state *you just read*. `null`: `InvalidTransitionException`.
4. `TryUpdate` with the version you just read. `true`: return the new state.
5. `false`: do nothing special. The loop goes round and reads again.
6. After the loop: `ConcurrencyException`.

<details>
<summary>Hint 1</summary>

The read belongs **inside** the loop. If you read once before the loop, every retry uses the
same stale version and fails the same way.

</details>

<details>
<summary>Hint 2</summary>

```csharp
if (_table.TryUpdate(orderNo, row.Version, next.Value)) return next.Value;
```

</details>

**Common mistakes**

- Retrying the update with the new version but the old decision. The planner wanted to cancel a *released* order; it is *running* now, and cancelling it is not allowed any more. Re-read, then re-decide.
- Retrying for ever. If the row changes every time, something is wrong; say so after a few attempts.
- "We have few users, this cannot happen." Users are the smallest part of it. The MES reports a start in the same second in which the ERP sends a change, every day.
- Reaching for a lock (`SELECT ... WITH (UPDLOCK)` and a long transaction) first. It works, and it makes everyone wait. The version check costs nothing when there is no conflict, which is nearly always.

**Check it:** `make test M=26 EX=3` &nbsp;·&nbsp; Windows: `.\course test 26 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · Remember how far you got: `CheckpointRunner.RunAsync`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

The smallest durable workflow: run the steps in order and save the position after each one, so
that a new process can continue after a crash. File: `Exercises/CheckpointRunner.cs`.

**New ideas you will use**

- `_table.Load(id)` gives a copy of the row; `_table.Save(instance)` writes it back. That save is the **checkpoint**.
- `instance.StepIndex` is the number of the **next** step to execute. Steps below it are complete.
- `await step.ExecuteAsync(new StepContext(instance.Id, step.Name, 1))`.
- In this exercise an exception plays the role of a power cut. You do **not** catch it.

**A plan in plain words**

1. Load the instance.
2. While its status is `Running`:
3. Take the step at `StepIndex` and execute it.
4. Add 1 to `StepIndex`. If that was the last step, set the status to `Completed`.
5. Save.

<details>
<summary>Hint 1</summary>

The loop condition is the status, not a counter of your own. A `for (var i = 0; ...)` starts at
zero after a restart, which is exactly the bug this exercise removes.

</details>

<details>
<summary>Hint 2</summary>

```csharp
instance.StepIndex++;
if (instance.StepIndex == _steps.Count) instance.Status = WorkflowStatus.Completed;
_table.Save(instance);
```

</details>

**Common mistakes**

- Saving once at the end. Then a crash loses everything, and you have built the loop from the examples tour with extra steps.
- Saving **before** the step ("about to do step 2"). After a crash you cannot tell whether step 2 happened, and you would skip it. Saving afterwards means a step may run twice but is never skipped, and twice is the case you can make harmless.
- Catching exceptions "to be safe". Here that would mark a step as done that did not finish.
- Assuming a fresh instance. One test starts at step 1, and one hands you an instance that is already completed.

**Check it:** `make test M=26 EX=4` &nbsp;·&nbsp; Windows: `.\course test 26 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · Later is a time in a table: `StepExecutor.ExecuteAsync`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Execute **one** step and write down what happens next: carry on, wait until a certain time, try
again at a certain time, or give up and start undoing. No `Task.Delay` anywhere. File:
`Exercises/StepExecutor.cs`.

**New ideas you will use**

- `instance.RunAt`: nobody touches the instance before this time. Setting it is how you "wait".
- A step answers with a `StepResult`. `result.Delay` is zero for "carry on", or a time span for "the next step must wait this long" (a **durable timer**).
- `_retry.DelayAfter(failures)`: module 24's exponential backoff, given to you. `_retry.MaxAttempts` is the limit.
- `try` / `catch (Exception error)` around the step, and **one** `Save` after both.
- `new StepContext(instance.Id, step.Name, instance.Attempts + 1)`: the step is told which attempt this is.

**A plan in plain words**

1. Take the step at `instance.StepIndex`.
2. `try`: execute it. Then `StepIndex + 1`, `Attempts = 0`, `LastError = null`, `RunAt = now + result.Delay`. Last step done: status `Completed`.
3. `catch`: `Attempts + 1`, `LastError = error.Message`.
4. Still in the `catch`: if `Attempts` has reached `MaxAttempts`, give up: status `Compensating`, `Attempts = 0`, `RunAt = now`. Otherwise `RunAt = now + _retry.DelayAfter(instance.Attempts)`.
5. After the `try`/`catch`: save.

<details>
<summary>Hint 1</summary>

Count first, then decide: `instance.Attempts++;` and afterwards `if (instance.Attempts >= _retry.MaxAttempts)`.
With four attempts allowed and three failures stored, this failure is the fourth and last.

</details>

<details>
<summary>Hint 2</summary>

When giving up, leave `StepIndex` alone. It says "steps below this number completed", and that
is exactly what the undoing in exercise 6 needs to know.

</details>

**Common mistakes**

- `await Task.Delay(...)` for the retry or the timer. It works in the test of a demo and is gone with the next deployment. Store the time and return.
- A loop that keeps going to the next step. This method does one step. The poller calls it again, immediately if `RunAt` is `now`. That is what keeps one long workflow from starving all the others.
- Saving inside the `try` and again inside the `catch`. Two places to forget one field. One save at the end.
- Leaving `Attempts` at its old value after a success. The *next* step would start with three failures it never had.
- Letting the step's exception escape. A failed step is an expected event with a planned answer, not an error of the engine.

**Check it:** `make test M=26 EX=5` &nbsp;·&nbsp; Windows: `.\course test 26 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · Undo that survives a restart: `Compensator.CompensateAsync`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

Module 25's saga kept its list of completed steps in memory. Here the list **is** the row:
`StepIndex` says how many steps completed. Undo one per call, newest first, and save after each.
File: `Exercises/Compensator.cs`.

**New ideas you will use**

- In status `Compensating`, steps `0` to `StepIndex - 1` completed. The step **at** `StepIndex` is the one that failed, and it is not undone.
- `await step.CompensateAsync(new StepContext(...))` with the same instance id and step name, so it gets the same idempotency key the step had.
- Status `Failed` means: did not succeed, and everything was undone cleanly. `NeedsAttention` means: an undo keeps failing and a person must look.

**A plan in plain words**

1. `StepIndex` is 0: nothing to undo. Status `Failed`, save, return.
2. Take the step at `StepIndex - 1`.
3. `try`: compensate it. Then `StepIndex - 1`, `Attempts = 0`, `RunAt = now`. Reached 0: status `Failed`.
4. `catch`: `Attempts + 1`, `LastError`. Reached `MaxAttempts`: status `NeedsAttention`. Otherwise `RunAt = now + _retry.DelayAfter(instance.Attempts)`.
5. Save.

<details>
<summary>Hint 1</summary>

```csharp
var step = _steps[instance.StepIndex - 1];
```

</details>

<details>
<summary>Hint 2</summary>

It is exercise 5 running backwards: `StepIndex--` where that had `StepIndex++`, `Failed` where
that had `Completed`, `NeedsAttention` where that had `Compensating`.

</details>

**Common mistakes**

- Undoing the step at `StepIndex`. That one never completed. Undoing something that did not happen is how stock goes negative.
- Undoing everything in one call. Then a crash in the middle loses the progress of the undo, and the first compensations run again.
- Giving up on an undo silently. A half-undone workflow that nobody is told about is the worst outcome in this module: material stays reserved for an order that does not exist. `NeedsAttention` exists to be alerted on.
- Overwriting `LastError` on success. It still holds the reason the *workflow* failed, which is the first thing support will ask for.

**Check it:** `make test M=26 EX=6` &nbsp;·&nbsp; Windows: `.\course test 26 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

### Exercise 7 · The heartbeat: `WorkflowPoller.RunDueAsync`

![Animated explanation of exercise 7](media/ex7.gif)

<sub>Too fast? [Open the same clip as a video](media/ex7.mp4) that you can pause and step through.</sub>

The loop that drives everything. Every few seconds: which instances are due, claim each one,
advance it by one step, let it go. Safe with two workers, and safe when one of them dies. File:
`Exercises/WorkflowPoller.cs`.

**New ideas you will use**

- `_table.FindDue(now, _batchSize)`: ids of instances that are still going, whose `RunAt` has come, and that nobody holds.
- `_table.TryClaim(id, _worker, now, _lease)`: puts your name on the row for a limited time. `false` means another worker was faster.
- `_table.Release(id, _worker)`: gives it back early.
- `_advance`: a function passed in through the constructor (`Func<WorkflowInstance, DateTime, Task>`). You call it with `await _advance(instance, now)`. The tests pass in whatever they need; the real engine passes "execute or compensate one step".
- A **lease** is a lock with an expiry time. If the holder dies, nobody has to clean up.

**A plan in plain words**

1. Start a counter at 0.
2. For each id that `FindDue` returns:
3. Try to claim it. No luck: `continue`.
4. `try`: load the instance, `await _advance(instance, now)`, count it, release the claim.
5. `catch (Exception)`: do nothing. No release, no count. Carry on with the next id.
6. Return the counter.

<details>
<summary>Hint 1</summary>

Load **after** claiming. Between `FindDue` and your claim, another worker may have advanced the
instance and released it. Once you hold the claim, what you load cannot change under you.

</details>

<details>
<summary>Hint 2</summary>

```csharp
if (!_table.TryClaim(id, _worker, now, _lease)) continue;
```

</details>

**Common mistakes**

- No claim, "because we only run one service". Then someone starts a second one for a test, or the old one has not quite stopped during a deployment, and every step runs twice at the same moment.
- Releasing in a `finally`. After an unexpected exception the instance would be due again at once, fail again at once, and spin in a tight loop. Leaving the claim gives it a built-in pause of one lease.
- Letting one exception end the round. The other instances are fine and are waiting.
- A lease shorter than the slowest step. The claim expires while the step is still running and a second worker starts the same step. Choose the lease generously, and make steps idempotent anyway.

**Check it:** `make test M=26 EX=7` &nbsp;·&nbsp; Windows: `.\course test 26 7`

**Solution explained:** passed, or truly stuck? [Watch exercise 7 solved line by line](Solutions/README.md#exercise-7).

---

## Things a senior would point out

- **The state column is the truth, so guard every write to it.** One function decides
  transitions, one method applies them, and nobody else assigns the field. A single
  `order.State = OrderState.Completed` in a "quick fix" script undoes the whole design.
- **Model what the business says, not what the screen needs.** "Paused" and "Waiting for
  material" may look the same on a dashboard and are different states with different ways out.
  Draw the diagram with the people who run the line before writing any code.
- **Keep an order's state and a machine's state apart.** The order is `Running`; the machine is
  `Producing`, `Idle`, `Down` or `Changeover`. They change for different reasons, at different
  speeds, and are owned by different systems. One machine with every combination is how you get
  forty states nobody can draw.
- **At least once is the contract, so design every step for it.** Pass the idempotency key to
  the system you call. Where that system cannot take one, make the step check first ("is this
  reservation already there?") or use absolute values (module 24).
- **A step should do one external thing.** If a step reserves material *and* prints a label, a
  failure after the first half retries both. Two steps, two checkpoints.
- **Changing a workflow that has instances in flight is the hard part.** `StepIndex = 2` means
  something different after you insert a step at the front. Add steps at the end, or store a
  version of the definition with each instance and let old instances finish on the old list.
  Every workflow product has the same problem and its own rules for it.
- **Keep the row small and the history separate.** The row is read and written constantly.
  Put what happened (step started, step failed, retried) into a second, append-only table. That
  history is also your audit trail and the first thing you will want when something is stuck.
- **Watch three numbers.** Instances in `NeedsAttention` (alert at once), the age of the oldest
  due row (the poller is behind or dead), and failures per step (a system on the other side is
  unhealthy).
- **Polling is fine.** A query on an indexed `RunAt` every two seconds costs nearly nothing and
  is easy to reason about. If you need a faster start, wake the poller when a new instance is
  inserted, and keep the polling as the safety net.
- **Add jitter to the retry times in production** (module 24). After an outage of the ERP, a
  thousand instances with the same `RunAt` otherwise all call it in the same second.
- **Know when to stop building.** A table, a poller and a list of steps covers a surprising
  share of plant integrations. When you find yourself adding parallel branches, signals from
  outside, child workflows and a designer, that is the moment to look at the products listed
  above.

**Where next:** module 27 makes all of this fast when there is a lot of it: batching, chunking,
caching and loaders.
