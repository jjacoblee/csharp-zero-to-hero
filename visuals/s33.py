from lib import *


class S33E1a(Sol):
    title = "33 · Solution 1a · TolerantReader.ReadCount"
    goal = "Traced with good: 410.0, then scrap: \"nine\", then good: -5"
    module, anchor = "33", "public static long ReadCount"
    steps = [
        ("var token = message[name]", "Ask the JSON tree for the property by name. Missing gives null, not an exception.", "good: 410.0"),
        ("if (token == null || token.Type == JTokenType.Null)", "It is there, and it is not JSON null.", "present"),
        ("if (token.Type == JTokenType.Integer)", "410.0 was written with a decimal point, so Json.NET calls it a Float.", "Type: Float"),
        ("else if (token.Type == JTokenType.Float", "A float with no fraction left over is a whole number, written oddly.", "410.0 % 1 == 0"),
        ("value = (long)token.Value<double>()", "Keep it as 410.", "value: 410"),
        ("return value", "Not negative: the count.", "410"),
        ("errors.Add(name + \" must be a whole number\")", "Next: scrap is the string \"nine\". Recorded as an error, and reading goes on.", "errors: 1"),
        ("errors.Add(name + \" cannot be negative\")", "And good: -5 is a whole number, but a count is never negative.", "errors: 2"),
    ]
    why = [
        "The method adds to a shared list instead of throwing. The caller reads every field and returns all the problems at once, so a sender fixes everything in one release.",
        "Missing and JSON `null` are treated the same. A sender that writes `\"good\": null` has not told you a count.",
        "`410.0` is accepted because real senders write it: a PLC gateway that stores every value as a REAL, a script in another language. Being lenient about harmless formatting and strict about meaning is the tolerant-reader rule.",
        "`410.5` is refused. Half a part is a bug in the sender, and rounding it quietly would hide that.",
    ]


class S33E1b(Sol):
    title = "33 · Solution 1b · TolerantReader.Read"
    goal = "Traced with {\"version\":3,\"lineId\":\"L5\",\"good\":410,\"scrap\":9,\"oee\":0.83}"
    module, anchor = "33", "public ReadResult Read"
    rows = (13, 40)
    steps = [
        ("var version = message[\"version\"]", "The reader understands exactly one version. Older messages are upgraded first (exercise 2).", "version: 3"),
        ("var lineId = message[\"lineId\"]", "A non-empty string, or an error.", "lineId: \"L5\""),
        ("var good = ReadCount", "Both counts go through the same checks, into the same error list.", "good 410, scrap 9"),
        ("var shift = message", "Optional: missing means \"unknown\", never an error.", "shift: \"unknown\""),
        ("foreach (var property in message.Properties())", "Look at every property the sender put in.", "version lineId good scrap oee"),
        ("if (!Known.Contains(property.Name))", "\"oee\" is not one of ours: keep it, do not complain.", "unknown: oee"),
        ("if (errors.Count > 0)", "No problems were collected.", "errors: 0"),
        (("return new ReadResult(new ProductionReport", "errors);"), "The report, with the unknown fields attached for whoever forwards it.", "L5 410/9 (+oee)"),
    ]
    why = [
        "Required, optional and unknown fields are three different cases. Only the first can make a message invalid.",
        "Unknown fields are kept in the report. A service in the middle that forwards the message forwards `oee` too, so a newer receiver gets what a newer sender meant for it.",
        "The version check does not stop the other checks. A message with the wrong version and a missing line still gets both errors.",
        "Compare a strict `JsonConvert.DeserializeObject` with `MissingMemberHandling.Error`: the first new field from any sender, anywhere, stops the data. The tour in Examples shows exactly that failure.",
    ]


