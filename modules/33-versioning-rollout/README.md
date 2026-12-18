# 33 · Changing a running plant: versions, rollout and rollback

**Level:** advanced · **Time:** 4–5 hours · **Prerequisites:** 21, 22, 23 (25, 29 and 32 help)

> **Who this is for:** your software runs in more than one place, and you cannot stop all of them
> at once: collectors in four plants, a service per line, an MES that other programs read from.
> Each plant upgrades on its own weekend. This module is about changing such a system while it
> keeps running: messages and tables that old and new code both understand, features that are
> switched on one line at a time, and releases that can go back in seconds.

<!-- real-world:start -->
## Real-world example

**The situation.** You release version 3 of the production-count collector at plant A on Saturday
night. It works. On Monday the MES consumer, also upgraded, starts rejecting every message from
plant B, which still runs version 2 and will not upgrade for six weeks. The same release renamed
a column, and the quality team's Excel report, which nobody knew existed, shows zeros. At 05:30
you decide to go back, and find that the old version was overwritten and the database change
cannot be undone before the 06:00 shift.

**What goes wrong.** The release assumed that everything changes at the same moment. In a plant it
never does: senders and readers upgrade at different times, unknown programs read your tables,
and a release window is a few hours on a weekend.

**The solved pattern.** **Make every change additive, readable by old and new code, and
reversible.** Readers ignore what they do not know; messages carry a version and are upgraded in
small steps; a column is renamed in three releases (expand, migrate, contract), never one; new
features ship switched off and are turned on per line, then per plant; a release is installed
next to the old one and the traffic switches in one step, both ways. Every large company that
cannot stop its systems works this way: Google calls it "never a big bang", Amazon "two-way
doors", and the database community "parallel change".

**Interview version:** "What is the difference between PUT and PATCH?"
**Job version:** ship a change to six plants over two months, with old and new versions running
side by side the whole time, and a way back at every step.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

When you change a program on your own PC, there is one version: the new one. In a plant there
are always **several versions running at the same time**:

```mermaid
flowchart LR
    a["plant A collector<br/>version 3"] -->|"messages v3"| q[["queue"]]
    b["plant B collector<br/>version 2 (upgrades in 6 weeks)"] -->|"messages v2"| q
    c["2019 collector, line 1<br/>version 1 (nobody dares touch it)"] -->|"messages v1"| q
    q --> mes["MES consumer<br/>must read all three"]
    mes --> db[("table")]
    db --> r1["your report"]
    db --> r2["quality team's Excel<br/>(you did not know)"]
```

So every change has to work in the **in-between time**, when some parts are old and some are
new. Four habits make that possible:

1. **Add, don't change.** A new field, a new column, a new endpoint: old code ignores what it does
   not know. Renaming or removing something is done in several steps, months apart.
2. **Be tolerant when you read.** Accept messages with fields you do not know, keep those fields,
   and use defaults for optional fields that are missing. Be strict only about what you need.
3. **Ship switched off.** New code is installed everywhere but does nothing until a **feature
   flag** turns it on: first for one line, then one plant, then all. A **kill switch** turns it off
   in seconds.
4. **Always have a way back.** Install the new version next to the old one, switch the traffic, and
   watch. If it goes wrong, switch back: one step, seconds, no reinstall.

### Key terms

| Term | Meaning |
|---|---|
| **backward compatible** | new code still works with old data and old senders |
| **forward compatible** | old code still works with data from newer senders (it ignores what it does not know) |
| **tolerant reader** | a reader that takes only what it needs and ignores (and keeps) the rest |
| **message version** | a number in every message that says which format it is in |
| **upgrade chain** | small steps that each lift a message one version up: v1 to v2, v2 to v3 |
| **expand / migrate / contract** | changing a database in three releases: add the new, move to it, remove the old |
| **backfill** | copying existing data into a new column or table, in small batches |
| **feature flag** | a setting that switches a feature on or off without a release |
| **kill switch** | a flag that switches a feature off everywhere at once |
| **ring (canary) rollout** | turning something on for a small group first, then larger ones |
| **blue/green deployment** | two installations side by side; traffic moves from one to the other in one step |
| **rollback** | going back to the previous version |
| **semantic versioning** | MAJOR.MINOR.PATCH: breaking, additive, fix |
| **contract test** | a test that runs real messages from every version through today's code |
<!-- plain-words:end -->

