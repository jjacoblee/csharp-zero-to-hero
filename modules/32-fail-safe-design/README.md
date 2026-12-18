# 32 · Fail-safe design for software that touches machines

**Level:** advanced · **Time:** 4–5 hours · **Prerequisites:** 06, 22, 24 (25, 28 and 30 help)

> **Who this is for:** your code does not only read from machines, it also tells them what to do:
> it writes setpoints, starts conveyors, downloads recipes, acknowledges alarms. Then a wrong
> number, a lost connection or a late message is no longer a wrong report; it is a wrong move on
> the shop floor. This module is the short list of habits that experienced plant software teams
> have for exactly that, and the line between what software should do and what it must leave to
> the safety system.

> **Read this first:** nothing in this module is functional safety. Protecting people from
> machines is the job of a safety system designed, built and validated under standards such as
> IEC 61508, IEC 61511 (process plants), ISO 13849 and IEC 62061 (machinery): safety PLCs, safety
> relays, light curtains, interlocks, emergency stops. Those are certified; your C# service is
> not, and must never be the only thing between a person and a hazard. What this module teaches
> is **defence in depth**: software that refuses obvious mistakes, notices when it has lost
> touch, and leaves the plant in a calm state instead of a surprising one.

<!-- real-world:start -->
## Real-world example

**The situation.** A new web HMI goes live at a plant in Germany. On day two, an operator types
`150,0` for an oven temperature. The server, installed with English regional settings, reads it as
1500. The PLC clamps it to its own maximum of 250 °C and the batch is ruined. The same week, the
network to line 3 drops for 40 minutes; when it comes back, a "start conveyor" command that had
waited in the queue all that time is delivered, and the conveyor starts while a fitter is
clearing a jam (the safety interlock stopped it, as it is designed to).

**What goes wrong.** The code trusted its input, trusted that "no exception" means "done", and
trusted that a command means the same thing 40 minutes later. Each of those is true on a
developer's desk and false on a shop floor.

**The solved pattern.** **Validate, confirm, expire, verify, watch, and record.** Parse numbers in
the operator's culture and check range and rate of change; make dangerous commands two steps
(select before operate, from power-grid SCADA); give every command a time to live and drop late,
duplicate and out-of-order ones; read back every write; watch a heartbeat and go to a defined safe
state when it stops; keep an append-only, tamper-evident audit trail. None of these is new. Every
SCADA vendor, every pharmaceutical plant and every power grid works this way.

**Interview version:** "Design a parking lot system."
**Job version:** decide what your software does when the network drops in the middle of a
command, write it down, and test it.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

Think of the layers of protection around a machine as slices of Swiss cheese. Each slice has
holes, but the holes rarely line up. The most important slices are not software at all:

```mermaid
flowchart TB
    op["operator enters a value or presses a button"] --> sw["your software<br/>validate, confirm, expire, verify, watch, record"]
    sw --> plc["the control PLC<br/>its own limits, interlocks, modes"]
    plc --> sis["the safety system<br/>safety PLC, relays, e-stops, light curtains<br/>certified, independent"]
    sis --> mech["mechanical protection<br/>guards, relief valves, fuses"]
    mech --> machine(("machine"))
```

Your software is the **first** slice, the one closest to the person making the mistake. That is
what makes it valuable: it can say, in words, "250 °C is the maximum" before anything moves. It is
also why it must not pretend to be more than it is.

Six habits make that first slice good:

1. **Check what people type.** Read numbers the way the person wrote them (a comma is a decimal
   point in Germany), and refuse values that are out of range or jump too far at once.
2. **Two steps for anything that moves.** First select the device (the screen highlights it), then
   operate it within a few seconds. One misclick does nothing.
3. **Commands go stale.** A command that waited in a queue during an outage, arrives twice, or
   arrives after a newer one, must not be carried out.
4. **"Sent" is not "done".** Read the value back from the machine and compare.
5. **Notice silence.** The other side sends a counter that changes every second. When it stops
   changing, assume the worst and go to a **safe state**.