class S33E2a(Sol):
    title = "33 · Solution 2a · MessageUpgrader.V1ToV2"
    goal = "Traced with the 2019 message {\"line\":\"L1\",\"count\":124,\"rejects\":4,\"site\":\"ohio\"}"
    module, anchor = "33", "public static JObject V1ToV2"
    steps = [
        ("var count = v1.Value<long>(\"count\")", "In version 1, count was every part made, good and bad.", "count: 124"),
        ("var rejects = v1[\"rejects\"] == null", "Some v1 senders never sent rejects. Missing means none.", "rejects: 4"),
        ("{ \"lineId\", v1[\"line\"] }", "The field was renamed.", "lineId: \"L1\""),
        ("{ \"good\", count - rejects }", "And its MEANING changed: good is count without the rejects.", "good: 120"),
        ("{ \"scrap\", rejects }", "Rejects become scrap.", "scrap: 4"),
        ("foreach (var property in v1.Properties())", "Anything else the sender added travels along.", "site: \"ohio\""),
        ("if (V1Fields.Contains(property.Name)) continue", "Except the three fields that were just translated.", "skip line, count, rejects"),
        ("return v2", "A new object; the message passed in is unchanged.", "v2: L1 120/4 site"),
    ]
    why = [
        "This is the one place in the whole system that knows what `count` meant in 2019. Without it, every reader would have to know, and one of them would forget.",
        "A rename alone would have produced `good: 124`. It parses, it looks right, and it is wrong by every reject since 2019. Exercise 6 exists to catch exactly that.",
        "`DeepClone` copies the value, so the old and new message never share a JSON node. Changing one later cannot change the other.",
        "Each step only knows two versions. When version 4 arrives you write `V3ToV4` and touch nothing else.",
    ]


class S33E2b(Sol):
    title = "33 · Solution 2b · MessageUpgrader.Upgrade"
    goal = "Traced with a 2019 message (no version), then a message that says version 4"
    module, anchor = "33", "public string Upgrade"
    steps = [
        ("var message = JObject.Parse(json)", "Parse once; the steps work on the tree.", "{line, count, rejects}"),
        ("var version = message[\"version\"] == null", "Version 1 had no version field. Missing means 1.", "version: 1"),
        ("if (version > Current)", "1 is not newer than 3.", "1 <= 3"),
        ("message = Steps[version](message)", "Steps[1] is V1ToV2.", "now version 2"),
        ("version = message.Value<int>(\"version\")", "Read the version back from the message the step produced.", "version: 2"),
        ("message = Steps[version](message)", "Steps[2] is V2ToV3: the shift is added as \"unknown\".", "now version 3"),
        ("return message.ToString(Formatting.None)", "Compact JSON for the reader.", "{\"version\":3,...}"),
        ("if (version > Current)", "The second message says version 4: a sender was upgraded before we were.", "4 > 3"),
        ("throw new NewerVersionException", "Refuse it. The caller parks it in a dead letter queue and alarms.", "throws"),
    ]
    why = [
        "The loop applies one step at a time until the message is current. A version 1 message goes through two steps, a version 2 message through one, a version 3 message through none.",
        "Reading the version back from the message, instead of adding 1, means a step can never lie about what it produced without the loop noticing (it would fail to find the next step).",
        "A newer version is never guessed at. Treating a v4 message as v3 could put numbers with a different meaning into a report, with nothing to show it happened.",
        "The steps live in a dictionary, so adding version 4 is one new entry and one new function.",
    ]


class S33E3a(Sol):
    title = "33 · Solution 3a · Save and Load during the migrate step"
    goal = "Traced while plant B still reads Count and the new code reads GoodCount"
    module, anchor = "33", "public sealed class TransitionRepository"
    rows = (2, 22)
    steps = [
        ("_table.Set(id, NewColumn, good)", "Write the new column, for the new code.", "GoodCount: 120"),
        ("_table.Set(id, OldColumn, good)", "And the old one, for everything that has not been upgraded.", "Count: 120"),
        ("var value = _table.Get(id, NewColumn) ?? _table.Get(id, OldColumn)", "Reading row 7, written last year: GoodCount is still empty, so use Count.", "row 7: NULL ?? 95"),
        ("return Convert.ToInt64(value)", "Either way the caller gets a number.", "95"),
    ]
    why = [
        "Writing both columns keeps every old reader correct while the new code runs. Plant B, the report service and the quality team's Excel sheet never notice.",
        "Reading new-then-old makes the new code correct before the backfill has finished. The two can be released on different days.",
        "If this release has to be rolled back, nothing is lost: the old column was written all along.",
        "In SQL Server the same idea is `COALESCE(GoodCount, Count)` in a view, or both columns in the `INSERT`.",
    ]


