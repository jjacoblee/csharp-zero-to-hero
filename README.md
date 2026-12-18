<div align="center">

<img src="docs/media/banner.png" alt="C# zero to hero: learn modern C# and .NET by doing. 38 modules, 210+ exercises, 520 animations, 1,600+ tests, on .NET 10 and .NET Framework 4.8" width="100%">

<p><b>A course you do, not a course you watch.</b><br>
From your first line of C# to the topics senior .NET engineers are asked about, one failing test at a time.</p>

<p>
<a href="https://github.com/jjacoblee/csharp-zero-to-hero/actions/workflows/ci.yml"><img src="https://github.com/jjacoblee/csharp-zero-to-hero/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
<img src="https://img.shields.io/badge/.NET-10%20LTS-512BD4" alt=".NET 10 LTS">
<img src="https://img.shields.io/badge/C%23-14-239120" alt="C# 14">
<img src="https://img.shields.io/badge/.NET%20Framework-4.8-5C2D91" alt=".NET Framework 4.8">
<img src="https://img.shields.io/badge/modules-38-58a6ff" alt="38 modules">
<img src="https://img.shields.io/badge/tests-1%2C600%2B-3fb950" alt="1,600+ tests">
<a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-blue" alt="MIT license"></a>
</p>

<p>
<a href="docs/START-HERE.md"><b>Start here</b></a> ·
<a href="#quick-start">Quick start</a> ·
<a href="#roadmap">Roadmap</a> ·
<a href="#how-to-study-a-module">How to study</a> ·
<a href="docs/STUCK.md">Stuck?</a> ·
<a href="docs/GLOSSARY.md">Glossary</a>
</p>

<a href="docs/media/trailer.mp4"><img src="docs/media/trailer.gif" alt="Trailer: every exercise is a failing test, two animations for every exercise, 38 modules from first line to senior topics" width="880"></a>

<p><sub>The 45-second trailer. Click it for the <a href="docs/media/trailer.mp4">video you can pause</a>.</sub></p>

</div>

## What this is

A learn-by-doing course that takes you from your first lines of C# to the topics senior .NET
engineers are asked about: dependency injection, async, EF Core, testing, observability,
performance, concurrency, architecture, security and deployment. It is built on **.NET 10 (LTS)
and C# 14**: thirty-eight modules plus a capstone API that ties them together.

It is designed to be used **on your own**. Every module explains its topic in plain words with
diagrams, every exercise has a short animation, a step-by-step plan and hints you can reveal one
at a time, and the tests tell you immediately whether you got it right.

| | |
| --- | --- |
| **Every exercise is a failing test** | You write the code, run one command, and the test tells you at once whether it is right. A fresh clone is red on purpose: that is your progress bar. |
| **Two animations for every exercise** | One teaches the idea with pictures and no solution code. The other steps through the finished solution line by line, with the values as it runs. |
| **Made to be used alone** | Plain-words explanations, diagrams, hints you reveal one at a time, a guide for when you are stuck and a glossary. No instructor and no AI needed. |
| **The parts courses usually skip** | Retries and idempotency, messaging, durable workflows, devices and Windows services, written so that they also run on .NET Framework 4.8. |
| **Real problems, not puzzles** | Every module opens with a real-world example: a situation you will meet at work, what goes wrong, and the pattern that already solves it, next to the interview question it is usually reduced to. |

> **New to C#, or never used TypeScript?** Read [Start here](docs/START-HERE.md) first (15 minutes).
> The course was first written for a TypeScript developer, and those comparisons are still in
> each module as an optional extra, but nothing depends on them.

