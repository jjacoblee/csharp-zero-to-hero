from lib import *


class S32E1a(Sol):
    title = "32 · Solution 1a · SetpointGuard.TryParse"
    goal = "Traced with '150,0' typed on a German screen, then on an English one"
    module, anchor = "32", "public static bool TryParse"
    steps = [
        ("value = double.NaN", "Start from 'no value', so a failed parse never leaves a plausible number behind.", "value: NaN"),
        ("if (text == null) return false", "Nothing typed at all.", "text: \"150,0\""),
        ("if (!double.TryParse(text.Trim(), NumberStyles.Float, culture", "German culture: ',' is the decimal point. Float allows it.", "de-DE: value = 150"),
        ("return !double.IsNaN(value)", "A real, finite number: accepted.", "true, 150"),
        ("if (!double.TryParse(text.Trim(), NumberStyles.Float, culture", "English culture: ',' is a thousands separator, and Float does not allow those.", "en-US: parse fails"),
        ("if (!double.TryParse(text.Trim(), NumberStyles.Float, culture", "So the entry is refused instead of becoming 1500.", "false"),
    ]
    why = [
        "The culture is a parameter, not the server's setting. The screen knows the operator's culture (the browser's language, the user's profile) and passes it in.",
        "`NumberStyles.Float` allows leading and trailing spaces, a sign, the decimal separator and an exponent. It leaves out `AllowThousands`, which the default `double.Parse` includes. That single difference turns a silent factor-of-ten error into a refusal.",
        "`double.TryParse` happily reads \"NaN\" and \"Infinity\" (and, on modern .NET, turns \"1e999\" into infinity). Neither is a temperature, so both are refused.",
        "`Trim()` forgives the spaces that copy and paste brings along. Being lenient about harmless things and strict about ambiguous ones is the pattern.",
    ]


class S32E1b(Sol):
    title = "32 · Solution 1b · SetpointGuard.Check"
    goal = "Traced with the oven: 20 to 250 °C, steps of at most 30, now at 150"
    module, anchor = "32", "public SetpointDecision Check"
    steps = [
        ("if (!TryParse(text, culture, out value))", "'15' is a number.", "value: 15"),
        ("if (value < _limits.Minimum)", "15 is below 20: refused, and the message names the limit.", "BelowMinimum"),
        ("if (!TryParse(text, culture, out value))", "Next entry: '125'.", "value: 125"),
        ("if (value > _limits.Maximum)", "Inside 20 to 250.", "in range"),
        ("if (Math.Abs(value - current) > _limits.MaxStep)", "But 150 to 125 is a step of 25. Allowed (at most 30).", "|125 - 150| = 25 <= 30"),
        ("return SetpointDecision.Accept(value)", "Accepted. Now the write can go to the PLC (and be verified, exercise 4).", "accepted 125"),
        ("if (Math.Abs(value - current) > _limits.MaxStep)", "'200' would be a step of 50: refused, though 200 is a valid temperature.", "StepTooLarge"),
    ]
    why = [
        "The checks run in a fixed order and the first problem is the answer. An operator fixes one thing at a time, and a predictable order makes the messages predictable.",
        "The rate-of-change check catches the typos a range check cannot: '50' for '150' is a perfectly valid oven temperature, just not as a single jump from 150.",
        "Every refusal says what the limit is. 'Invalid input' sends the operator to the phone; 'Oven temperature must be at most 250' lets them fix it.",
        "The limits come from `SetpointLimits`, which comes from configuration next to the tag. The PLC enforces the same numbers: two layers, one source.",
    ]


class S32E2a(Sol):
    title = "32 · Solution 2a · SelectBeforeOperate.Select"
    goal = "Traced with Anna selecting conveyor 3, then Ben trying to select it too"
    module, anchor = "32", "public string Select"
    steps = [
        ("lock (_gate)", "Requests from several screens arrive on several threads. One at a time in here.", "Anna, conveyor-3"),
        ("var taken = _byDevice.TryGetValue", "Does anybody hold an unexpired selection of conveyor 3? Nobody.", "taken: false"),
        ("var token = Guid.NewGuid()", "A random token nobody can guess.", "token: a3f9..."),
        ("_byDevice[device] = new Selection", "Remember who selected what, and when, on the monotonic clock.", "conveyor-3: Anna, 12.0 s"),
        ("return token", "The screen highlights conveyor 3 and asks 'Start conveyor 3?'.", "a3f9..."),
        ("var taken = _byDevice.TryGetValue", "Ben, a second later: conveyor 3 is held, and not expired.", "taken: true"),
        ("if (taken && held.Operator != operatorName) return null", "By someone else: refused. Ben's screen can say 'selected by Anna'.", "null"),
    ]
    why = [
        "One dictionary entry per device makes a selection exclusive. Two operators cannot both be on the point of starting the same conveyor.",
        "The same operator selecting again simply replaces the old selection, which invalidates the old token (a stale dialog left open cannot be used).",
        "An expired selection no longer blocks anybody: someone who walked away does not lock a device for the rest of the shift.",
        "Times come from `IMonotonicClock`. A time correction on the server can neither extend nor cut short a selection, and a test can move time on demand.",
    ]