class S33E3b(Sol):
    title = "33 · Solution 3b · Backfill and CanContract"
    goal = "Traced with 3 old rows in the table and batches of 2"
    module, anchor = "33", "public int Backfill"
    steps = [
        ((2, 3), "Rows that have an old value and no new one yet.", "rows 1, 2, 3"),
        ("Take(batchSize)", "At most 2 at a time.", "rows 1, 2"),
        (".ToList()", "Finish the query before the loop starts changing the table.", "todo: 2"),
        ("_table.Set(id, NewColumn, _table.Get(id, OldColumn))", "Copy old into new.", "1: 120, 2: 88"),
        ("return todo.Count", "The caller repeats until this returns 0, with a pause between batches.", "2, then 1, then 0"),
    ]
    why = [
        "Small batches keep each transaction short. One `UPDATE` of a ten-million-row table locks rows for minutes, during production.",
        "Only rows where the new column is empty are touched, so the backfill never overwrites a value the new code wrote after the release.",
        "Running it again is harmless: when nothing is left, it does nothing and returns 0.",
        "`CanContract` (next in the file) asks for evidence: the new column exists, no row is still empty, and no running program only knows the old column. 'Everything is upgraded' is a feeling; those three checks are facts.",
    ]


class S33E4(Sol):
    title = "33 · Solution 4 · RolloutFlags.Decide"
    goal = "Traced with the new OEE screen: plant berlin on, line berlin/L3 off"
    module, anchor = "33", "public FlagDecision Decide"
    steps = [
        ("if (!_rules.TryGetValue(feature, out rule))", "\"oee-screen\" is defined. (A typo like \"oee-scren\" would be off.)", "found"),
        ("if (rule.Killed)", "Nobody pulled the kill switch.", "not killed"),
        ("if (rule.TryGetLine(plant, line, out on))", "Asking for berlin / L3: there is a line override, off.", "L3: off"),
        ("return new FlagDecision(on, FlagReason.LineOverride)", "Off, and the reason says why.", "off · LineOverride"),
        ("if (rule.TryGetPlant(plant, out on))", "Asking for berlin / L4: no line override, but the plant is on.", "L4: on · PlantOverride"),
        ("return new FlagDecision(rule.GlobalDefault", "Asking for ohio / L1: nothing specific, so the global default.", "off · GlobalDefault"),
    ]
    why = [
        "The order is the whole design: unknown, kill, line, plant, global. Most specific wins, and the kill switch beats everything.",
        "An unknown feature is off. A misspelt flag name in a config file must never switch something on.",
        "Returning the reason with the answer means support can answer 'why is it on at line 3?' from a log line.",
        "Plant and line names are compared without regard to case (`StringComparer.OrdinalIgnoreCase` in `FlagRule`), because people type them.",
    ]