6. **Write down who changed what, and why,** in a record that cannot be edited quietly.

The **safe state** is a design decision, not a default: for a conveyor it is "stopped", for a
cooling pump it is "running", for a heated mould it may be "hold temperature". Ask the process
engineer, write it down, and make the software's defaults match it.

### Key terms

| Term | Meaning |
|---|---|
| **functional safety** | protecting people by a certified safety system (IEC 61508 and friends); not what this module does |
| **defence in depth** | several independent layers of protection, so that one failure is not a disaster |
| **fail-safe** | when something fails, the system ends up in its safe state, not a random one |
| **safe state** | the state a machine should be left in when control is lost; decided per machine |
| **setpoint** | the target value you send to a controller: a temperature, a speed, a pressure |
| **rate-of-change limit** | the largest change one entry may make, so a typo cannot jump a value |
| **select before operate (SBO)** | a two-step command: select a device, then operate it within a time limit |
| **time to live (TTL)** | how long a command stays meaningful; after that it is dropped |
| **read-back (write verification)** | reading a value after writing it, to see what the machine really holds |
| **heartbeat, watchdog** | a signal that must keep changing, and the code that acts when it stops |
| **audit trail** | an append-only record of who changed what, when, from what to what, and why |
| **hash chain** | each record includes a fingerprint of the one before, so an edit breaks the chain |
<!-- plain-words:end -->

> **On .NET Framework:** everything here runs on Framework 4.8 as written: `CultureInfo`,
> `NumberStyles`, `SHA256`, `TaskCompletionSource`, locks. Two details: `SHA256.HashData` (one
> line instead of `using (var sha = SHA256.Create())`) and `Convert.ToHexString` are .NET 5+, so
> the solution uses the longer forms; and on Framework an ASP.NET request runs with the culture of
> the server or of the `<globalization>` element in web.config unless you set it, which is how
> the `150,0` story happens.

## What you need

- Modules 06 (exceptions), 22 (C# 7.3) and 24 (retries and idempotency).
- Helpful: 25 (queues, duplicates), 28 (devices, heartbeats) and 30 (one owner per device).
- No PLC. The device, the switchgear, the clocks and the audit store are fakes in `Support/`.

## The short version, for experienced developers

- Parse operator input with the operator's culture and `NumberStyles.Float` (no thousands
  separators), refuse NaN and infinity, check range **and** rate of change, and return a reason a
  person can read. Serialize between machines with `CultureInfo.InvariantCulture`, always.
- Dangerous commands: select, then operate with the token, within a time limit, by the same
  operator, once.
- Every queued command carries an Id, a per-target sequence number, a creation time and a TTL.
  The consumer drops duplicates, expired and superseded commands, and says which.
- A write is done when a read-back matches. Retry a bounded number of times; report "Mismatch"
  (the PLC refused or clamped it) separately from "Failed" (no answer).
- Heartbeat: a counter that must change, not a message that must arrive. Lost after a timeout
  measured on a monotonic clock; recovered only after several good beats.
- Audit: append-only, user and reason required, hash-chained, verified regularly, latest hash
  stored somewhere else.
- Defaults are safe: enum value 0 is the safe value, booleans are named so that `false` is safe.

| You know (TypeScript / Node) | Here |
|---|---|
| `Number("150,0")` is `NaN`, `parseFloat` stops at the comma | `double.Parse` with a culture; a comma can be a thousands separator |
| `Intl.NumberFormat(locale)` | `CultureInfo`, `NumberStyles` |
| a confirm dialog | select before operate, enforced on the server, not only in the browser |
| message `expiresAt`, dedupe keys in a queue consumer | `CommandGate` |
| `fetch` resolved does not mean the server did it | write, then read back |
| a WebSocket ping/pong | a heartbeat counter and a watchdog |
| an append-only event log, git's commit hashes | a hash-chained audit trail |

## Check what people type