| If you want to... | Go to |
| --- | --- |
| set up and do your first exercise | [docs/START-HERE.md](docs/START-HERE.md) |
| get unstuck without anyone to ask | [docs/STUCK.md](docs/STUCK.md) |
| look up a word | [docs/GLOSSARY.md](docs/GLOSSARY.md) |
| see the whole path | [Roadmap](#roadmap) |

Every module has the same parts:

| Part | What it is |
| --- | --- |
| `README.md` | a **real-world example** (the situation, what goes wrong, the solved pattern), **In plain words** (the idea from scratch, diagrams, key terms), the deeper reference with TypeScript / Node comparisons, an animation of the idea behind every exercise, and what a senior engineer would point out |
| `Examples/` | runnable, passing tests that demonstrate each idea. Read them, change them, break them |
| `Exercises/` | **your work**: stubs that throw `NotImplementedException("TODO")` |
| `Tests/` | the tests that grade your exercises |
| `Solutions/` | reference implementations, plus a `README.md` that **explains every solution line by line** with an animation of the code running. Look only after an honest attempt |
| `media/` | the animations (`exN` = the idea, `solN` = the solution walkthrough): a GIF for the README and the same clip as a pausable `.mp4` video |

The two kinds of animation have different jobs. The one in the module README teaches the **concept**
and shows no solution code: watch it, then write the code yourself. The one in `Solutions/README.md`
steps through the **finished code** one line at a time, with the values at each step, so you can see
why it is written that way. The harder exercises have longer concept videos in several parts.

Here is a concept animation (module 07, exercise 1):

![Animated explanation of a dependency injection exercise](modules/07-dependency-injection/media/ex1.gif)

And a solution walkthrough (the same module, exercise 5):

![Line-by-line walkthrough of a solution](modules/07-dependency-injection/media/sol5b.gif)

## Quick start

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and an editor (VS Code with C# Dev Kit, Rider, or Visual Studio).

```bash
dotnet --version                              # 10.0.x
dotnet build                                  # everything compiles

# Work on a module
dotnet test --project modules/01-syntax-refresh --filter-namespace "*.Examples"   # read these first: green
dotnet test --project modules/01-syntax-refresh                                   # your exercises: red until you solve them

# Stuck? Run the same tests against the reference solutions
dotnet test --project modules/01-syntax-refresh -p:UseSolutions=true              # green

# One exercise at a time
dotnet test --project modules/01-syntax-refresh --filter-method "*Ex1*"
```

**A fresh clone is supposed to be red.** `dotnet test` on the whole repo fails until you have done
the exercises: that is your progress bar. `dotnet test -p:UseSolutions=true` runs everything
against the reference solutions and must always be green (it is what CI runs).

### Shortcuts

A `Makefile` wraps the common commands. Run `make` to see them all.

```bash
make list              # the modules
make examples M=07     # run a module's examples
make test M=07         # grade your exercises       (or: make test-07)
make test M=07 EX=3    # only exercise 3
make solutions M=07    # same tests, reference solutions
make watch M=07        # re-run on every save
make progress          # how many exercise tests pass, per module
make build | clean | rebuild | verify | format | vulnerable
make run               # start the capstone API
```

**On Windows** there is no `make`, so use the `course` command from the repo root instead. It
works in PowerShell and cmd with nothing extra to install:

```powershell
.\course                # list all commands
.\course test 07        # grade your exercises for module 07
.\course test 07 3      # only exercise 3
.\course examples 07
.\course solutions 07
.\course watch 07
.\course progress
.\course build          # also: clean, rebuild, verify, format, vulnerable, run ...
```

(`course.cmd` runs `scripts/course.ps1`. In Git Bash, `scripts/course.sh test 07` does the same.)

### How the switch works

`Exercises/` and `Solutions/` contain the same types in two namespaces (`M03.Linq.Exercises` and
`M03.Linq.Solutions`). The tests name neither. [`modules/Directory.Build.props`](modules/Directory.Build.props)
adds a *global using* for one of them depending on `-p:UseSolutions=true`. It is a nice first
taste of MSBuild, which module 17 returns to.

## Roadmap

```mermaid
flowchart TB
    subgraph R["Refresher: the language"]
      direction LR
      m01["01 Syntax"] --> m02["02 Types and records"] --> m03["03 LINQ"]
    end
    subgraph I["Intermediate: the platform"]
      direction LR
      m04["04 async/await"] --> m05["05 Generics, delegates"] --> m06["06 Exceptions, disposal"]
      m06 --> m07["07 Dependency injection"] --> m08["08 Configuration"] --> m09["09 Web APIs"]
    end
    subgraph A["Advanced: real services"]
      direction LR
      m10["10 EF Core"] --> m21["21 SQL Server"] --> m11["11 Testing"] --> m12["12 Observability"] --> m13["13 HTTP resilience"] --> m14["14 Background work"]
    end
    subgraph E["Expert"]
      direction LR
      m15["15 Performance"] --> m16["16 Concurrency"] --> m17["17 Source generators"]
      m17 --> m18["18 Architecture"] --> m19["19 Security"] --> m20["20 Deployment"]
    end
    R --> I --> A --> E
    FX["22 .NET Framework<br/>the bridge for classic Windows-only .NET"]
    I -.-> FX
    subgraph INT["Integration: systems that talk to each other (runs on .NET Framework too)"]
      direction LR
      m23["23 APIs and webhooks"] --> m24["24 Resilience and idempotency"] --> m25["25 Messaging and eventual consistency"]
      m25 --> m26["26 State machines and durable workflows"] --> m27["27 Batching, chunking, caching and loaders"] --> m28["28 Real time and devices"] --> m29["29 Windows services and on-premises operations"]
    end
    FX -.-> INT
    subgraph PLANT["On the plant floor: software that touches machines (runs on .NET Framework too)"]
      direction LR
      m30["30 Concurrency in control software"] --> m31["31 Time, clocks and units"] --> m32["32 Fail-safe design"]
      m32 --> m33["33 Changing a running plant"] --> m34["34 Legacy code"] --> m35["35 Production debugging"]
    end
    INT -.-> PLANT
    subgraph SQLD["SQL Server in depth (runs on .NET Framework too)"]
      direction LR
      m36["36 Advanced T-SQL, and SQL or C#"] --> m37["37 Performance and concurrency"] --> m38["38 Across databases and servers"]
    end
    m21 -.-> SQLD
    I -.-> CAP(["Capstone: Task tracker API<br/>start after 09, extend with every later module"])
    A -.-> CAP
    E -.-> CAP
```

| # | Module | Level | You will be able to |
| --- | --- | --- | --- |
| 01 | [Syntax refresh](modules/01-syntax-refresh) | refresher | read and write modern C# without translating in your head |
| 02 | [Types, records, nullability, pattern matching](modules/02-types-records-nullability) | refresher | model data with records, structs and exhaustive `switch` |
| 03 | [LINQ](modules/03-linq) | refresher | filter, transform and group collections, and know when a query is deferred |
| 04 | [async/await: `Task` vs `Promise`](modules/04-async-await) | intermediate | write cancellable, throttled, deadlock-free async code |
| 05 | [Generics, delegates and events](modules/05-generics-delegates) | intermediate | design constrained generic APIs, use variance and generic math |
| 06 | [Exceptions, `Result` and disposal](modules/06-exceptions-disposal) | intermediate | choose exceptions vs results; own `IDisposable` correctly |
| 07 | [Dependency injection deep dive](modules/07-dependency-injection) | intermediate → advanced | explain lifetimes, keyed services, decorators, captive dependencies |
| 08 | [Configuration and options](modules/08-configuration-options) | intermediate | bind, validate and reload configuration the idiomatic way |
| 09 | [Minimal APIs and middleware](modules/09-minimal-apis-middleware) | intermediate | build an HTTP API with filters, problem details and a real pipeline |
| 10 | [Entity Framework Core](modules/10-efcore) | intermediate → advanced | model, query and update data without N+1 or lost updates |
| 11 | [Testing](modules/11-testing) | intermediate → advanced | test time, fakes and whole apps with `WebApplicationFactory` |
| 12 | [Logging and observability](modules/12-logging-observability) | intermediate → advanced | emit structured logs, metrics and traces |
| 13 | [`HttpClient` and resilience](modules/13-http-resilience) | advanced | call other services with typed clients, retries and circuit breakers |
| 14 | [Background services](modules/14-background-services) | advanced | run timers and queue workers inside the host, and stop them cleanly |
| 15 | [Performance](modules/15-performance) | expert | measure with BenchmarkDotNet; cut allocations with `Span<T>` |
| 16 | [Concurrency and channels](modules/16-concurrency-channels) | expert | reason about races, locks, single-flight caches and pipelines |
| 17 | [Source generators](modules/17-source-generators) | expert | write a Roslyn incremental generator and test it |
| 18 | [Architecture](modules/18-architecture) | expert | build a rich domain model, a mediator and a vertical slice, and argue the trade-offs |
| 19 | [Security](modules/19-security-auth) | expert | implement JWT auth, policies, resource-based authorization, password hashing |
| 20 | [Deployment](modules/20-deployment-containers) | advanced → expert | configure by environment, add health probes, containerise, run CI |
| 21 | [SQL Server](modules/21-sql-server) | intermediate → advanced | connect to SQL Server and query it with ADO.NET, Dapper, EF Core LINQ and raw SQL. **Do it right after 10** |
| 22 | [.NET Framework for modern .NET developers](modules/22-dotnet-framework) | intermediate | work on the classic Windows-only .NET Framework: C# 7.3, `web.config`, the async deadlock, DI without a built-in container. **Do it early if your job is on Framework** |
| 23 | [APIs and webhooks](modules/23-apis-webhooks) | intermediate → advanced | call APIs safely (status codes, idempotency keys, paging) and receive and send webhooks (signatures, duplicates, retries), on ASP.NET Core and on Web API 2. Runs on .NET Framework too |
| 24 | [Resilience and idempotency](modules/24-resilience-idempotency) | advanced | retry with exponential backoff and jitter, classify failures, bound calls with timeouts, and make endpoints and message consumers safe to hit twice (idempotency keys, sequence numbers, facts over changes) |
| 25 | [Messaging and eventual consistency](modules/25-messaging-consistency) | advanced | change your database and announce it without a dual write (outbox), consume each message once (inbox), settle queue messages (complete, abandon, dead-letter), undo a half-finished process with a saga, and reconcile two systems that drifted apart |
| 26 | [State machines and durable workflows](modules/26-state-machines-workflows) | advanced | model a life cycle as a state machine with guards and history, store state safely with optimistic concurrency, and build a durable workflow engine in plain .NET: checkpoints, retries and timers stored in a table, compensation that survives restarts, and a poller with leases |
| 27 | [Batching, chunking, caching and loaders](modules/27-batching-caching-loaders) | advanced | save round trips and memory: lazy chunking, micro-batching by size or time, a bulk load that isolates bad rows, keyset paging, a cache with expiry and invalidation, a cache that serves the last known value when its source is down, and a loader that turns N+1 queries into one |
| 28 | [Real time and devices](modules/28-realtime-devices) | advanced | from the machine to the screen: MQTT topic filters, a Modbus request with its checksum, a response parser that tells a refusal from garbage, report by exception with a deadband, store and forward for a dead link, a SignalR-style hub with groups, and a monitor that knows when a device went quiet |
| 29 | [Windows services and on-premises operations](modules/29-windows-services-operations) | advanced | code that runs for months with nobody watching: a worker loop that survives bad rounds, start and stop as Windows expects them (with a `ServiceBase` shell and a `BackgroundService` shell), layered configuration, secrets kept out of files and logs, W3C trace ids across programs, an ambient trace context, and health checks |
| 30 | [Concurrency in control software](modules/30-control-concurrency) | expert | keep machines and screens safe from each other's threads: one owner per device, snapshots that fifty readers share without a lock, a scan loop that does not drift, ordered work per line, a screen that repaints a few times a second, lock ordering, and a supervisor that restarts loops and stops them on time |
| 31 | [Time, clocks and units](modules/31-time-clocks-units) | advanced | get time and units right on the plant floor: shifts across daylight saving changes, downtime from a monotonic clock, a PLC clock nobody set, raw counts to engineering units with a quality, counter rollover versus reset, and quantities that know their unit |
| 32 | [Fail-safe design](modules/32-fail-safe-design) | advanced | write software that touches machines without hurting anyone: setpoint limits, select before operate, commands that expire, read-back after every write, a heartbeat watchdog that drives a safe state, and a tamper-evident audit trail |
| 33 | [Changing a running plant](modules/33-versioning-rollout) | advanced | release while the plant keeps running: tolerant readers, versioned messages with an upgrade chain, expand, migrate and contract for a database column, feature flags by line and plant, blue/green switching with a one-step rollback, and a compatibility suite of every message ever sent |
| 34 | [Legacy code](modules/34-legacy-code) | advanced | change code you are afraid to touch: a golden master, combination testing, seams, a sprout for a new feature, a strangler router that moves one operation at a time, and a parallel run that compares old and new on real traffic |
| 35 | [Production debugging](modules/35-production-debugging) | advanced | find out why it broke: alerts with hysteresis, percentiles instead of averages, a hang read from thread dumps, a leak found in heap snapshots, the change that caused it found by bisecting, and one timeline from many logs with skewed clocks |
| 36 | [Advanced T-SQL, and SQL or C#](modules/36-advanced-tsql) | advanced | answer real plant questions in one query: the latest reading per machine, counter deltas across PLC restarts, downtime per shift, an equipment tree, set-based saves with table-valued parameters, a temporal table's history, and decide what belongs in SQL, in C# or in LINQ (EF6 on Framework). Runs on .NET Framework too |
| 37 | [SQL Server performance and concurrency](modules/37-sql-performance) | advanced | measure a query by its logical reads, write conditions an index can use, design an index for a query, read an execution plan, read without waiting and without lying (snapshot), make deadlocks rare and harmless, and delete a year of data without stopping the plant |
| 38 | [Across databases and servers](modules/38-across-databases) | advanced | reach other databases through synonyms, change two databases in one transaction without MSDTC, keep a copy in sync with change tracking, prove two systems agree, choose per read between primary and replica, and join two servers' data in code |
| ★ | [Capstone: Task tracker API](capstone) | all | extend a real service through eleven staged challenges |

**Working on the classic .NET Framework (4.x)?** The course is written for modern .NET, and about
half of it applies unchanged. [Module 22](modules/22-dotnet-framework) is the bridge, and every
other module has a short box, "On .NET Framework", that says what is different there. A good order
is 01 → 04, then 22, then the rest.

Roughly 147 hours of focused work. Modules 01–03 are a weekend refresher. If dependency injection
is the urgent need, the fast path is **01 → 02 → 04 → 07 → 08 → 09 → 11**, then the capstone.

## How to study a module

1. Read **In plain words** at the top of the module README, including the diagrams and the key terms.
2. Run the examples and read them like prose. Change an assertion and predict the failure before you run it.
3. Do the exercises in order. For each one: watch the animation, read the plan, write the code, run that one test.
4. Red? Read the message, then open one hint. [When you are stuck](docs/STUCK.md) has the full procedure.
5. Green? Open `Solutions/README.md` and watch that exercise solved line by line. Where your code differs, work out which is better and why.
6. Read the rest of the README (the deeper reference, and the TypeScript comparison if that helps you).
7. Read "Things a senior would point out". Those are the review comments you will soon be writing.
8. Apply it in the capstone challenge for that module.

## Repository layout

```
global.json                 SDK version and the test runner (Microsoft.Testing.Platform)
Directory.Build.props       settings shared by every project (target framework, nullable, ...)
Directory.Packages.props    every NuGet version in one place (central package management)
CSharpZeroToHero.slnx       the solution (new XML format)
modules/NN-topic/           one lesson project per module: README, Examples, Exercises, Solutions, Tests, media
docs/                       Start here, the stuck guide, the glossary, and the banner and trailer (docs/media)
visuals/                    the Manim source of every animation (see visuals/README.md)
capstone/                   TaskTracker.Api, its tests, Dockerfile and compose file
.github/workflows/ci.yml    build + test against the reference solutions
```

## Notes

- **Why .NET 10 and not the newest release?** .NET 10 is the current long-term-support release,
  which is what most companies run in production. To try a newer SDK, change `global.json` and
  `TargetFramework` in `Directory.Build.props`; everything else should carry over.
- Tests use **xUnit v3** on Microsoft.Testing.Platform, so the commands are `dotnet test --project <dir>`
  with `--filter-namespace`, `--filter-class` and `--filter-method` (not the older `--filter "FullyQualifiedName~..."`).
- Module 15's benchmarks run separately: `dotnet run -c Release --project modules/15-performance/Benchmarks`.
- Module 11 keeps one test intentionally skipped; it demonstrates `Skip`.
- The animations are made with [Manim Community](https://www.manim.community/). Their source is in
  [`visuals/`](visuals/README.md); `visuals/render.sh` regenerates them. Every animation exists twice in
  a module's `media/` folder: `exN.gif` (shown in the README) and `exN.mp4` (a video you can pause).
  You do not need Manim to take the course.
- The diagrams are [Mermaid](https://mermaid.js.org/). GitHub renders them; in VS Code install the
  "Markdown Preview Mermaid Support" extension to see them in the preview.

## License

[MIT](LICENSE). Use the course, the code and the animations however you like; keep the copyright notice.