> **On .NET Framework:** everything here runs on Framework 4.8. Json.NET (`JObject`) is the JSON
> library of the Framework world and works the same on modern .NET; `System.Text.Json` has
> `JsonNode` for the same job on .NET 6+. Feature flags: `Microsoft.FeatureManagement` targets
> .NET Standard 2.0, so it runs on Framework too, or keep flags in your own settings table as
> exercise 4 does. Blue/green on Windows servers is usually two IIS sites or two service
> installations with a switch in the load balancer, an IIS binding, or a service that is started
> and stopped; exercise 5's `ISlotHost` stands for whichever you have.

## What you need

- Modules 21 (SQL Server), 22 (C# 7.3) and 23 (APIs and JSON with Json.NET).
- Helpful: 25 (queues), 29 (Windows services, health checks) and 32 (fail-safe defaults).
- No database and no servers. The table, the two installation slots and the flags are fakes in
  `Support/`.

## The short version, for experienced developers

- Messages: a version field, a tolerant reader for the newest version, and an upgrade chain of
  pure functions `vN -> vN+1`. Unknown fields are kept and forwarded. A message from a newer
  version than you know is parked, never guessed at.
- Databases: expand (add nullable), migrate (dual-write, read-new-fall-back-to-old, backfill in
  batches), contract (drop) only when no old reader is left anywhere. Each step is its own release
  and can be rolled back on its own.
- APIs: add, don't change; a new version (`/v2/`) for breaking changes, the old one kept until its
  last caller is gone (measure that).
- Feature flags evaluated most specific first: line, plant, global, with a kill switch on top and
  "unknown means off".
- Releases: side-by-side install, health-gated switch, automatic rollback on error rate in a
  watch window, the old version kept for a manual rollback.
- Contract tests: real payloads from every version, checked into the repo, run on every build.

| You know (TypeScript / web) | Here |
|---|---|
| `zod` `.passthrough()` / `.strip()` | the tolerant reader: validate what you need, keep the rest |
| Redux persist `migrate` with numbered migrations | the message upgrade chain |
| Prisma or Knex migrations | expand / migrate / contract, done as separate releases |
| LaunchDarkly, Unleash, GrowthBook | `RolloutFlags` with plant and line targeting |
| Vercel preview and instant rollback, Kubernetes rolling updates | blue/green with an automatic rollback |
| semver ranges in `package.json` | semantic versions for your own libraries and message contracts |
| Pact contract tests | the compatibility suite of saved payloads |

## Messages that outlive their senders

```mermaid
flowchart LR
    v1["v1 2019<br/>line, count, rejects"] -->|"V1ToV2<br/>good = count - rejects"| v2["v2<br/>version, lineId, good, scrap"]
    v2 -->|"V2ToV3<br/>shift = unknown"| v3["v3 (current)<br/>+ shift"]
    v3 --> reader["ONE tolerant reader<br/>for v3"]
```

Two rules make messages last:

- **The reader is tolerant.** It requires `lineId`, `good` and `scrap`, takes `shift` if it is
  there, and **keeps** every field it does not know. A collector that adds `oee` next month does
  not break anything, and the field reaches whoever needs it.
- **Old versions are upgraded, not re-implemented.** There is one reader, for the newest version.
  Older messages go through small steps first. A step can change meaning, not only names: in v1,
  `count` included the rejects, so `good = count - rejects`. That knowledge lives in one function,
  with a test, forever.

A message with a **higher** version than you know is the one case to refuse: park it in a dead
letter queue (module 25) and alarm. Guessing what a v4 field means is how wrong numbers get into
reports.

## Changing a table that 20 programs read

You want to rename `Count` to `GoodCount`. One `sp_rename` breaks every program that is not
upgraded in the same second, including the ones you do not know about. Three releases instead:

| Step | Database | Code | Can go back? |
|---|---|---|---|
| **Expand** | `ALTER TABLE Counts ADD GoodCount bigint NULL` | unchanged | yes, drop the empty column |
| **Migrate** | backfill `GoodCount` from `Count` in batches | write both, read `GoodCount ?? Count` | yes, old code still works |
| **Contract** | `ALTER TABLE Counts DROP COLUMN Count` | `GoodCount` only | not easily: do it last, weeks later |

```sql
-- Backfill in small batches: each one is a short transaction, so the line's inserts never wait long.
UPDATE TOP (5000) Counts SET GoodCount = Count WHERE GoodCount IS NULL AND Count IS NOT NULL;
-- repeat until @@ROWCOUNT = 0, with a pause between batches during production hours
```

The contract step waits for **evidence**: no rows left to backfill, and no program still running
the old code. Ask the database who still reads the old column (Query Store or Extended Events,
module 37's tools) rather than trusting a list of programs.

## Features that ship switched off

A feature flag separates **deploying** code from **releasing** a feature. The new OEE screen is
installed in every plant in the normal release, switched off. Then:

```mermaid
flowchart LR
    r0["ring 0<br/>one pilot line<br/>berlin / L3"] --> r1["ring 1<br/>the pilot plant<br/>berlin"]
    r1 --> r2["ring 2<br/>every plant"]
    r2 -. "something wrong" .-> k["kill switch<br/>off everywhere, now"]
```

Each ring runs for days, with someone watching. The rule for evaluating a flag is "most specific
wins": a setting for this line beats one for this plant, which beats the global default. The kill
switch beats all of them, and an **unknown** flag is off, so a typo in a flag name never switches
anything on.

Flags are debt. Each one doubles the paths through the code. Remove a flag (and the old path) as
soon as it is on everywhere and stable; a flag that has been on for a year is just a confusing
`if`.

## Releases with a way back

```mermaid
sequenceDiagram
    participant R as Release script
    participant G as green (idle)
    participant LB as Router
    participant B as blue (live, 2.4.0)
    R->>G: install 2.5.0, start
    R->>G: health? health? health? (3 in a row)
    R->>LB: route to green
    R->>G: error rate? (watch window)
    alt error rate too high
        R->>LB: route back to blue
        R->>G: stop
    else fine
        Note over B: 2.4.0 stays installed for a manual rollback
    end
```

The new version never overwrites the old one. It is installed in the idle slot, started, and has
to be healthy several times in a row (module 29's health checks) before it gets any traffic. The
switch is one step. For a while afterwards the error rate is watched, and a bad one switches back
automatically, also in one step. Only database changes need care: they must work with both
versions, which is what expand/migrate/contract is for.

## How large companies handle it

| Pattern | What it means | Where it comes from |
|---|---|---|
| Tolerant reader, must-ignore | readers keep and forward what they do not understand | Postel's law, Martin Fowler, Protocol Buffers' unknown fields |
| Versioned messages, upgrade on read | old formats are upcast to the current one | event sourcing "upcasters", Avro and Protobuf schema evolution |
| Expand / migrate / contract | schema changes in backward-compatible steps | "parallel change", Stripe's and GitHub's online migrations |
| Deploy is not release | code ships dark; flags release features | Facebook Gatekeeper, LaunchDarkly, Azure App Configuration |
| Rings and canaries | small blast radius first | Windows Update rings, Google's canarying |
| Blue/green, instant rollback | two environments, switch traffic | Martin Fowler, Azure deployment slots, Kubernetes |
| Contract tests from real payloads | every version ever sent stays a test | Pact, Protobuf breaking-change checks |
| Semantic versioning | the version number says who must care | semver.org, NuGet |

## Run it

```bash
make examples M=33     # Windows: .\course examples 33    the tour in Examples/RunningPlantTour.cs
make test M=33         # Windows: .\course test 33        your exercises
make solutions M=33    # Windows: .\course solutions 33   the reference solutions
```

Read `Examples/RunningPlantTour.cs` first. It breaks a strict reader with one new field, lifts
every saved message to version 3, renames a column in three releases, rolls a flag out ring by
ring and kills it, lets a bad release roll itself back, and sorts version numbers into patch,
minor and major.

## Exercises, step by step

The files are in `Exercises/`. Everything is C# 7.3, and on Windows every test runs on .NET
Framework 4.8 and on .NET 10.

| # | You build | So that |
|---|---|---|
| 1 | the tolerant reader | a sender that adds a field breaks nothing, and every real problem is reported at once |
| 2 | the message upgrader | messages from every version ever sent are read by one reader |
| 3 | expand, migrate, contract | a column is renamed while old and new programs both run |
| 4 | rollout flags | a feature is switched on per line and plant, and off everywhere in seconds |
| 5 | the release switcher | a release goes live in one step and back in one step |
| 6 | the compatibility suite | every saved message is checked against today's code on every build |

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · Read what you need, keep the rest: `TolerantReader`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Read a version 3 production message. File: `Exercises/TolerantReader.cs`. You write `ReadCount`
and `Read`.

**New ideas you will use**

- `JObject.Parse(json)` (Json.NET, module 23) gives a tree you can ask by name: `message["good"]` is a `JToken`, or null when the property is missing.
- `token.Type` is `JTokenType.Integer`, `Float`, `String`, `Null` and so on. `token.Value<long>()` converts.
- `message.Properties()` lists every property, with `Name` and `Value`.
- A `List<string>` of errors that every check adds to, instead of returning at the first problem.

**A plan in plain words**

`ReadCount(message, name, errors)`:

1. Missing or JSON null: error "is missing", return 0.
2. Integer: its value. Float without a fraction: that value. Anything else: error "must be a whole number".
3. Negative: error "cannot be negative".

`Read(json)`:

1. Parse; a `JsonReaderException` means one error, "not a JSON object".
2. Check `version` is the integer 3, `lineId` is a non-empty string.
3. Read `good` and `scrap`; `shift` or "unknown".
4. Copy every property whose name is not known into the unknown dictionary.
5. Errors: a result without a report. Otherwise the report.

<details>
<summary>Hint 1</summary>

```csharp
else if (token.Type == JTokenType.Float && token.Value<double>() % 1 == 0)
{
    value = (long)token.Value<double>();
}
```

`% 1` is the remainder after dividing by 1: 0 for `410.0`, 0.5 for `410.5`. A sender that
writes `410.0` means 410; one that writes `410.5` has a bug you should hear about.

</details>

**Common mistakes**

- `MissingMemberHandling.Error`, or any reader that fails on an unknown field. The first new field from any sender stops the plant's data.
- Dropping unknown fields. A consumer in the middle that forwards messages must not lose what a newer sender added for a newer receiver.
- Returning at the first error. The sender fixes one thing, deploys, and finds the next.

**Check it:** `make test M=33 EX=1` &nbsp;·&nbsp; Windows: `.\course test 33 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Every version, one reader: `MessageUpgrader`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Lift any message to version 3, one version at a time. File: `Exercises/MessageUpgrader.cs`. The
table of steps is written; you write the two steps and `Upgrade`.

**New ideas you will use**

- `new JObject { { "version", 2 }, ... }` builds a JSON object in code.
- `token.DeepClone()` copies a JSON tree, so a step never changes the message it was given.
- A `Dictionary<int, Func<JObject, JObject>>`: "from version N, call this step".
- `message.ToString(Formatting.None)`: compact JSON, one line.

**A plan in plain words**

1. `V1ToV2`: `good = count - rejects` (missing rejects is 0), `scrap = rejects`, `lineId = line`; copy every other property.
2. `V2ToV3`: a copy with `version` 3 and `shift` "unknown" if it has none.
3. `Upgrade`: no version means 1; newer than 3 throws `NewerVersionException`; while below 3 apply `Steps[version]`.

<details>
<summary>Hint 1</summary>

```csharp
while (version < Current)
{
    message = Steps[version](message);
    version = message.Value<int>("version");
}
```

</details>

**Common mistakes**

- Renaming `count` to `good` without subtracting the rejects. The names match; the numbers are wrong by every reject since 2019. Exercise 6 catches exactly this.
- A step that jumps straight from v1 to v3. The next format change then needs a v1-to-v4 step as well; small steps compose.
- Treating an unknown newer version as the current one.

**Check it:** `make test M=33 EX=2` &nbsp;·&nbsp; Windows: `.\course test 33 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · Rename a column without stopping anyone: `TransitionRepository`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Write the code that runs during the **migrate** step, and the check that says when the
**contract** step is safe. File: `Exercises/TransitionRepository.cs`. You write `Save`, `Load`,
`Backfill` and `CanContract`.

**New ideas you will use**

- `FakeTable` (in `Support/`): `Set(id, column, value)`, `Get(id, column)` (null when empty), `Ids`, `Has(column)`, `AddColumn`, `DropColumn`.
- The `??` operator: `a ?? b` is `a`, or `b` when `a` is null.
- `Convert.ToInt64(object)` turns a stored number back into a `long`.
- LINQ `Where`, `Take`, `Any`, `All` (module 03).

**A plan in plain words**

1. `Save`: set `GoodCount` and `Count` to the value.
2. `Load`: `GoodCount ?? Count`, as a long.
3. `Backfill(batchSize)`: ids where `GoodCount` is null and `Count` is not, at most `batchSize` of them; copy; return how many.
4. `CanContract`: the new column exists, no row has it null, and no running program is `OldColumnOnly`.

<details>
<summary>Hint 1</summary>

```csharp
var todo = _table.Ids
    .Where(id => _table.Get(id, NewColumn) == null && _table.Get(id, OldColumn) != null)
    .Take(batchSize)
    .ToList();
```

`ToList()` matters: it finishes the query before the loop starts changing the table.

</details>

**Common mistakes**

- Writing only the new column. A plant still on the old version reads `Count` and sees yesterday's number.
- A backfill that overwrites values the new code already wrote.
- One huge backfill. On a real table it locks rows for minutes, during production.
- Contracting because "everything is upgraded", without checking. The quality team's Excel sheet is not on your list.

**Check it:** `make test M=33 EX=3` &nbsp;·&nbsp; Windows: `.\course test 33 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · One line, one plant, everyone: `RolloutFlags`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Decide whether a feature is on for a given line of a given plant, and why. File:
`Exercises/RolloutFlags.cs`. `Define` and `IsOn` are written; you write `Decide`.

**New ideas you will use**

- `FlagRule` (in `Support/`): `GlobalDefault`, `Killed`, `TryGetPlant(plant, out on)` and `TryGetLine(plant, line, out on)`.
- `FlagDecision(on, because)` with a `FlagReason`, so support can answer "why is it on at line 3?" without reading code.
- `StringComparer.OrdinalIgnoreCase` for names people type.

**A plan in plain words**

1. Unknown feature: off.
2. Killed: off.
3. A line override: use it. A plant override: use it.
4. Otherwise the global default.

<details>
<summary>Hint 1</summary>

```csharp
bool on;
if (rule.TryGetLine(plant, line, out on)) return new FlagDecision(on, FlagReason.LineOverride);
```

</details>

**Common mistakes**

- Checking the plant before the line. Then a line cannot be excluded from a plant-wide rollout (the line with the old scanner).
- An unknown flag that defaults to on.
- A kill switch that is checked after the overrides. When it is needed, it must win.

**Check it:** `make test M=33 EX=4` &nbsp;·&nbsp; Windows: `.\course test 33 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · Live in one step, back in one step: `ReleaseSwitcher`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Release a version into the idle slot, switch the traffic only when it is healthy, and switch back
automatically if errors rise. File: `Exercises/ReleaseSwitcher.cs`. The constructor and `Other`
are written; you write `Release` and `Rollback`.

**New ideas you will use**

- `ISlotHost` (in `Support/`): `ActiveSlot`, `VersionIn`, `Install`, `Start`, `Stop`, `RouteTo`, `IsHealthy`, `ErrorRate`. `FakeSlotHost` scripts the answers and logs every action.
- "In a row": a counter that goes up on a good answer and back to 0 on a bad one.
- `ReleaseResult(outcome, activeSlot, activeVersion)`.

**A plan in plain words**

1. Remember the active slot; install and start the version in the other one.
2. Ask its health up to `healthChecks` times; stop when `healthyInARow` good answers in a row have come. Not reached: stop it, `NeverHealthy`.
3. Route to it.
4. Watch the error rate `watchChecks` times; above the limit: route back, stop the new slot, `RolledBack`.
5. `Completed`, with the old slot left as it is.

`Rollback`: if the other slot has a version, start it and route to it.

<details>
<summary>Hint 1</summary>

```csharp
var inARow = 0;
for (var check = 0; check < _healthChecks && inARow < _healthyInARow; check++)
{
    inARow = _host.IsHealthy(idle) ? inARow + 1 : 0;
}
```

</details>

**Common mistakes**

- Installing over the running version. There is nothing to go back to.
- Switching on the first healthy answer. A service that crashes 20 seconds after start looks healthy once.
- Stopping the old version right after the switch. The first problem appears ten minutes later, and the rollback now takes a reinstall.
- A rollback that is a different procedure from the release. Practise it; it should be the same one step in the other direction.

**Check it:** `make test M=33 EX=5` &nbsp;·&nbsp; Windows: `.\course test 33 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · Every message ever sent, on every build: `CompatibilitySuite`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

Run a set of saved real messages through today's code and list every difference. File:
`Exercises/CompatibilitySuite.cs`. `Pipeline` is written; you write `Run`.

**New ideas you will use**

- `SavedPayload` (in `Support/`): a name, the raw JSON, and what it is known to mean. `SavedPayloads.All()` holds the samples; in a real repository they are files, and every new sender version adds one.
- `Func<string, ProductionReport>`: the pipeline is passed in, so the same suite can test today's code and a deliberately broken one.
- `try`/`catch (Exception)` around each payload, so one failure does not hide the next.
- `Compare(failures, name, field, expected, actual)` is written for you: it adds the line when the two values differ.

**A plan in plain words**

For each payload: run the pipeline. It throws: add "name: threw Type: message", next payload.
Otherwise `Compare` its `LineId`, `Good` and `Scrap` with what the payload means. Return the
list.

<details>
<summary>Hint 1</summary>

```csharp
catch (Exception error)
{
    failures.Add(payload.Name + ": threw " + error.GetType().Name + ": " + error.Message);
    continue;
}
```

</details>

**Common mistakes**

- Testing only with messages you wrote by hand for the test. The value of this suite is that the payloads are **real**, including the odd ones (410.0, a missing field, an extra field).
- Stopping at the first failure.
- Comparing only that parsing succeeded. The forgotten `- rejects` in exercise 2 parses perfectly.

**Check it:** `make test M=33 EX=6` &nbsp;·&nbsp; Windows: `.\course test 33 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

## Things a senior would point out

- **Assume you do not know all your readers.** Tables, files and messages are read by programs
  you have never heard of. Additive changes are the only ones that are safe without a census.
- **Every release has a written way back, tested before the window.** "We'll fix forward" at
  05:45 before a shift is a plan to be late.
- **Separate the database release from the code release.** A schema change that both versions
  can use lets you roll the code back without touching the data.
- **Never rename on the wire.** A field name in a message is forever. Add the new one, keep
  sending the old one until the last reader is gone.
- **Keep the payloads.** Every time a sender changes, save a real message from it in the test
  folder. They are the cheapest regression tests you will ever write.
- **Remove flags.** Put a removal date on every flag when you add it.
- **Change one thing per release in a plant.** When the Monday shift report is wrong, you want
  one suspect, not five.
- **Version what you share.** A NuGet package used by six plant services follows semantic
  versioning, and a MAJOR bump comes with a migration note.
- **Release when people can watch.** Not at 17:00 on Friday, and not the night before a customer
  audit.

**Where next:** module 34 is about the code you did not write and are afraid to touch. Module 35 is
about what to do when production breaks anyway.
