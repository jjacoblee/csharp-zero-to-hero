# Solutions explained · 32 · Fail-safe design for software that touches machines

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### SetpointGuard.TryParse

*Traced with '150,0' typed on a German screen, then on an English one*

![Line-by-line walkthrough of SetpointGuard.TryParse](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
public static bool TryParse(string text, CultureInfo culture, out double value)
{
    value = double.NaN;
    if (text == null) return false;
    if (!double.TryParse(text.Trim(), NumberStyles.Float, culture, out value)) return false;
    return !double.IsNaN(value) && !double.IsInfinity(value);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Start from 'no value', so a failed parse never leaves a plausible number behind. | `value: NaN` |
| 4 | Nothing typed at all. | `text: "150,0"` |
| 5 | German culture: ',' is the decimal point. Float allows it. | `de-DE: value = 150` |
| 6 | A real, finite number: accepted. | `true, 150` |
| 5 | English culture: ',' is a thousands separator, and Float does not allow those. | `en-US: parse fails` |
| 5 | So the entry is refused instead of becoming 1500. | `false` |

**Why it is written this way**

- The culture is a parameter, not the server's setting. The screen knows the operator's culture (the browser's language, the user's profile) and passes it in.
- `NumberStyles.Float` allows leading and trailing spaces, a sign, the decimal separator and an exponent. It leaves out `AllowThousands`, which the default `double.Parse` includes. That single difference turns a silent factor-of-ten error into a refusal.
- `double.TryParse` happily reads "NaN" and "Infinity" (and, on modern .NET, turns "1e999" into infinity). Neither is a temperature, so both are refused.
- `Trim()` forgives the spaces that copy and paste brings along. Being lenient about harmless things and strict about ambiguous ones is the pattern.

### SetpointGuard.Check

*Traced with the oven: 20 to 250 °C, steps of at most 30, now at 150*

![Line-by-line walkthrough of SetpointGuard.Check](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
public SetpointDecision Check(string text, CultureInfo culture, double current)
{
    double value;
    if (!TryParse(text, culture, out value))
    {
        var separator = culture.NumberFormat.NumberDecimalSeparator;
        return SetpointDecision.Refuse(SetpointProblem.NotANumber,
            "'" + text + "' is not a number (decimal point: " + separator + ").");
    }

    if (value < _limits.Minimum)
    {
        return SetpointDecision.Refuse(SetpointProblem.BelowMinimum,
            _limits.Tag + " must be at least " + _limits.Minimum + ".");
    }

    if (value > _limits.Maximum)
    {
        return SetpointDecision.Refuse(SetpointProblem.AboveMaximum,
            _limits.Tag + " must be at most " + _limits.Maximum + ".");
    }

    if (Math.Abs(value - current) > _limits.MaxStep)
    {
        return SetpointDecision.Refuse(SetpointProblem.StepTooLarge,
            _limits.Tag + " may change by " + _limits.MaxStep + " at most.");
    }

    return SetpointDecision.Accept(value);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | '15' is a number. | `value: 15` |
| 11 | 15 is below 20: refused, and the message names the limit. | `BelowMinimum` |
| 4 | Next entry: '125'. | `value: 125` |
| 17 | Inside 20 to 250. | `in range` |
| 23 | But 150 to 125 is a step of 25. Allowed (at most 30). | `&#124;125 - 150&#124; = 25 <= 30` |
| 29 | Accepted. Now the write can go to the PLC (and be verified, exercise 4). | `accepted 125` |
| 23 | '200' would be a step of 50: refused, though 200 is a valid temperature. | `StepTooLarge` |

**Why it is written this way**

- The checks run in a fixed order and the first problem is the answer. An operator fixes one thing at a time, and a predictable order makes the messages predictable.
- The rate-of-change check catches the typos a range check cannot: '50' for '150' is a perfectly valid oven temperature, just not as a single jump from 150.
- Every refusal says what the limit is. 'Invalid input' sends the operator to the phone; 'Oven temperature must be at most 250' lets them fix it.
- The limits come from `SetpointLimits`, which comes from configuration next to the tag. The PLC enforces the same numbers: two layers, one source.

## Exercise 2

### SelectBeforeOperate.Select

*Traced with Anna selecting conveyor 3, then Ben trying to select it too*

![Line-by-line walkthrough of SelectBeforeOperate.Select](../media/sol2a.gif)

<sub>[Open as a video](../media/sol2a.mp4) to pause on any step.</sub>

```csharp
public string Select(string device, string operatorName)
{
    lock (_gate)
    {
        Selection held;
        var taken = _byDevice.TryGetValue(device, out held) && !IsExpired(held);
        if (taken && held.Operator != operatorName) return null;

        var token = Guid.NewGuid().ToString("N");
        _byDevice[device] = new Selection(token, device, operatorName, _clock.Elapsed);
        return token;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Requests from several screens arrive on several threads. One at a time in here. | `Anna, conveyor-3` |
| 6 | Does anybody hold an unexpired selection of conveyor 3? Nobody. | `taken: false` |
| 9 | A random token nobody can guess. | `token: a3f9...` |
| 10 | Remember who selected what, and when, on the monotonic clock. | `conveyor-3: Anna, 12.0 s` |
| 11 | The screen highlights conveyor 3 and asks 'Start conveyor 3?'. | `a3f9...` |
| 6 | Ben, a second later: conveyor 3 is held, and not expired. | `taken: true` |
| 7 | By someone else: refused. Ben's screen can say 'selected by Anna'. | `null` |

**Why it is written this way**

- One dictionary entry per device makes a selection exclusive. Two operators cannot both be on the point of starting the same conveyor.
- The same operator selecting again simply replaces the old selection, which invalidates the old token (a stale dialog left open cannot be used).
- An expired selection no longer blocks anybody: someone who walked away does not lock a device for the rest of the shift.
- Times come from `IMonotonicClock`. A time correction on the server can neither extend nor cut short a selection, and a test can move time on demand.

### SelectBeforeOperate.Operate

*Traced with Anna's token: once on the wrong row, then correctly, then a double-click*

![Line-by-line walkthrough of SelectBeforeOperate.Operate](../media/sol2b.gif)

<sub>[Open as a video](../media/sol2b.mp4) to pause on any step.</sub>

```csharp
public OperateResult Operate(string token, string device, string operatorName, string command)
{
    lock (_gate)
    {
        var selection = _byDevice.Values.FirstOrDefault(s => s.Token == token);
        if (selection == null) return OperateResult.NotSelected;

        if (IsExpired(selection))
        {
            _byDevice.Remove(selection.Device);
            return OperateResult.Expired;
        }

        if (selection.Device != device) return OperateResult.WrongDevice;
        if (selection.Operator != operatorName) return OperateResult.WrongOperator;

        _byDevice.Remove(device);
        _switchgear.Operate(device, command);
        return OperateResult.Done;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | Find the selection this token belongs to. | `found: conveyor-3, Anna` |
| 8 | 8 seconds old: in time. | `age 8 s <= 30 s` |
| 14 | The request says conveyor 4. The token is for 3: refused, nothing moves. | `WrongDevice` |
| 15 | Second try, conveyor 3, by Anna: device and operator match. | `checks passed` |
| 17 | Remove the selection BEFORE acting: a token works once. | `conveyor-3: free` |
| 18 | Only now does anything move. | `conveyor-3: start` |
| 6 | The double-click's second request: its token is gone. | `NotSelected` |

**Why it is written this way**

- Every condition is checked on the server, with the server's own record of the selection. Nothing the browser says about 'what is selected' is trusted.
- An expired selection is removed when it is found, so the device is free again and the answer is 'Expired', which the screen can explain.
- A wrong device or a wrong operator does **not** remove the selection: the right operator, looking at the right dialog, can still go ahead.
- Removing the selection before operating makes the token single-use. A double-click, a retried HTTP request or a replayed message all find nothing on the second attempt.

## Exercise 3

### CommandGate.Decide

*Traced with commands for conveyor 3 arriving after a 40-minute outage*

![Line-by-line walkthrough of CommandGate.Decide](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public CommandVerdict Decide(Command command)
{
    lock (_gate)
    {
        if (!_seen.Add(command.Id)) return CommandVerdict.Duplicate;

        if (_clock.UtcNow > command.CreatedUtc + command.TimeToLive) return CommandVerdict.Expired;

        long latest;
        if (_latest.TryGetValue(command.Target, out latest) && latest >= command.Sequence)
        {
            return CommandVerdict.Superseded;
        }

        _latest[command.Target] = command.Sequence;
        return CommandVerdict.Execute;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | c2 'start', made at 07:12. Its Id is new: remembered. | `seen: {c2}` |
| 7 | Now 07:52; it was valid until 07:14. Dropped. | `Expired` |
| 5 | c7 'start' #7, made by the operator just now. | `seen: {c2, c7}` |
| 10 | Nothing executed for conveyor 3 yet. | `latest: none` |
| 15 | Remember #7 as the newest executed for conveyor 3. | `latest[conveyor-3] = 7` |
| 16 | Execute. | `Execute` |
| 5 | The queue redelivers c7: Add returns false. | `Duplicate` |
| 10 | c5 'stop' #5 arrives late. 7 >= 5: something newer already ran. | `Superseded` |

**Why it is written this way**

- `HashSet.Add` checks and remembers in one step, and every decided Id is remembered, so a redelivered command is always reported as a duplicate, whatever happened to it the first time.
- Expiry is checked before the sequence, and an expired command's sequence is not remembered: it never ran, so it must not block an older command that is still fresh.
- Sequence numbers are per target. A command for conveyor 4 has nothing to say about conveyor 3.
- `>=` for superseded: an equal sequence number with a different Id is a second command claiming to be the same version, and the first one wins.
- In production the set of seen Ids would be trimmed: any Id older than the longest TTL plus a margin can be forgotten, because its command would be expired anyway.

## Exercise 4

### VerifiedWriter.WriteAsync

*Traced with 'write 80' and 3 attempts: the first write is lost, the second sticks*

![Line-by-line walkthrough of VerifiedWriter.WriteAsync](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public async Task<WriteResult> WriteAsync(string tag, double value, CancellationToken cancel)
{
    var readBack = double.NaN;
    string error = null;
    var lastFailed = false;

    for (var attempt = 1; attempt <= _attempts; attempt++)
    {
        try
        {
            await _device.WriteAsync(tag, value, cancel).ConfigureAwait(false);
            readBack = await _device.ReadAsync(tag, cancel).ConfigureAwait(false);
            lastFailed = false;

            if (Math.Abs(readBack - value) <= _tolerance)
            {
                return new WriteResult(WriteOutcome.Verified, attempt, readBack, error);
            }
        }
        catch (DeviceException failure)
        {
            error = failure.Message;
            lastFailed = true;
        }
    }

    var outcome = lastFailed ? WriteOutcome.Failed : WriteOutcome.Mismatch;
    return new WriteResult(outcome, _attempts, readBack, error);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3–5 | Nothing read yet, no error yet. | `readBack: NaN` |
| 11 | Attempt 1: write 80. The PLC acknowledges. | `attempt 1: write 80` |
| 12 | Read it back: the PLC still holds 70. The write was lost. | `readBack: 70` |
| 15 | &#124;70 - 80&#124; = 10: not within the tolerance. Next attempt. | `10 > 0.01` |
| 11 | Attempt 2: write 80 again. | `attempt 2: write 80` |
| 12 | Read back 80. | `readBack: 80` |
| 17 | Verified on attempt 2. | `Verified, 2 attempts` |
| 20 | If a call had timed out: remember the message and try again. | `(not this time)` |
| 27–28 | Attempts used up: Failed if the last one threw, Mismatch if the PLC answered with another value. | `Failed / Mismatch` |

**Why it is written this way**

- The read-back is the definition of done. An acknowledged write only proves the request arrived; the PLC may clamp it, ignore it in local mode, or overwrite it in its next scan.
- Comparing with a tolerance, never `==`: the value went through a float register and a conversion, and the last digit may differ.
- Only `DeviceException` is caught. `OperationCanceledException` passes straight through, so a stopping service is not held up by retries and the caller sees 'cancelled', not 'failed'.
- Mismatch and Failed are different problems for different people: a mismatch (PLC holds 75) needs an operator or a controls engineer to look at the PLC; a failure (no answer) is a network or device problem.
- The number of attempts is fixed and small. A write that keeps retrying would eventually land at a moment nobody chose.

## Exercise 5

### HeartbeatWatchdog.Beat

*Traced with a PLC whose program stopped at counter 44, then recovers (3 beats needed)*

![Line-by-line walkthrough of HeartbeatWatchdog.Beat](../media/sol5a.gif)

<sub>[Open as a video](../media/sol5a.mp4) to pause on any step.</sub>

```csharp
public void Beat(long counter)
{
    var restored = false;
    lock (_gate)
    {
        if (_hasCounter && counter == _lastCounter) return;

        _hasCounter = true;
        _lastCounter = counter;
        _lastChange = _clock.Elapsed;

        if (State == LinkState.Starting)
        {
            State = LinkState.Healthy;
        }
        else if (State == LinkState.Lost)
        {
            _goodBeats++;
            if (_goodBeats >= _beatsToRecover)
            {
                State = LinkState.Healthy;
                _goodBeats = 0;
                restored = true;
            }
        }
    }

    if (restored) _onRestored();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 6 | 44 again, and again: the PLC answers, but its program is frozen. Not a beat. | `counter 44 = last 44` |
| 9 | Later: 45. A changed counter, so a real beat. | `last: 45` |
| 10 | Remember when it changed, on the monotonic clock. | `lastChange: 61.0 s` |
| 16 | We are Lost (Check saw the silence). This is good beat number 1. | `goodBeats: 1` |
| 19 | After 46 and 47: three good beats in a row. | `goodBeats: 3 >= 3` |
| 14–23 | Healthy again. Note it, but do not call out yet. | `Healthy` |
| 28 | Outside the lock: tell the rest of the program, once. | `onRestored()` |

**Why it is written this way**

- A heartbeat is a value that must **change**. A PLC in STOP, or one whose task has crashed, often still answers on the network with the last values it had; only the counter reveals it.
- Recovery needs several good beats in a row. A link that drops every few seconds would otherwise flip the plant in and out of its safe state, which is worse than staying out of it.
- Callbacks run after the lock is released. They may do anything (send alarms, stop loops, take other locks), and doing that while holding our lock is how deadlocks are made (module 30).
- The very first beat moves `Starting` straight to `Healthy` with no callback: nothing was lost, so nothing needs restoring.

### HeartbeatWatchdog.Check

*Traced with a 3 s timeout, called every second while the counter stays at 44*

![Line-by-line walkthrough of HeartbeatWatchdog.Check](../media/sol5b.gif)

<sub>[Open as a video](../media/sol5b.mp4) to pause on any step.</sub>

```csharp
public void Check()
{
    var lost = false;
    lock (_gate)
    {
        if (_clock.Elapsed - _lastChange <= _timeout) return;

        _goodBeats = 0;
        if (State != LinkState.Lost)
        {
            State = LinkState.Lost;
            lost = true;
        }
    }

    if (lost) _onLost();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 6 | 1, 2, 3 seconds since the last change: within the timeout. | `silent 3 s <= 3 s` |
| 6 | 4 seconds: too long. | `silent 4 s > 3 s` |
| 8 | Any recovery in progress starts over. | `goodBeats: 0` |
| 9–12 | Healthy until now: become Lost. | `Lost` |
| 16 | The safe state: stop setpoints, mark values stale, one alarm. | `onLost()` |
| 9 | 5 seconds, 6 seconds: already Lost. Nothing to call again. | `no new alarm` |

**Why it is written this way**

- `Check` is called by a timer, say every 100 ms. It is cheap: one subtraction on the monotonic clock in the normal case.
- `onLost` runs only on the transition to Lost. Calling it on every check while lost would flood the alarm list and the log, which is how operators learn to ignore alarms.
- A peer that never sent a single beat is Lost too: `_lastChange` starts at construction time, so silence from the start is detected like any other.
- Resetting the good-beat count on every silent check means a recovery that is interrupted by another gap has to start again.

## Exercise 6

### AuditTrail.Append

*Traced with Ben changing the oven setpoint from 160 to 240, the second entry of the day*

![Line-by-line walkthrough of AuditTrail.Append](../media/sol6a.gif)

<sub>[Open as a video](../media/sol6a.mp4) to pause on any step.</sub>

```csharp
public AuditEntry Append(string user, string tag, string oldValue, string newValue, string reason)
{
    if (string.IsNullOrWhiteSpace(user)) throw new ArgumentException("A change needs a user.");
    if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("A change needs a reason.");

    lock (_gate)
    {
        var all = _store.All();
        var number = all.Count + 1;
        var previous = all.Count == 0 ? "" : all[all.Count - 1].Hash;
        var at = _clock.UtcNow;
        var hash = HashOf(number, at, user, tag, oldValue, newValue, reason, previous);

        var entry = new AuditEntry(number, at, user, tag, oldValue, newValue, reason, previous,
            hash);
        _store.Add(entry);
        return entry;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3–4 | A who and a why are required. 'speed up the batch' is a reason. | `user: ben` |
| 6 | One append at a time, from reading the count to adding the entry. |  |
| 9 | One entry so far: this is number 2. | `number: 2` |
| 10 | The previous entry's hash links this one to it. | `previous: abaff75f...` |
| 11 | When: the wall clock, in UTC (module 31). | `at: 08:10:00Z` |
| 12 | The fingerprint of all of it, including the previous hash. | `hash: 4b310f97...` |
| 16 | Append. Nothing is ever updated or deleted. | `2 entries` |

**Why it is written this way**

- User and reason are checked before anything is written. A trail full of blank reasons satisfies no auditor and helps no engineer.
- The lock covers reading the count, computing the hash and adding. Without it, two changes at the same moment would both read 'one entry', both become number 2, and both point at the same previous hash.
- The previous hash goes into this entry's hash. Change anything in entry 1 later, and entry 1's hash changes, so entry 2's `PreviousHash` no longer matches: the chain shows the edit.
- `HashOf` formats the time with the round-trip format and the invariant culture, so the same entry gives the same hash on every server, whatever its regional settings.

### AuditTrail.Verify

*Traced with three entries, after someone changed entry 2's '240' to '170' by hand*

![Line-by-line walkthrough of AuditTrail.Verify](../media/sol6b.gif)

<sub>[Open as a video](../media/sol6b.mp4) to pause on any step.</sub>

```csharp
public int Verify()
{
    var all = _store.All();
    var expected = "";
    for (var i = 0; i < all.Count; i++)
    {
        var e = all[i];
        if (e.Number != i + 1) return i;
        if (e.PreviousHash != expected) return i;
        var recomputed = HashOf(e.Number, e.AtUtc, e.User, e.Tag, e.OldValue, e.NewValue, e.Reason,
            e.PreviousHash);
        if (e.Hash != recomputed) return i;
        expected = e.Hash;
    }

    return -1;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | The first entry must point at nothing. | `expected: ""` |
| 8 | Entry 1: number 1. Fine. | `i = 0` |
| 9 | Its previous hash is "". Fine. |  |
| 10 | Recompute its fingerprint from its own fields. | `recomputed: abaff75f...` |
| 13 | Matches. The next entry must point at this hash. | `expected: abaff75f...` |
| 10 | Entry 2 now says 160 -> 170. Its fingerprint comes out different. | `recomputed 9c0e...`<br>`stored 4b310f97...` |
| 12 | Entry 2, index 1, was edited after it was written. | `return 1` |

**Why it is written this way**

- Three checks, three kinds of tampering: a wrong number means an entry was removed or inserted; a wrong previous hash means the link to the entry before is broken; a wrong hash means the entry's own fields were changed.
- The recomputation uses the entry's **own** `PreviousHash`, so an edited entry and a broken link are reported where they actually are.
- Removing the last entry, or rewriting the whole chain from some point on, leaves a chain that verifies. That is why the latest hash is also copied somewhere the database's administrators cannot change, and compared regularly.
- Verify only reads. Run it on a schedule (nightly) and alarm on anything but -1.