```csharp
double value;
if (!double.TryParse(text.Trim(), NumberStyles.Float, operatorCulture, out value)
    || double.IsNaN(value) || double.IsInfinity(value))
{
    return Refuse("'" + text + "' is not a number here.");
}
if (value < limits.Minimum || value > limits.Maximum) return Refuse("between " + ...);
if (Math.Abs(value - current) > limits.MaxStep)     return Refuse("at most " + limits.MaxStep + " at a time");
```

The default `double.Parse(text)` uses the **server's** culture and allows thousands separators.
On an English server `"150,0"` is 1500; on a German server `"72.5"` is 725. `NumberStyles.Float`
leaves thousands separators out, so an ambiguous entry is refused instead of misread.

Range checks catch typos; **rate-of-change** checks catch the typo that is still in range ("50"
instead of "150" is a valid temperature, but not as a jump from 150). The limits come from the
process engineer, live in configuration next to the tag, and are the same ones the PLC enforces:
two layers, the same numbers.

## Two steps for anything that moves

```mermaid
sequenceDiagram
    participant Op as Operator
    participant HMI as Server
    participant M as Conveyor
    Op->>HMI: Select conveyor 3
    HMI-->>Op: token, conveyor 3 highlighted (30 s)
    Op->>HMI: Operate "start" with token
    HMI->>HMI: same device? same operator? in time? first use?
    HMI->>M: start
```

Select-before-operate comes from electrical substations (IEC 61850, DNP3), where opening the
wrong breaker can black out a town. A selection is exclusive (a second operator cannot grab the
same device), short-lived, and works once. It must be enforced on the **server**: a confirmation
dialog in the browser can be skipped by any script.

## Commands go stale

A queue (module 25) guarantees that a message arrives **at least once**, eventually. For a report
that is perfect. For "start conveyor" it is three hazards:

| Hazard | Example | The rule |
|---|---|---|
| late | delivered after a 40-minute outage | each command has a time to live; older ones are dropped |
| twice | redelivered after a consumer crash | each command has an Id; a seen Id is a duplicate |
| out of order | "stop" from one screen overtakes "start" from another | a sequence number per target; an older one than the last executed is superseded |