class S32E2b(Sol):
    title = "32 · Solution 2b · SelectBeforeOperate.Operate"
    goal = "Traced with Anna's token: once on the wrong row, then correctly, then a double-click"
    module, anchor = "32", "public OperateResult Operate"
    steps = [
        ("var selection = _byDevice.Values.FirstOrDefault", "Find the selection this token belongs to.", "found: conveyor-3, Anna"),
        ("if (IsExpired(selection))", "8 seconds old: in time.", "age 8 s <= 30 s"),
        ("if (selection.Device != device) return OperateResult.WrongDevice", "The request says conveyor 4. The token is for 3: refused, nothing moves.", "WrongDevice"),
        ("if (selection.Operator != operatorName)", "Second try, conveyor 3, by Anna: device and operator match.", "checks passed"),
        ("_byDevice.Remove(device)", "Remove the selection BEFORE acting: a token works once.", "conveyor-3: free"),
        ("_switchgear.Operate(device, command)", "Only now does anything move.", "conveyor-3: start"),
        ("if (selection == null) return OperateResult.NotSelected", "The double-click's second request: its token is gone.", "NotSelected"),
    ]
    why = [
        "Every condition is checked on the server, with the server's own record of the selection. Nothing the browser says about 'what is selected' is trusted.",
        "An expired selection is removed when it is found, so the device is free again and the answer is 'Expired', which the screen can explain.",
        "A wrong device or a wrong operator does **not** remove the selection: the right operator, looking at the right dialog, can still go ahead.",
        "Removing the selection before operating makes the token single-use. A double-click, a retried HTTP request or a replayed message all find nothing on the second attempt.",
    ]


class S32E3(Sol):
    title = "32 · Solution 3 · CommandGate.Decide"
    goal = "Traced with commands for conveyor 3 arriving after a 40-minute outage"
    module, anchor = "32", "public CommandVerdict Decide"
    steps = [
        ("if (!_seen.Add(command.Id))", "c2 'start', made at 07:12. Its Id is new: remembered.", "seen: {c2}"),
        ("if (_clock.UtcNow > command.CreatedUtc + command.TimeToLive)", "Now 07:52; it was valid until 07:14. Dropped.", "Expired"),
        ("if (!_seen.Add(command.Id))", "c7 'start' #7, made by the operator just now.", "seen: {c2, c7}"),
        ("if (_latest.TryGetValue(command.Target, out latest)", "Nothing executed for conveyor 3 yet.", "latest: none"),
        ("_latest[command.Target] = command.Sequence", "Remember #7 as the newest executed for conveyor 3.", "latest[conveyor-3] = 7"),
        ("return CommandVerdict.Execute", "Execute.", "Execute"),
        ("if (!_seen.Add(command.Id))", "The queue redelivers c7: Add returns false.", "Duplicate"),
        ("if (_latest.TryGetValue(command.Target, out latest)", "c5 'stop' #5 arrives late. 7 >= 5: something newer already ran.", "Superseded"),
    ]
    why = [
        "`HashSet.Add` checks and remembers in one step, and every decided Id is remembered, so a redelivered command is always reported as a duplicate, whatever happened to it the first time.",
        "Expiry is checked before the sequence, and an expired command's sequence is not remembered: it never ran, so it must not block an older command that is still fresh.",
        "Sequence numbers are per target. A command for conveyor 4 has nothing to say about conveyor 3.",
        "`>=` for superseded: an equal sequence number with a different Id is a second command claiming to be the same version, and the first one wins.",
        "In production the set of seen Ids would be trimmed: any Id older than the longest TTL plus a margin can be forgotten, because its command would be expired anyway.",
    ]


