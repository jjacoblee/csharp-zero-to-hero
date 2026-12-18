# Start here

This page is for you if you are new to C#, or have never used TypeScript, or simply want to know
how to use this course without anyone to ask. It takes about fifteen minutes.

## What you need to know already

You should have written some code in *any* language: you know what a variable, an `if`, a loop and
a function are. Nothing else is assumed. Every module README starts with a section called
**In plain words** that explains the topic from the ground up, with pictures and a table of key
terms.

Many READMEs also contain a section comparing C# with TypeScript. **That section is optional.**
It is a shortcut for people who know TypeScript. If you do not, skip it: nothing later depends on
it.

## The words used on every page

```mermaid
flowchart LR
    A["Source code<br/>text files ending in .cs"] -- "dotnet build<br/>(the compiler)" --> B["Program<br/>a .dll file"]
    B -- "dotnet test" --> C["Test results<br/>passed / failed"]
    B -- "dotnet run" --> D["A running app"]
```

| Word | Meaning |
| --- | --- |
| **C#** | the programming language (say "see sharp") |
| **.NET** | the platform that runs C# programs, plus a very large standard library |
| **SDK** | the toolkit you install: it contains the compiler and the `dotnet` command |
| **compiler** | the program that checks your code and translates it into something runnable |
| **build** | running the compiler. Errors found here are "compile errors" |
| **project** | a folder with a `.csproj` file: one buildable unit. Each module is a project |
| **solution** | a list of projects that belong together (`CSharpZeroToHero.slnx`) |
| **NuGet package** | a library downloaded from the internet, like a plug-in |
| **test** | a small piece of code that runs your code and checks the answer |
| **terminal** | the text window where you type commands such as `dotnet test` |
| **repository (repo)** | this folder and its history, managed by Git |

More words are in the [glossary](GLOSSARY.md).

## Set up once