Dropping a command must be **visible**: log it, show it to the operator ("your start from 07:12
was not carried out, it expired"). Silently dropping is only slightly better than silently
executing.

The expiry check compares the command's creation time with **our** clock, so the clocks must
agree (module 31). Keep TTLs much longer than the expected skew, or let the gateway stamp
commands when it receives them.

## "Sent" is not "done"

A Modbus or OPC UA write that returns without an error means the PLC **received** the request.
The value may still not be there:

- the PLC program clamps it to its own limit;
- the panel is switched to **local**, and remote writes are accepted and ignored;
- the next scan overwrites it from another source (a recipe, a ramp);
- the acknowledgement arrived but the value was written to a different tag than you think.

So read it back and compare, with a tolerance for floating point. Report the three outcomes
differently: **Verified**, **Mismatch** (the machine answered, but holds something else: an
operator needs to look) and **Failed** (no answer: a connection problem). Retry a small, fixed
number of times; an unbounded retry of a write is how a setpoint ends up written at 03:00 when the
network comes back.

## Notice silence: heartbeats and safe states

```mermaid
stateDiagram-v2
    [*] --> Starting
    Starting --> Healthy: first changing beat
    Starting --> Lost: no beat within the timeout
    Healthy --> Lost: no change within the timeout
    Lost --> Healthy: N changing beats in a row
```

The other side (usually the PLC) increments a counter every second, and your side does the same
for the PLC. Each watches the other:

- **A counter, not a message.** A PLC whose program has stopped can still have a communication
  card that answers every request. Only a changing value proves the logic is running.
- **Monotonic time.** The timeout is measured with a `Stopwatch` (module 31), so a clock
  correction cannot trigger or hide a loss.
- **Act once, recover slowly.** Lost calls the safe-state action once. Recovery needs several
  good beats in a row, so a flickering link does not switch the plant in and out of its safe
  state every few seconds.

What happens on Lost is the safe state: stop sending setpoints, mark every value from that PLC as
stale (module 31's quality: Uncertain or Bad), raise an alarm, and do **not** replay what was
missed when the link returns. The PLC's side of the same watchdog typically holds or ramps down
the process when the supervisory system goes silent.

## Write down who changed what

An audit trail answers "who set the oven to 240 °C, and why?" months later. Regulated plants must
keep one (FDA 21 CFR Part 11 for food and pharma electronic records; EU GMP Annex 11), and every
plant benefits from one.

```text
#2  08:10  ben  Oven.Setpoint  160 -> 240  "speed up the batch"  prev=abaff75f...  hash=4b310f97...
#3  08:20  anna Oven.Setpoint  240 -> 160  "back to recipe B"    prev=4b310f97...  hash=310a4d5a...
```

Rules: append only (the application's database user may INSERT, never UPDATE or DELETE), a user
and a reason are required, old **and** new values are recorded. A **hash chain** makes tampering
visible: each entry's hash covers its fields and the previous hash, so editing or removing an
entry breaks every hash after it. Someone with full access could rewrite the whole chain, so the
latest hash is also copied somewhere they cannot reach (another system, a daily e-mail, write-once
storage). Git commits and blockchains use the same idea.

## How large companies handle it

| Pattern | What it means | Where it comes from |
|---|---|---|
| Layers of protection | independent safety layers; software is never the only one | IEC 61511 LOPA, the Swiss cheese model |
| Validate at every boundary | range, rate, units, culture, checked where data enters | HMI/SCADA practice, OWASP for web input |
| Select before operate | two-step control of anything that moves | IEC 61850, DNP3, every substation SCADA |
| Commands with expiry and sequence | stale, duplicate and reordered commands are dropped visibly | message TTLs, idempotency keys (module 24), optimistic concurrency |
| Read-back verification | the result is what the device reports, not what was sent | OPC UA write + read, PLC handshakes |
| Watchdogs both ways | each side watches the other's life counter and goes to a safe state | PLC watchdog words, PROFIsafe, CAN heartbeats |
| Tamper-evident audit | append-only, hash-chained, checked | 21 CFR Part 11, GMP Annex 11, git |
| Alarm management | alarms that mean something, not hundreds an hour | ISA-18.2 (module 35 builds alarm hysteresis) |

## Run it

```bash
make examples M=32     # Windows: .\course examples 32    the tour in Examples/FailSafeTour.cs
make test M=32         # Windows: .\course test 32        your exercises
make solutions M=32    # Windows: .\course solutions 32   the reference solutions
```

Read `Examples/FailSafeTour.cs` first. It turns `150,0` into 1500, prints the decimal separator
of five countries, saves a conveyor from a misclick, drops commands that waited out an outage,
shows a write that "worked" and did nothing, watches a frozen PLC, catches an edited audit table,
and makes the safe value the default one.

## Exercises, step by step

The files are in `Exercises/`. Everything is C# 7.3, and on Windows every test runs on .NET
Framework 4.8 and on .NET 10.

| # | You build | So that |
|---|---|---|
| 1 | the setpoint guard | a typo or a misread comma never reaches a controller |
| 2 | select before operate | one misclick cannot move a machine |
| 3 | the command gate | late, duplicate and out-of-order commands are dropped |
| 4 | the verified writer | a write is reported as done only when the machine holds the value |
| 5 | the heartbeat watchdog | losing touch with a PLC is noticed and leads to a safe state |
| 6 | the audit trail | every change has a who and a why, and edits to the record are detected |

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · Check what people type: `SetpointGuard`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

An operator types a setpoint on a screen. Read it in their culture, and accept it only if it is a
number, inside the limits, and not too far from the current value. File:
`Exercises/SetpointGuard.cs`. You write `TryParse` and `Check`.

**New ideas you will use**

- `double.TryParse(text, NumberStyles.Float, culture, out value)`: parse with a given culture and a given set of allowed characters. `NumberStyles.Float` allows spaces, a sign, the decimal separator and an exponent; it does **not** allow thousands separators.
- `CultureInfo` (`new CultureInfo("de-DE")`): a country's way of writing numbers and dates. `culture.NumberFormat.NumberDecimalSeparator` is "." or ",".
- `double.IsNaN`, `double.IsInfinity`: "NaN" and "Infinity" parse successfully, and are not setpoints.
- `SetpointDecision.Accept(value)` and `SetpointDecision.Refuse(problem, message)` in `Support/`.

**A plan in plain words**

`TryParse`: null is false; parse the trimmed text with `NumberStyles.Float` and the culture; NaN or infinity is false.

`Check(text, culture, current)`, in this order:

1. Not a number: refuse with `NotANumber`.
2. Below the minimum, above the maximum: refuse with `BelowMinimum` or `AboveMaximum`.
3. Further than `MaxStep` from `current`: refuse with `StepTooLarge`.
4. Accept.

<details>
<summary>Hint 1</summary>

```csharp
value = double.NaN;
if (text == null) return false;
if (!double.TryParse(text.Trim(), NumberStyles.Float, culture, out value)) return false;
return !double.IsNaN(value) && !double.IsInfinity(value);
```

</details>

**Common mistakes**

- `double.Parse(text)` without a culture: the server's culture decides, and the default style allows thousands separators, so "150,0" becomes 1500 on an English server.
- Parsing with `CultureInfo.InvariantCulture`: right between machines, wrong for what a person typed.
- Checking only the range. "50" for "150" is in range, and still a disaster as a single step.
- A message like "invalid input". Say which limit, so the operator can fix it without calling you.

**Check it:** `make test M=32 EX=1` &nbsp;·&nbsp; Windows: `.\course test 32 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Two steps for anything that moves: `SelectBeforeOperate`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Build the server side of select-before-operate. File: `Exercises/SelectBeforeOperate.cs`.
`Cancel`, `IsExpired` and the `Selection` class are written; you write `Select` and `Operate`.

**New ideas you will use**

- `Guid.NewGuid().ToString("N")`: a random token nobody can guess.
- A `Dictionary<string, Selection>` keyed by device: at most one selection per device.
- `_byDevice.Values.FirstOrDefault(s => s.Token == token)`: find a selection by its token.
- `lock (_gate)`: several operators' requests arrive on different threads.

**A plan in plain words**

`Select(device, operatorName)`:

1. Another operator holds an unexpired selection of this device: return null.
2. Otherwise store a new selection (new token, this operator, `_clock.Elapsed`) and return the token.

`Operate(token, device, operatorName, command)`:

1. No selection with this token: `NotSelected`.
2. Expired: remove it, `Expired`.
3. Wrong device: `WrongDevice`. Wrong operator: `WrongOperator`.
4. Remove the selection, operate the switchgear, `Done`.

<details>
<summary>Hint 1</summary>

Removing the selection **before** operating is what makes a token single-use: a double-click on
"Start" sends two requests, and the second finds no selection.

</details>

**Common mistakes**

- Checking the token but not the device. A token for conveyor 3 must not start conveyor 4.
- Using the wall clock for the timeout. A time sync could extend or cut short every selection.
- Letting a new selection by another operator replace an active one. The first operator is looking at a highlighted device that is no longer theirs.

**Check it:** `make test M=32 EX=2` &nbsp;·&nbsp; Windows: `.\course test 32 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · Commands go stale: `CommandGate`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Decide, for each command that comes out of a queue, whether to execute it. File:
`Exercises/CommandGate.cs`. You write `Decide`.

**New ideas you will use**

- `HashSet<string>.Add` returns false when the item was already there: "check and remember" in one call.
- `Dictionary<string, long>` for the latest executed sequence number per target.
- `DateTimeOffset + TimeSpan` gives the expiry instant.

**A plan in plain words**

1. Remember the Id; if it was already there, `Duplicate`.
2. Now later than `CreatedUtc + TimeToLive`: `Expired`.
3. The target's latest executed sequence is at least this one: `Superseded`.
4. Remember this sequence for the target; `Execute`.

<details>
<summary>Hint 1</summary>

Why remember the Id even for an expired command? Because the queue may deliver it again, and it
should then be reported as a duplicate, not checked (and logged) as expired a second time. Why
**not** remember an expired command's sequence? Because it was never executed, so it must not
block an older command that is still fresh.

</details>

**Common mistakes**

- Checking expiry with `>=` and then wondering why the boundary test fails. Exactly at its TTL a command still counts.
- One global sequence for all targets. A command for conveyor 4 must not supersede one for conveyor 3.
- Remembering Ids for ever in production. Keep them for the TTL plus a margin; anything older is expired anyway.

**Check it:** `make test M=32 EX=3` &nbsp;·&nbsp; Windows: `.\course test 32 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · "Sent" is not "done": `VerifiedWriter`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Write a value to a device, read it back, and report what really happened. File:
`Exercises/VerifiedWriter.cs`. The constructor is written; you write `WriteAsync`.

**New ideas you will use**

- `ITagDevice.WriteAsync` and `ReadAsync` (in `Support/`). `FakeTagDevice` can clamp, ignore writes (`LocalMode`), lose writes and fail calls.
- `WriteResult(outcome, attempts, readBack, error)` with `WriteOutcome.Verified`, `Mismatch`, `Failed`.
- `catch (DeviceException)` only. An `OperationCanceledException` is a stop, not a device problem, and must pass through.

**A plan in plain words**

1. `readBack = NaN`, `error = null`, `lastFailed = false`.
2. For each attempt: write, read back, `lastFailed = false`; within the tolerance: return `Verified` with this attempt number.
3. A `DeviceException`: remember its message, `lastFailed = true`, next attempt.
4. After the loop: `Failed` if the last attempt threw, otherwise `Mismatch`.

<details>
<summary>Hint 1</summary>

```csharp
await _device.WriteAsync(tag, value, cancel).ConfigureAwait(false);
readBack = await _device.ReadAsync(tag, cancel).ConfigureAwait(false);
lastFailed = false;
if (Math.Abs(readBack - value) <= _tolerance) return new WriteResult(WriteOutcome.Verified, attempt, readBack, error);
```

</details>

**Common mistakes**

- `readBack == value`. Floating point: compare with a tolerance.
- `catch (Exception)`. It swallows cancellation, and the service cannot stop while a write retries.
- Retrying without a limit. The write happens hours later, when nobody expects it.
- Reporting a clamped value as an error to retry. Retrying will not change the PLC's limit; an operator needs to see "Mismatch: PLC holds 75".

**Check it:** `make test M=32 EX=4` &nbsp;·&nbsp; Windows: `.\course test 32 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · Notice silence: `HeartbeatWatchdog`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Watch a PLC's life counter, go to the safe state when it stops changing, and come back only when
it has been changing for a while. File: `Exercises/HeartbeatWatchdog.cs`. The constructor and
`State` are written; you write `Beat` and `Check`.

**New ideas you will use**

- `LinkState` (`Starting`, `Healthy`, `Lost`) in `Support/`: a small state machine (module 26).
- `Action` callbacks for the safe state (`onLost`) and recovery (`onRestored`).
- Calling a callback **after** leaving the lock: you do not know what it does, and it must not run while you hold your lock.

**A plan in plain words**

`Beat(counter)`:

1. Same counter as last time: return. It is not a beat.
2. Remember the counter and `_clock.Elapsed`.
3. Starting: Healthy. Lost: count a good beat; enough of them: Healthy, reset the count, call `onRestored`.

`Check()`:

1. Not silent longer than the timeout: return.
2. Reset the good-beat count. If not already Lost: become Lost and call `onLost`.

<details>
<summary>Hint 1</summary>

```csharp
var lost = false;
lock (_gate)
{
    if (_clock.Elapsed - _lastChange <= _timeout) return;
    _goodBeats = 0;
    if (State != LinkState.Lost) { State = LinkState.Lost; lost = true; }
}
if (lost) _onLost();
```

</details>

**Common mistakes**

- Treating every message as a beat. A frozen PLC with a working communication card looks healthy for ever.
- Calling `onLost` on every `Check` while lost. The alarm is raised a hundred times a minute.
- Recovering on the first beat. A flickering link switches the plant in and out of its safe state.
- Forgetting that a peer which never answers is lost too.

**Check it:** `make test M=32 EX=5` &nbsp;·&nbsp; Windows: `.\course test 32 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · Who changed what, and why: `AuditTrail`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

Record every change in an append-only, hash-chained trail, and find the first entry that was
edited or removed. File: `Exercises/AuditTrail.cs`. `HashOf` is written; you write `Append` and
`Verify`.

**New ideas you will use**

- `AuditTrail.HashOf(...)`: SHA-256 of all fields and the previous hash, as hex. Same input, same hash; any change, a completely different hash.
- `IAuditStore` (`All`, `Add`) and `InMemoryAuditStore`, whose `Tamper` and `RemoveAt` let tests play the part of someone editing the table.
- `string.IsNullOrWhiteSpace` for "missing or blank".

**A plan in plain words**

`Append`:

1. No user or no reason: `ArgumentException`.
2. Inside the lock: number = count + 1, previous = last hash or "", at = now, hash = `HashOf(...)`.
3. Add the entry and return it.

`Verify`: walk the entries with `expected = ""`. Entry `i` is bad if its number is not `i + 1`, its
previous hash is not `expected`, or its hash is not what `HashOf` gives for its fields. Then
`expected` is its hash. Nothing bad: -1.

<details>
<summary>Hint 1</summary>

Why check the number as well as the hashes? Removing the **last** entry leaves a perfectly valid
chain of the entries before it. Numbers alone do not catch that either, which is why the latest
hash is copied to another system (see "Write down who changed what").

</details>

**Common mistakes**

- Taking the lock only around `Add`. Two threads read the same count and both write entry number 7.
- Recomputing the hash with the **expected** previous hash instead of the entry's own. Then an edit and a broken link are reported at different places.
- Hashing a `DateTimeOffset` with `ToString()`: the result depends on the server's culture. `HashOf` uses `"o"` and the invariant culture for that reason.

**Check it:** `make test M=32 EX=6` &nbsp;·&nbsp; Windows: `.\course test 32 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

## Things a senior would point out

- **Know which layer you are.** Write down, for each machine, what the safety system does, what
  the PLC does, and what your software does. If someone suggests the software "also" handles a
  safety function, the answer is a safety engineer, not a pull request.
- **Decide the safe state per machine, with the process engineer, before you write code.**
  "Stop everything" is wrong for a cooling pump.
- **The same limits in two places.** The HMI's limits and the PLC's limits come from one source
  (the tag list), so they cannot drift apart.
- **Never replay control commands after an outage.** Data (store-and-forward, module 28) yes;
  commands no. A person decides again.
- **Show stale data as stale.** A value that is 40 minutes old, displayed in the same green as a
  live one, is worse than no value.
- **Make dropped commands visible.** The operator who pressed Start needs to know it did not
  happen.
- **Test the failure paths on purpose.** Pull the network cable during commissioning (the FAT and
  SAT checklists usually include it), switch the panel to local, kill the service. Then read what
  the software did.
- **Defaults are design.** `default(T)` is what a missing field becomes. Make it the safe value.
- **Security is part of this.** Anyone who can reach the HMI's API can send a setpoint. IEC 62443
  covers industrial cybersecurity; module 19 covers the basics of authentication.

**Where next:** module 33 is about changing a running plant: versions, rollouts and rollbacks
without stopping production. Module 35 is about what to do when production breaks anyway.