class S32E4(Sol):
    title = "32 · Solution 4 · VerifiedWriter.WriteAsync"
    goal = "Traced with 'write 80' and 3 attempts: the first write is lost, the second sticks"
    module, anchor = "32", "public async Task<WriteResult> WriteAsync"
    steps = [
        (("var readBack = double.NaN", "var lastFailed = false"), "Nothing read yet, no error yet.", "readBack: NaN"),
        ("await _device.WriteAsync(tag, value, cancel)", "Attempt 1: write 80. The PLC acknowledges.", "attempt 1: write 80"),
        ("readBack = await _device.ReadAsync(tag, cancel)", "Read it back: the PLC still holds 70. The write was lost.", "readBack: 70"),
        ("if (Math.Abs(readBack - value) <= _tolerance)", "|70 - 80| = 10: not within the tolerance. Next attempt.", "10 > 0.01"),
        ("await _device.WriteAsync(tag, value, cancel)", "Attempt 2: write 80 again.", "attempt 2: write 80"),
        ("readBack = await _device.ReadAsync(tag, cancel)", "Read back 80.", "readBack: 80"),
        ("return new WriteResult(WriteOutcome.Verified, attempt", "Verified on attempt 2.", "Verified, 2 attempts"),
        ("catch (DeviceException failure)", "If a call had timed out: remember the message and try again.", "(not this time)"),
        (("var outcome = lastFailed", "return new WriteResult(outcome"), "Attempts used up: Failed if the last one threw, Mismatch if the PLC answered with another value.", "Failed / Mismatch"),
    ]
    why = [
        "The read-back is the definition of done. An acknowledged write only proves the request arrived; the PLC may clamp it, ignore it in local mode, or overwrite it in its next scan.",
        "Comparing with a tolerance, never `==`: the value went through a float register and a conversion, and the last digit may differ.",
        "Only `DeviceException` is caught. `OperationCanceledException` passes straight through, so a stopping service is not held up by retries and the caller sees 'cancelled', not 'failed'.",
        "Mismatch and Failed are different problems for different people: a mismatch (PLC holds 75) needs an operator or a controls engineer to look at the PLC; a failure (no answer) is a network or device problem.",
        "The number of attempts is fixed and small. A write that keeps retrying would eventually land at a moment nobody chose.",
    ]


class S32E5a(Sol):
    title = "32 · Solution 5a · HeartbeatWatchdog.Beat"
    goal = "Traced with a PLC whose program stopped at counter 44, then recovers (3 beats needed)"
    module, anchor = "32", "public void Beat"
    steps = [
        ("if (_hasCounter && counter == _lastCounter) return", "44 again, and again: the PLC answers, but its program is frozen. Not a beat.", "counter 44 = last 44"),
        ("_lastCounter = counter", "Later: 45. A changed counter, so a real beat.", "last: 45"),
        ("_lastChange = _clock.Elapsed", "Remember when it changed, on the monotonic clock.", "lastChange: 61.0 s"),
        ("else if (State == LinkState.Lost)", "We are Lost (Check saw the silence). This is good beat number 1.", "goodBeats: 1"),
        ("if (_goodBeats >= _beatsToRecover)", "After 46 and 47: three good beats in a row.", "goodBeats: 3 >= 3"),
        (("State = LinkState.Healthy", "restored = true"), "Healthy again. Note it, but do not call out yet.", "Healthy"),
        ("if (restored) _onRestored()", "Outside the lock: tell the rest of the program, once.", "onRestored()"),
    ]
    why = [
        "A heartbeat is a value that must **change**. A PLC in STOP, or one whose task has crashed, often still answers on the network with the last values it had; only the counter reveals it.",
        "Recovery needs several good beats in a row. A link that drops every few seconds would otherwise flip the plant in and out of its safe state, which is worse than staying out of it.",
        "Callbacks run after the lock is released. They may do anything (send alarms, stop loops, take other locks), and doing that while holding our lock is how deadlocks are made (module 30).",
        "The very first beat moves `Starting` straight to `Healthy` with no callback: nothing was lost, so nothing needs restoring.",
    ]


