# Solutions explained · 33 · Changing a running plant: versions, rollout and rollback

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### TolerantReader.ReadCount

*Traced with good: 410.0, then scrap: "nine", then good: -5*

![Line-by-line walkthrough of TolerantReader.ReadCount](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
public static long ReadCount(JObject message, string name, List<string> errors)
{
    var token = message[name];
    if (token == null || token.Type == JTokenType.Null)
    {
        errors.Add(name + " is missing");
        return 0;
    }

    long value;
    if (token.Type == JTokenType.Integer)
    {
        value = token.Value<long>();
    }
    else if (token.Type == JTokenType.Float && token.Value<double>() % 1 == 0)
    {
        value = (long)token.Value<double>();
    }
    else
    {
        errors.Add(name + " must be a whole number");
        return 0;
    }

    if (value < 0)
    {
        errors.Add(name + " cannot be negative");
        return 0;
    }

    return value;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Ask the JSON tree for the property by name. Missing gives null, not an exception. | `good: 410.0` |
| 4 | It is there, and it is not JSON null. | `present` |
| 11 | 410.0 was written with a decimal point, so Json.NET calls it a Float. | `Type: Float` |
| 15 | A float with no fraction left over is a whole number, written oddly. | `410.0 % 1 == 0` |
| 17 | Keep it as 410. | `value: 410` |
| 31 | Not negative: the count. | `410` |
| 21 | Next: scrap is the string "nine". Recorded as an error, and reading goes on. | `errors: 1` |
| 27 | And good: -5 is a whole number, but a count is never negative. | `errors: 2` |

**Why it is written this way**

- The method adds to a shared list instead of throwing. The caller reads every field and returns all the problems at once, so a sender fixes everything in one release.
- Missing and JSON `null` are treated the same. A sender that writes `"good": null` has not told you a count.
- `410.0` is accepted because real senders write it: a PLC gateway that stores every value as a REAL, a script in another language. Being lenient about harmless formatting and strict about meaning is the tolerant-reader rule.
- `410.5` is refused. Half a part is a bug in the sender, and rounding it quietly would hide that.

### TolerantReader.Read

*Traced with {"version":3,"lineId":"L5","good":410,"scrap":9,"oee":0.83}*

![Line-by-line walkthrough of TolerantReader.Read](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp

    var version = message["version"];
    if (version == null || version.Type != JTokenType.Integer || version.Value<int>() != Version)
    {
        errors.Add("version must be " + Version + " (upgrade it first)");
    }

    var lineId = message["lineId"];
    if (lineId == null || lineId.Type != JTokenType.String || lineId.Value<string>().Length == 0)
    {
        errors.Add("lineId is missing");
    }

    var good = ReadCount(message, "good", errors);
    var scrap = ReadCount(message, "scrap", errors);
    var shift = message["shift"] != null && message["shift"].Type == JTokenType.String
        ? message["shift"].Value<string>() : "unknown";

    var unknown = new Dictionary<string, JToken>();
    foreach (var property in message.Properties())
    {
        if (!Known.Contains(property.Name)) unknown[property.Name] = property.Value;
    }

    if (errors.Count > 0) return new ReadResult(null, errors);
    return new ReadResult(new ProductionReport(lineId.Value<string>(), good, scrap, shift, unknown),
        errors);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 2 | The reader understands exactly one version. Older messages are upgraded first (exercise 2). | `version: 3` |
| 8 | A non-empty string, or an error. | `lineId: "L5"` |
| 14 | Both counts go through the same checks, into the same error list. | `good 410, scrap 9` |
| 16 | Optional: missing means "unknown", never an error. | `shift: "unknown"` |
| 20 | Look at every property the sender put in. | `version lineId good scrap oee` |
| 22 | "oee" is not one of ours: keep it, do not complain. | `unknown: oee` |
| 25 | No problems were collected. | `errors: 0` |
| 26–27 | The report, with the unknown fields attached for whoever forwards it. | `L5 410/9 (+oee)` |

**Why it is written this way**

- Required, optional and unknown fields are three different cases. Only the first can make a message invalid.
- Unknown fields are kept in the report. A service in the middle that forwards the message forwards `oee` too, so a newer receiver gets what a newer sender meant for it.
- The version check does not stop the other checks. A message with the wrong version and a missing line still gets both errors.
- Compare a strict `JsonConvert.DeserializeObject` with `MissingMemberHandling.Error`: the first new field from any sender, anywhere, stops the data. The tour in Examples shows exactly that failure.

## Exercise 2

### MessageUpgrader.V1ToV2

*Traced with the 2019 message {"line":"L1","count":124,"rejects":4,"site":"ohio"}*

![Line-by-line walkthrough of MessageUpgrader.V1ToV2](../media/sol2a.gif)

<sub>[Open as a video](../media/sol2a.mp4) to pause on any step.</sub>

```csharp
public static JObject V1ToV2(JObject v1)
{
    var count = v1.Value<long>("count");
    var rejects = v1["rejects"] == null ? 0 : v1.Value<long>("rejects");

    var v2 = new JObject
    {
        { "version", 2 },
        { "lineId", v1["line"] },
        { "good", count - rejects },
        { "scrap", rejects },
    };

    foreach (var property in v1.Properties())
    {
        if (V1Fields.Contains(property.Name)) continue;
        v2[property.Name] = property.Value.DeepClone();
    }

    return v2;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | In version 1, count was every part made, good and bad. | `count: 124` |
| 4 | Some v1 senders never sent rejects. Missing means none. | `rejects: 4` |
| 9 | The field was renamed. | `lineId: "L1"` |
| 10 | And its MEANING changed: good is count without the rejects. | `good: 120` |
| 11 | Rejects become scrap. | `scrap: 4` |
| 14 | Anything else the sender added travels along. | `site: "ohio"` |
| 16 | Except the three fields that were just translated. | `skip line, count, rejects` |
| 20 | A new object; the message passed in is unchanged. | `v2: L1 120/4 site` |

**Why it is written this way**

- This is the one place in the whole system that knows what `count` meant in 2019. Without it, every reader would have to know, and one of them would forget.
- A rename alone would have produced `good: 124`. It parses, it looks right, and it is wrong by every reject since 2019. Exercise 6 exists to catch exactly that.
- `DeepClone` copies the value, so the old and new message never share a JSON node. Changing one later cannot change the other.
- Each step only knows two versions. When version 4 arrives you write `V3ToV4` and touch nothing else.

### MessageUpgrader.Upgrade

*Traced with a 2019 message (no version), then a message that says version 4*

![Line-by-line walkthrough of MessageUpgrader.Upgrade](../media/sol2b.gif)

<sub>[Open as a video](../media/sol2b.mp4) to pause on any step.</sub>

```csharp
public string Upgrade(string json)
{
    var message = JObject.Parse(json);
    var version = message["version"] == null ? 1 : message.Value<int>("version");
    if (version > Current) throw new NewerVersionException(version, Current);

    while (version < Current)
    {
        message = Steps[version](message);
        version = message.Value<int>("version");
    }

    return message.ToString(Formatting.None);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Parse once; the steps work on the tree. | `{line, count, rejects}` |
| 4 | Version 1 had no version field. Missing means 1. | `version: 1` |
| 5 | 1 is not newer than 3. | `1 <= 3` |
| 9 | Steps[1] is V1ToV2. | `now version 2` |
| 10 | Read the version back from the message the step produced. | `version: 2` |
| 9 | Steps[2] is V2ToV3: the shift is added as "unknown". | `now version 3` |
| 13 | Compact JSON for the reader. | `{"version":3,...}` |
| 5 | The second message says version 4: a sender was upgraded before we were. | `4 > 3` |
| 5 | Refuse it. The caller parks it in a dead letter queue and alarms. | `throws` |

**Why it is written this way**

- The loop applies one step at a time until the message is current. A version 1 message goes through two steps, a version 2 message through one, a version 3 message through none.
- Reading the version back from the message, instead of adding 1, means a step can never lie about what it produced without the loop noticing (it would fail to find the next step).
- A newer version is never guessed at. Treating a v4 message as v3 could put numbers with a different meaning into a report, with nothing to show it happened.
- The steps live in a dictionary, so adding version 4 is one new entry and one new function.

## Exercise 3

### Save and Load during the migrate step

*Traced while plant B still reads Count and the new code reads GoodCount*

![Line-by-line walkthrough of Save and Load during the migrate step](../media/sol3a.gif)

<sub>[Open as a video](../media/sol3a.mp4) to pause on any step.</sub>

```csharp
public const string OldColumn = "Count";
public const string NewColumn = "GoodCount";

private readonly FakeTable _table;

public TransitionRepository(FakeTable table)
{
    _table = table;
}

public void Save(int id, long good)
{
    _table.Set(id, NewColumn, good);
    _table.Set(id, OldColumn, good);
}

public long Load(int id)
{
    var value = _table.Get(id, NewColumn) ?? _table.Get(id, OldColumn);
    return Convert.ToInt64(value);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 13 | Write the new column, for the new code. | `GoodCount: 120` |
| 14 | And the old one, for everything that has not been upgraded. | `Count: 120` |
| 19 | Reading row 7, written last year: GoodCount is still empty, so use Count. | `row 7: NULL ?? 95` |
| 20 | Either way the caller gets a number. | `95` |

**Why it is written this way**

- Writing both columns keeps every old reader correct while the new code runs. Plant B, the report service and the quality team's Excel sheet never notice.
- Reading new-then-old makes the new code correct before the backfill has finished. The two can be released on different days.
- If this release has to be rolled back, nothing is lost: the old column was written all along.
- In SQL Server the same idea is `COALESCE(GoodCount, Count)` in a view, or both columns in the `INSERT`.

### Backfill and CanContract

*Traced with 3 old rows in the table and batches of 2*

![Line-by-line walkthrough of Backfill and CanContract](../media/sol3b.gif)

<sub>[Open as a video](../media/sol3b.mp4) to pause on any step.</sub>

```csharp
public int Backfill(int batchSize)
{
    var todo = _table.Ids
        .Where(id => _table.Get(id, NewColumn) == null && _table.Get(id, OldColumn) != null)
        .Take(batchSize)
        .ToList();

    foreach (var id in todo)
    {
        _table.Set(id, NewColumn, _table.Get(id, OldColumn));
    }

    return todo.Count;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3–4 | Rows that have an old value and no new one yet. | `rows 1, 2, 3` |
| 5 | At most 2 at a time. | `rows 1, 2` |
| 6 | Finish the query before the loop starts changing the table. | `todo: 2` |
| 10 | Copy old into new. | `1: 120, 2: 88` |
| 13 | The caller repeats until this returns 0, with a pause between batches. | `2, then 1, then 0` |

**Why it is written this way**

- Small batches keep each transaction short. One `UPDATE` of a ten-million-row table locks rows for minutes, during production.
- Only rows where the new column is empty are touched, so the backfill never overwrites a value the new code wrote after the release.
- Running it again is harmless: when nothing is left, it does nothing and returns 0.
- `CanContract` (next in the file) asks for evidence: the new column exists, no row is still empty, and no running program only knows the old column. 'Everything is upgraded' is a feeling; those three checks are facts.

## Exercise 4

### RolloutFlags.Decide

*Traced with the new OEE screen: plant berlin on, line berlin/L3 off*

![Line-by-line walkthrough of RolloutFlags.Decide](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public FlagDecision Decide(string feature, string plant, string line)
{
    FlagRule rule;
    if (!_rules.TryGetValue(feature, out rule)) return new FlagDecision(false,
        FlagReason.UnknownFeature);
    if (rule.Killed) return new FlagDecision(false, FlagReason.KillSwitch);

    bool on;
    if (rule.TryGetLine(plant, line, out on)) return new FlagDecision(on, FlagReason.LineOverride);
    if (rule.TryGetPlant(plant, out on)) return new FlagDecision(on, FlagReason.PlantOverride);
    return new FlagDecision(rule.GlobalDefault, FlagReason.GlobalDefault);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | "oee-screen" is defined. (A typo like "oee-scren" would be off.) | `found` |
| 6 | Nobody pulled the kill switch. | `not killed` |
| 9 | Asking for berlin / L3: there is a line override, off. | `L3: off` |
| 9 | Off, and the reason says why. | `off · LineOverride` |
| 10 | Asking for berlin / L4: no line override, but the plant is on. | `L4: on · PlantOverride` |
| 11 | Asking for ohio / L1: nothing specific, so the global default. | `off · GlobalDefault` |

**Why it is written this way**

- The order is the whole design: unknown, kill, line, plant, global. Most specific wins, and the kill switch beats everything.
- An unknown feature is off. A misspelt flag name in a config file must never switch something on.
- Returning the reason with the answer means support can answer 'why is it on at line 3?' from a log line.
- Plant and line names are compared without regard to case (`StringComparer.OrdinalIgnoreCase` in `FlagRule`), because people type them.

## Exercise 5

### ReleaseSwitcher.Release, the switch

*Traced with blue live on 2.4.0; health answers: yes, no, yes, yes, yes*

![Line-by-line walkthrough of ReleaseSwitcher.Release, the switch](../media/sol5a.gif)

<sub>[Open as a video](../media/sol5a.mp4) to pause on any step.</sub>

```csharp
public ReleaseResult Release(string version)
{
    var previous = _host.ActiveSlot;
    var idle = Other(previous);
    _host.Install(idle, version);
    _host.Start(idle);

    var inARow = 0;
    for (var check = 0; check < _healthChecks && inARow < _healthyInARow; check++)
    {
        inARow = _host.IsHealthy(idle) ? inARow + 1 : 0;
    }

    if (inARow < _healthyInARow)
    {
        _host.Stop(idle);
        return Result(ReleaseOutcome.NeverHealthy);
    }

    _host.RouteTo(idle);
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3–4 | Blue is live, so green is idle. | `previous blue, idle green` |
| 5–6 | Install 2.5.0 next to the running version, and start it. Blue is not touched. | `green: 2.5.0` |
| 11 | yes, no, yes, yes, yes: the no resets the count. | `1, 0, 1, 2, 3` |
| 9 | Three in a row reached: stop asking. | `inARow: 3` |
| 14 | Healthy enough. (Never reaching it: stop green, traffic never moved.) | `healthy` |
| 20 | One step: traffic goes to green. | `live: green 2.5.0` |

**Why it is written this way**

- The new version never overwrites the old one. That single rule is what makes a rollback take seconds instead of an hour.
- Several healthy answers in a row, not one. A service that crashes 20 seconds after starting answers 'healthy' once.
- The loop has an upper limit (`healthChecks`), so a version that never becomes healthy ends the release instead of hanging it.

### ReleaseSwitcher.Release, watch and roll back

*Traced with green live on 2.5.0; error rates 0.4 %, then 7.9 %; the limit is 5 %*

![Line-by-line walkthrough of ReleaseSwitcher.Release, watch and roll back](../media/sol5b.gif)

<sub>[Open as a video](../media/sol5b.mp4) to pause on any step.</sub>

```csharp
    _host.RouteTo(idle);

    for (var check = 0; check < _watchChecks; check++)
    {
        if (_host.ErrorRate(idle) > _maxErrorRate)
        {
            _host.RouteTo(previous);
            _host.Stop(idle);
            return Result(ReleaseOutcome.RolledBack);
        }
    }

    return Result(ReleaseOutcome.Completed);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Watch for a while after the switch. | `check 1` |
| 5 | 0.4 %: fine. | `0.4 % <= 5 %` |
| 5 | Second check: 7.9 %. | `7.9 % > 5 %` |
| 7 | Traffic goes back to blue, which is still running. | `live: blue 2.4.0` |
| 8 | Stop the bad version. | `green stopped` |
| 9 | Reported, so a person looks at it in the morning. | `RolledBack` |
| 13 | Without errors: completed, and blue stays installed for a manual rollback. | `Completed` |

**Why it is written this way**

- The rollback is the same single step as the release, in the other direction. Nobody has to remember a procedure at 05:30.
- Blue keeps running after a successful switch. `Rollback()` an hour later only has to start it (if needed) and route to it.
- The decision uses a measured error rate with a limit agreed in advance, not somebody's impression.
- Database changes are the part this cannot undo. That is why they go through expand/migrate/contract, so both versions work with the same schema.

## Exercise 6

### CompatibilitySuite.Run

*Traced with the saved payloads and a pipeline that forgot '- rejects'*

![Line-by-line walkthrough of CompatibilitySuite.Run](../media/sol6.gif)

<sub>[Open as a video](../media/sol6.mp4) to pause on any step.</sub>

```csharp
public static IReadOnlyList<string> Run(IEnumerable<SavedPayload> payloads,
    Func<string, ProductionReport> pipeline)
{
    var failures = new List<string>();
    foreach (var payload in payloads)
    {
        ProductionReport report;
        try
        {
            report = pipeline(payload.Json);
        }
        catch (Exception error)
        {
            failures.Add(payload.Name + ": threw " + error.GetType().Name + ": " + error.Message);
            continue;
        }

        Compare(failures, payload.Name, "lineId", payload.LineId, report.LineId);
        Compare(failures, payload.Name, "good", payload.Good, report.Good);
        Compare(failures, payload.Name, "scrap", payload.Scrap, report.Scrap);
    }

    return failures;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Collect everything; empty at the end means compatible. | `failures: 0` |
| 10 | The 2019 payload, through today's code. | `v1-line1-2019` |
| 18 | It did not throw. Now compare with what it is known to mean. | `lineId L1 = L1` |
| 19 | Known: 120 good. Got: 124. Compare adds a line. | `good expected 120, got 124` |
| 12 | A payload that makes the pipeline throw is a failure too, with its message. | `e.g. threw ...` |
| 15 | Either way, go on with the next payload. | `next` |
| 23 | The whole list, in one run. | `1 failure` |

**Why it is written this way**

- The payloads are real messages, saved when each sender version appeared. Hand-written test messages are written by the same person who wrote the code, with the same assumptions.
- Checking the numbers, not just that parsing worked, is what catches meaning changes. The forgotten `- rejects` parses perfectly.
- The pipeline is passed in as a `Func`, so the same suite can test today's code and a deliberately broken one (that is how the tests check the suite itself).
- Run it on every build. It costs milliseconds, and it is the only test that remembers what a 2019 collector sends.