1. Install the **.NET 10 SDK** from <https://dotnet.microsoft.com/download/dotnet/10.0>.
2. Install an editor. [Visual Studio Code](https://code.visualstudio.com/) with the
   **C# Dev Kit** extension is free and works on every system.
3. Open a terminal **in the repository folder** and run:

```text
dotnet --version        should print 10.0.something
dotnet build            should end with "Build succeeded"
```

If `dotnet` is "not recognized", close and reopen the terminal (it only learns about new programs
when it starts), then see [When you are stuck](STUCK.md#the-tools-do-not-work).

## How one module works

Each module is a folder under `modules/` with the same contents.

```mermaid
flowchart TB
    R["1. README.md<br/>read 'In plain words' and the diagrams"] --> E["2. Examples/<br/>finished, working code. Run it, read it, change it"]
    E --> X["3. Exercises/<br/>your work: methods that say TODO"]
    X --> T{"4. Run the tests"}
    T -- "red: failed" --> H["Read the message.<br/>Open a hint in the README.<br/>See docs/STUCK.md"]
    H --> X
    T -- "green: passed" --> S["5. Solutions/README.md<br/>watch the solution explained line by line,<br/>then go to the next exercise"]
```

The commands, with module 01 as the example:

| What you want | macOS / Linux / Git Bash | Windows |
| --- | --- | --- |
| See all commands | `make` | `.\course` |
| Run the examples | `make examples M=01` | `.\course examples 01` |
| Check all your exercises | `make test M=01` | `.\course test 01` |
| Check only exercise 3 | `make test M=01 EX=3` | `.\course test 01 3` |
| Re-check automatically on every save | `make watch M=01` | `.\course watch 01` |
| Run the same tests on the reference solutions | `make solutions M=01` | `.\course solutions 01` |
| See your overall progress | `make progress` | `.\course progress` |

**A fresh copy of this course is supposed to fail its tests.** Every exercise starts as a method
that throws "TODO". Red tests are your to-do list; turning them green is the course.

## Your first exercise, step by step

1. Open `modules/01-syntax-refresh/README.md` and read down to the first exercise. Watch its
   animation.
2. Open `modules/01-syntax-refresh/Exercises/Basics.cs`. Find `EXERCISE 1`. The comment above the
   method says what it must do.
3. Replace the line `throw new NotImplementedException("TODO");` with your code.
4. Run `make test M=01 EX=1` (Windows: `.\course test 01 1`).
5. Red? The output tells you what it expected and what it got. [When you are stuck](STUCK.md)
   shows how to read it. Green? Open `Solutions/README.md` and watch the solution explained line by line, then compare it
   with yours.

## How to study without a teacher

- **Predict, then run.** Before running an example, say out loud what it will print. Being wrong
  is where the learning happens.
- **Change one thing.** Take a working example, change a single value, and predict the new result.
- **Ten minutes before a hint.** Each exercise has hints hidden behind a small triangle. Struggle
  first: the struggle is what makes it stick.
- **Type it, do not paste it.** Typing a solution yourself, even while looking at it, teaches your
  hands the syntax.
- **Explain it to a rubber duck.** When stuck, describe the problem aloud, line by line. It works
  embarrassingly often.
- **Write down what confused you.** Keep a `NOTES.md`. Next month's you will be grateful.

## Which order?

Follow the numbers. The [roadmap in the main README](../README.md#roadmap) shows how the modules
build on each other and offers a shorter path if you are in a hurry.

One exception: [module 21, SQL Server](../modules/21-sql-server/README.md), was added later and
belongs right after module 10. It is the only module that needs something installed besides the
.NET SDK: a SQL Server, for which its README has a short setup guide. Without one, its tests are
skipped, not failed.

**Is your job on the classic .NET Framework (version 4.x, Windows only)?** Do modules 01 to 04,
then [module 22](../modules/22-dotnet-framework/README.md), then continue. Every module has a box
called "On .NET Framework" right after its plain-words section that tells you what differs there.

**Do your systems talk to other systems (ERP, MES, machines, cloud services)?**
The integration track starts at [module 23](../modules/23-apis-webhooks/README.md) (calling APIs,
receiving and sending webhooks) and continues with
[module 24](../modules/24-resilience-idempotency/README.md) (retries with backoff and jitter, and
idempotency) and [module 25](../modules/25-messaging-consistency/README.md) (queues, outbox and
inbox, sagas, and keeping two systems in agreement) and
[module 26](../modules/26-state-machines-workflows/README.md) (state machines, and workflows that
survive a restart, built in plain .NET) and
[module 27](../modules/27-batching-caching-loaders/README.md) (batching, chunking, caching and
loaders, for when correct code is too slow),
[module 28](../modules/28-realtime-devices/README.md) (machines and screens: Modbus, MQTT,
store and forward, SignalR) and
[module 29](../modules/29-windows-services-operations/README.md) (Windows services, settings,
secrets, tracing and health checks on your own servers). Do them in order. They need modules 04, 06 and 22, and they run on .NET Framework as
well as on modern .NET.

**Does your code read from or write to machines (PLCs, drives, scales, ovens)?** Modules 30 to 35
are about what changes when software touches a plant:
[module 30](../modules/30-control-concurrency/README.md) (threads around devices and screens),
[module 31](../modules/31-time-clocks-units/README.md) (shifts, daylight saving, clocks and
engineering units), [module 32](../modules/32-fail-safe-design/README.md) (limits, two-step
commands, read-back, watchdogs and audit trails),
[module 33](../modules/33-versioning-rollout/README.md) (releasing while the plant keeps running),
[module 34](../modules/34-legacy-code/README.md) (changing old code safely) and
[module 35](../modules/35-production-debugging/README.md) (finding out why it broke). Each one
starts from a real situation on the plant floor. They run on .NET Framework as well as on modern
.NET; the prerequisites are listed at the top of each module.

**Do you write SQL for production databases?** After [module 21](../modules/21-sql-server/README.md),
the SQL Server track goes deeper:
[module 36](../modules/36-advanced-tsql/README.md) (window functions, CTEs, set-based saves,
temporal tables, and when to use SQL, C# or LINQ),
[module 37](../modules/37-sql-performance/README.md) (measuring, indexes, execution plans,
blocking and deadlocks) and
[module 38](../modules/38-across-databases/README.md) (several databases and servers, keeping
copies in sync, and choosing between strict and eventual consistency). They run on .NET
Framework as well, and their tests need a SQL Server (LocalDB is enough).