class S32E5b(Sol):
    title = "32 · Solution 5b · HeartbeatWatchdog.Check"
    goal = "Traced with a 3 s timeout, called every second while the counter stays at 44"
    module, anchor = "32", "public void Check()"
    steps = [
        ("if (_clock.Elapsed - _lastChange <= _timeout) return", "1, 2, 3 seconds since the last change: within the timeout.", "silent 3 s <= 3 s"),
        ("if (_clock.Elapsed - _lastChange <= _timeout) return", "4 seconds: too long.", "silent 4 s > 3 s"),
        ("_goodBeats = 0", "Any recovery in progress starts over.", "goodBeats: 0"),
        (("if (State != LinkState.Lost)", "lost = true"), "Healthy until now: become Lost.", "Lost"),
        ("if (lost) _onLost()", "The safe state: stop setpoints, mark values stale, one alarm.", "onLost()"),
        ("if (State != LinkState.Lost)", "5 seconds, 6 seconds: already Lost. Nothing to call again.", "no new alarm"),
    ]
    why = [
        "`Check` is called by a timer, say every 100 ms. It is cheap: one subtraction on the monotonic clock in the normal case.",
        "`onLost` runs only on the transition to Lost. Calling it on every check while lost would flood the alarm list and the log, which is how operators learn to ignore alarms.",
        "A peer that never sent a single beat is Lost too: `_lastChange` starts at construction time, so silence from the start is detected like any other.",
        "Resetting the good-beat count on every silent check means a recovery that is interrupted by another gap has to start again.",
    ]


class S32E6a(Sol):
    title = "32 · Solution 6a · AuditTrail.Append"
    goal = "Traced with Ben changing the oven setpoint from 160 to 240, the second entry of the day"
    module, anchor = "32", "public AuditEntry Append"
    steps = [
        (("if (string.IsNullOrWhiteSpace(user))", "if (string.IsNullOrWhiteSpace(reason))"), "A who and a why are required. 'speed up the batch' is a reason.", "user: ben"),
        ("lock (_gate)", "One append at a time, from reading the count to adding the entry.", ""),
        ("var number = all.Count + 1", "One entry so far: this is number 2.", "number: 2"),
        ("var previous = all.Count == 0", "The previous entry's hash links this one to it.", "previous: abaff75f..."),
        ("var at = _clock.UtcNow", "When: the wall clock, in UTC (module 31).", "at: 08:10:00Z"),
        ("var hash = HashOf(", "The fingerprint of all of it, including the previous hash.", "hash: 4b310f97..."),
        ("_store.Add(entry)", "Append. Nothing is ever updated or deleted.", "2 entries"),
    ]
    why = [
        "User and reason are checked before anything is written. A trail full of blank reasons satisfies no auditor and helps no engineer.",
        "The lock covers reading the count, computing the hash and adding. Without it, two changes at the same moment would both read 'one entry', both become number 2, and both point at the same previous hash.",
        "The previous hash goes into this entry's hash. Change anything in entry 1 later, and entry 1's hash changes, so entry 2's `PreviousHash` no longer matches: the chain shows the edit.",
        "`HashOf` formats the time with the round-trip format and the invariant culture, so the same entry gives the same hash on every server, whatever its regional settings.",
    ]


class S32E6b(Sol):
    title = "32 · Solution 6b · AuditTrail.Verify"
    goal = "Traced with three entries, after someone changed entry 2's '240' to '170' by hand"
    module, anchor = "32", "public int Verify"
    steps = [
        ("var expected = \"\"", "The first entry must point at nothing.", "expected: \"\""),
        ("if (e.Number != i + 1) return i", "Entry 1: number 1. Fine.", "i = 0"),
        ("if (e.PreviousHash != expected) return i", "Its previous hash is \"\". Fine.", ""),
        ("var recomputed = HashOf(", "Recompute its fingerprint from its own fields.", "recomputed: abaff75f..."),
        ("expected = e.Hash", "Matches. The next entry must point at this hash.", "expected: abaff75f..."),
        ("var recomputed = HashOf(", "Entry 2 now says 160 -> 170. Its fingerprint comes out different.", "recomputed 9c0e...\nstored 4b310f97..."),
        ("if (e.Hash != recomputed) return i", "Entry 2, index 1, was edited after it was written.", "return 1"),
    ]
    why = [
        "Three checks, three kinds of tampering: a wrong number means an entry was removed or inserted; a wrong previous hash means the link to the entry before is broken; a wrong hash means the entry's own fields were changed.",
        "The recomputation uses the entry's **own** `PreviousHash`, so an edited entry and a broken link are reported where they actually are.",
        "Removing the last entry, or rewriting the whole chain from some point on, leaves a chain that verifies. That is why the latest hash is also copied somewhere the database's administrators cannot change, and compared regularly.",
        "Verify only reads. Run it on a schedule (nightly) and alarm on anything but -1.",
    ]