class S33E5a(Sol):
    title = "33 · Solution 5a · ReleaseSwitcher.Release, the switch"
    goal = "Traced with blue live on 2.4.0; health answers: yes, no, yes, yes, yes"
    module, anchor = "33", "public ReleaseResult Release"
    rows = (0, 19)
    steps = [
        ((2, 3), "Blue is live, so green is idle.", "previous blue, idle green"),
        ((4, 5), "Install 2.5.0 next to the running version, and start it. Blue is not touched.", "green: 2.5.0"),
        ("inARow = _host.IsHealthy(idle) ? inARow + 1 : 0", "yes, no, yes, yes, yes: the no resets the count.", "1, 0, 1, 2, 3"),
        ("for (var check = 0; check < _healthChecks && inARow < _healthyInARow", "Three in a row reached: stop asking.", "inARow: 3"),
        ("if (inARow < _healthyInARow)", "Healthy enough. (Never reaching it: stop green, traffic never moved.)", "healthy"),
        ("_host.RouteTo(idle)", "One step: traffic goes to green.", "live: green 2.5.0"),
    ]
    why = [
        "The new version never overwrites the old one. That single rule is what makes a rollback take seconds instead of an hour.",
        "Several healthy answers in a row, not one. A service that crashes 20 seconds after starting answers 'healthy' once.",
        "The loop has an upper limit (`healthChecks`), so a version that never becomes healthy ends the release instead of hanging it.",
    ]


class S33E5b(Sol):
    title = "33 · Solution 5b · ReleaseSwitcher.Release, watch and roll back"
    goal = "Traced with green live on 2.5.0; error rates 0.4 %, then 7.9 %; the limit is 5 %"
    module, anchor = "33", "public ReleaseResult Release"
    rows = (19, 32)
    steps = [
        ("for (var check = 0; check < _watchChecks", "Watch for a while after the switch.", "check 1"),
        ("if (_host.ErrorRate(idle) > _maxErrorRate)", "0.4 %: fine.", "0.4 % <= 5 %"),
        ("if (_host.ErrorRate(idle) > _maxErrorRate)", "Second check: 7.9 %.", "7.9 % > 5 %"),
        ("_host.RouteTo(previous)", "Traffic goes back to blue, which is still running.", "live: blue 2.4.0"),
        ("_host.Stop(idle)", "Stop the bad version.", "green stopped"),
        ("return Result(ReleaseOutcome.RolledBack)", "Reported, so a person looks at it in the morning.", "RolledBack"),
        ("return Result(ReleaseOutcome.Completed)", "Without errors: completed, and blue stays installed for a manual rollback.", "Completed"),
    ]
    why = [
        "The rollback is the same single step as the release, in the other direction. Nobody has to remember a procedure at 05:30.",
        "Blue keeps running after a successful switch. `Rollback()` an hour later only has to start it (if needed) and route to it.",
        "The decision uses a measured error rate with a limit agreed in advance, not somebody's impression.",
        "Database changes are the part this cannot undo. That is why they go through expand/migrate/contract, so both versions work with the same schema.",
    ]


class S33E6(Sol):
    title = "33 · Solution 6 · CompatibilitySuite.Run"
    goal = "Traced with the saved payloads and a pipeline that forgot '- rejects'"
    module, anchor = "33", "public static IReadOnlyList<string> Run"
    steps = [
        ("var failures = new List<string>()", "Collect everything; empty at the end means compatible.", "failures: 0"),
        ("report = pipeline(payload.Json)", "The 2019 payload, through today's code.", "v1-line1-2019"),
        ("Compare(failures, payload.Name, \"lineId\"", "It did not throw. Now compare with what it is known to mean.", "lineId L1 = L1"),
        ("Compare(failures, payload.Name, \"good\"", "Known: 120 good. Got: 124. Compare adds a line.", "good expected 120, got 124"),
        ("catch (Exception error)", "A payload that makes the pipeline throw is a failure too, with its message.", "e.g. threw ..."),
        ("continue", "Either way, go on with the next payload.", "next"),
        ("return failures", "The whole list, in one run.", "1 failure"),
    ]
    why = [
        "The payloads are real messages, saved when each sender version appeared. Hand-written test messages are written by the same person who wrote the code, with the same assumptions.",
        "Checking the numbers, not just that parsing worked, is what catches meaning changes. The forgotten `- rejects` parses perfectly.",
        "The pipeline is passed in as a `Func`, so the same suite can test today's code and a deliberately broken one (that is how the tests check the suite itself).",
        "Run it on every build. It costs milliseconds, and it is the only test that remembers what a 2019 collector sends.",
    ]
