# 29 · Windows services and on-premises operations

**Level:** advanced · **Time:** 6–7 hours · **Prerequisites:** 04, 06, 22 (14, 24 and 26 help)

> **Who this is for:** your integration code works when you press F5. Now it has to run on a
> server in the plant, for months, with nobody logged in: start by itself after a power cut, stop
> without losing work when Windows installs updates, find its settings and its passwords, and
> tell you what went wrong at three in the night without you being there. This module is about
> everything around the code that makes it a **service**. It is the last module of the
> integration track, and it gives the poller of module 26 its home.

<!-- real-world:start -->
## Real-world example

**The situation.** The collector must start when the server boots, keep running for months with
nobody logged in, and stop cleanly when IT patches the server on Tuesday night.

**What goes wrong.** It runs as a console app in Task Scheduler, so nobody knows when it dies. The
database password sits in `app.config`, in plain text. Each plant has a slightly different copy.
When it is slow, nobody can follow a request from the HMI through to the database.

**The solved pattern.** **A real service with a loop, layered settings, secrets by reference, one
trace id, and honest health.** A Windows service (or `BackgroundService`) starts at boot and stops
on request. Settings stack from defaults to plant to machine. Secrets come from the server's store
and are never logged. A W3C trace id travels with every call. A health check reports whether it is
working, not only whether it is running. Exercises 1 and 2 build the loop and the host, 3 the
settings, 4 the secrets, 5 and 6 the trace id, and 7 the health check.

**Interview version:** "What is the difference between a process and a thread?"
**Job version:** a service that survives a power cut, a patch night and an audit of where its
passwords live.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

A console program runs while its window is open and somebody is logged in. A **Windows service**
is a program that Windows itself starts when the computer boots, keeps running in the background
without any window, and stops in an orderly way when the computer shuts down. Database servers
are services. So is nearly every integration program in a plant.

"On-premises" (on-prem) means the servers are your company's own, in its own building, not a
cloud provider's. There is no platform that restarts your program, stores your passwords or
collects your logs. You arrange those things yourself, and they are the subject here.

```mermaid
flowchart TB
    win["Windows<br/>(Service Control Manager)"] -->|"start / stop"| shell["thin shell<br/>ServiceBase or BackgroundService"]
    shell --> loop["your loop<br/>work, wait, work, wait ..."]
    cfg["settings<br/>defaults, file, environment"] --> loop
    sec["secret store<br/>passwords, keys"] --> loop
    loop -->|"log lines with a trace id"| logs[("logs")]
    loop -->|"healthy? degraded? unhealthy?"| mon["monitoring"]
```

Five things turn a program into a service that can be left alone:

1. **A loop that survives.** Do the work, wait, do it again. One failed round (the database was
   restarting) must not end the program. A request to stop must end it quickly and cleanly.
2. **A clean start and stop.** Windows asks the service to start and expects an answer within
   about 30 seconds. It asks it to stop and, again, does not wait for ever. Your code has to
   return quickly from "start" and finish its current piece of work on "stop".
3. **Configuration from outside.** The same build runs at three plants. Server names and
   intervals come from files and environment variables, in **layers**: a default, overridden
   by a file, overridden by the environment.
4. **Secrets kept apart.** Passwords are not settings. They do not belong in a file that is
   copied, committed or emailed, and never in a log.
5. **A way to see inside.** Nobody watches a service. It has to write logs that can be
   searched, mark every line with an id that follows a request through all the programs it
   touches (**tracing**), and answer the question "are you working?" (**health check**).

### Key terms

| Term | Meaning |
|---|---|
| **Windows service** | a program that Windows starts at boot and runs in the background without a logged-in user |
| **Service Control Manager (SCM)** | the part of Windows that starts, stops and watches services |
| **on-premises** | running on the company's own servers instead of a cloud provider's |
| **graceful shutdown** | stopping by finishing or safely abandoning the current work, instead of being killed in the middle |
| **service account** | the Windows identity a service runs as; it decides what the service may touch |
| **configuration layer** | one source of settings; later layers override earlier ones key by key |
| **secret** | a setting that gives access: a password, an API key, a certificate's private key |
| **redact** | to remove the secret parts of a text before it is logged or shown |
| **trace** | the whole journey of one request through several programs |
| **span** | one step of a trace, inside one program |
| **trace id** | the id that all log lines of one trace share |
| **ambient value** | a value that code can read without it being passed as a parameter |
| **health check** | a question a service answers about whether it and its dependencies are working |
<!-- plain-words:end -->

> **On .NET Framework:** this whole module is the Framework way, with the modern equivalents
> beside it. A Framework service derives from `ServiceBase` (`System.ServiceProcess`, built in)
> or uses the Topshelf library, which many existing Framework services are built on. Modern .NET
> uses `BackgroundService` (module 14) and the `Microsoft.Extensions.Hosting.WindowsServices`
> package. The folder `Hosts/` contains **both shells**, each about twenty lines, and both call
> the same loop that you write in exercise 1. `AsyncLocal<T>` (exercise 6) exists since
> Framework 4.6. `System.Diagnostics.Activity` and OpenTelemetry are available for Framework
> through NuGet packages; on Framework you set `Activity.DefaultIdFormat = ActivityIdFormat.W3C`
> yourself, because W3C ids are the default only since .NET 5.

## What you need

- Modules 04 (async and cancellation), 06 (exceptions) and 22 (C# 7.3).
- Helpful: module 14 (background services on modern .NET), module 24 (timeouts), module 26
  (the poller that this module hosts).
- No Windows needed for the exercises. The parts that touch Windows are two thin shells in
  `Hosts/`, which compile but are not run by the tests. That split is the first lesson of the
  module.

## The short version, for experienced developers

- Keep the service shell thin. `OnStart` starts a task and returns; `OnStop` cancels a token and
  waits with a limit. Everything else is ordinary, testable code.
- A loop with `await Task.Delay(interval, token)` cannot overlap itself. A periodic `Timer` can.
- Catch per iteration, log, continue, and still wait. Distinguish "cancelled because we are
  stopping" from "an `OperationCanceledException` from a timeout".
- Run as a least-privilege account: a virtual account or a group managed service account
  (gMSA), not LocalSystem. With a gMSA and integrated security there is no database password
  to store at all.
- Configuration in layers; validate it at start-up and fail with the name of the bad key.
- Secrets by reference, resolved at run time; redact before logging.
- Propagate W3C `traceparent` on every outgoing call and put the trace id on every log line.
- Health is more than "process exists": check dependencies, report degraded states, and expose
  it where monitoring can read it.

| You know (TypeScript / Node) | Here |
|---|---|
| `pm2`, `systemd`, `node-windows` | the Windows Service Control Manager |
| `process.on("SIGTERM", ...)` | `OnStop` / the host's stopping token |
| `setInterval(fn, ms)` (can overlap async work) | `System.Threading.Timer`; the loop of exercise 1 is the fix in both worlds |
| `dotenv`, `convict`, `process.env` | layered configuration |
| `AsyncLocalStorage` from `node:async_hooks` | `AsyncLocal<T>` |
| OpenTelemetry JS, `traceparent` | the same standard, `System.Diagnostics.Activity` and OpenTelemetry .NET |

## Hosting: one loop, two shells

```csharp
// .NET Framework: Hosts/WindowsServiceShell.cs
public sealed class WorkerWindowsService : ServiceBase
{
    protected override void OnStart(string[] args)
    {
        _runner.Start();                                   // exercise 2a: returns at once
    }

    protected override void OnStop()
    {
        RequestAdditionalTime(25000);
        _runner.StopAsync(TimeSpan.FromSeconds(20)).GetAwaiter().GetResult();   // exercise 2b
    }
}
```

```csharp
// modern .NET: Hosts/BackgroundServiceShell.cs
public sealed class WorkerBackgroundService : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return WorkerLoop.RunAsync(_work, _interval, Task.Delay, _onError, stoppingToken);   // exercise 1
    }
}
```

The modern host already does what `ServiceRunner` does: it starts `ExecuteAsync` in the
background, cancels the token on shutdown and waits (30 seconds by default on current versions;
`HostOptions.ShutdownTimeout`). Since .NET 6 an exception that escapes `ExecuteAsync` is logged
and **stops the host**, which is one more reason for the loop to catch per iteration.

Hosting module 26's poller is then one line in either shell:

```csharp
token => poller.RunDueAsync(DateTime.UtcNow)
```

**What about `System.Threading.Timer`?** Many Framework services use a periodic timer. It works
until one run takes longer than the period: the timer fires again on another thread, and two
runs process the same rows. If you meet a timer in existing code, the safe pattern is a
one-shot timer that is armed again after the work:

```csharp
_timer = new Timer(_ =>
{
    try { PollOnce(); }
    catch (Exception error) { Log(error); }
    finally { _timer.Change(TimeSpan.FromSeconds(5), Timeout.InfiniteTimeSpan); }   // arm the NEXT run
}, null, TimeSpan.Zero, Timeout.InfiniteTimeSpan);
```

The loop of exercise 1 does the same with less to get wrong, and it works on Framework too.

### Installing and running a service

```bat
sc.exe create PlantWorker binPath= "C:\Services\PlantWorker\PlantWorker.exe" start= delayed-auto obj= "NT SERVICE\PlantWorker"
sc.exe description PlantWorker "Moves finished orders from the MES to the ERP."
sc.exe failure PlantWorker reset= 86400 actions= restart/60000/restart/60000
sc.exe start PlantWorker
```

| Decision | Recommendation |
|---|---|
| Start type | `delayed-auto`: after boot, but after the network and SQL Server had a chance |
| Account | a **virtual account** (`NT SERVICE\Name`) for local resources; a **gMSA** when it must reach SQL Server or file shares on other machines. Not LocalSystem, and not somebody's personal account |
| Recovery | restart after the first and second failure, then stop restarting, so that a crash loop is noticed |
| Folder | its own folder, writable only by administrators; logs and buffers somewhere else |

Things that surprise everybody once:

- The **current directory** of a service is `C:\Windows\System32`. Build file paths from
  `AppDomain.CurrentDomain.BaseDirectory`, never from a relative path.
- There is **no desktop and no console**. A message box or `Console.ReadLine` hangs for ever.
- **Mapped drives** (`Z:\`) belong to a logged-in user. A service uses `\\server\share` paths.
- A service that is **stopping at shutdown** gets only a few seconds from Windows. Design the
  work so that being cut off is safe (module 26's checkpoints), not merely unlikely.

## Configuration and secrets on your own servers

| Source | Framework | Modern .NET | Good for |
|---|---|---|---|
| File | `App.config` / `web.config` with `ConfigurationManager` | `appsettings.json` | what differs per plant and is not secret |
| Environment variables | `Environment.GetEnvironmentVariable` | built into the default configuration | per-server overrides set by operations |
| Command line | `args` | built in | starting by hand for a test |

The `Microsoft.Extensions.Configuration` packages also install on Framework, so a new Framework
service can use the same layered model as modern code. Exercise 3 builds the core of it.

**Where passwords go.** From best to worst:

1. **Nowhere.** Run the service as a gMSA and use `Integrated Security=true` for SQL Server
   and Windows authentication for internal APIs. Active Directory rotates the account's password,
   and no person ever knows it.
2. **A vault** your company already runs (HashiCorp Vault, CyberArk and similar), read at
   start-up.
3. **Windows data protection (DPAPI)**: `ProtectedData.Protect(bytes, null,
   DataProtectionScope.LocalMachine)` encrypts with a key that Windows keeps for that machine
   (or, with `CurrentUser`, for the service account). The encrypted file is useless when copied
   elsewhere. On Framework, `aspnet_regiis -pef` encrypts a whole section of a `web.config` the
   same way.
4. **An environment variable** set on the server. Not in source control, but readable by every
   administrator and visible in crash dumps.
5. **Plain text in the configuration file.** This is how passwords get into Git, into backups
   and into support tickets.

Whichever store you have, the code looks the same: the configuration holds a **reference**
(`secret:SqlPassword`), and exercise 4 turns it into the value at run time.

## Seeing inside: logs, traces, health

**Logs.** Write to a rolling file or a central log server, with a timestamp in UTC, a level, and
the same fields on every line. Use the Windows Event Log for the few events an administrator
must see: started, stopped, cannot start. Libraries such as Serilog and NLog run on Framework
and on modern .NET.

**Traces.** "Order 4711 never reached the ERP" involves the web API, the MES service, a queue
and the ERP adapter, each with its own log. The cure is an id that is created where the request
enters, sent along with every call, and written on every log line. The standard header for
sending it along is W3C `traceparent`:

```text
traceparent: 00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01
             │  │                                │                └ flags: 01 = sampled
             │  │                                └ span id: this step (16 hex digits)
             │  └ trace id: the whole journey (32 hex digits)
             └ version
```

Each program keeps the trace id, makes a new span id for its own step, and sends *that* on.
Put the same header into queue messages (module 25) and webhook calls (module 23), or the trace
ends at the first queue.

In real code you do not parse this yourself. `System.Diagnostics.Activity` is .NET's
implementation, `HttpClient` and ASP.NET Core read and write the header for you on modern .NET,
and OpenTelemetry exports the result to a tracing system. Exercises 5 and 6 build the two ideas
underneath, so that you can follow a trace by hand through log files when no such system exists,
and add the header in the places the libraries do not reach.

**Health.** Windows knows whether the process exists. A health check knows whether it can do its
job. On modern .NET there is `AddHealthChecks()` and `MapHealthChecks("/health")`. A Framework
service can host a tiny HTTP endpoint, or write a heartbeat row every minute that monitoring
watches for staleness (module 28, exercise 7, from the other side). Exercise 7 builds the part
that asks all dependencies and sums up.

## Run it

```bash
make examples M=29     # Windows: .\course examples 29    the tour in Examples/OperationsTour.cs
make test M=29         # Windows: .\course test 29        your exercises
make solutions M=29    # Windows: .\course solutions 29   the reference solutions
```

Read `Examples/OperationsTour.cs` first. It lets a timer run over itself, takes a service
through start and stop without Windows, hosts a poller that survives a database restart,
configures one program from four places, keeps a password out of a file and out of a log,
follows one request through three programs, and shows a service that is "running" and broken.

## Exercises, step by step

The files are in `Exercises/`. Everything is C# 7.3, and on Windows every test runs on .NET
Framework 4.8 and on .NET 10.

| # | You build | Makes the service |
|---|---|---|
| 1 | the worker loop | survive bad rounds and stop on request |
| 2 | start and stop | acceptable to Windows |
| 3 | layered settings | configurable per plant |
| 4 | secret references and redaction | safe to configure and to log |
| 5 | the `traceparent` header | traceable across programs |
| 6 | an ambient trace context | traceable without passing ids around |
| 7 | a health report | honest about whether it works |

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · Do it again until told to stop: `WorkerLoop.RunAsync`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Run a piece of work every few seconds, for months. A failed round is reported and forgotten. A
stop request ends the loop quickly and without an exception. File: `Exercises/WorkerLoop.cs`.

**New ideas you will use**

- A `CancellationToken` (module 04) is how "please stop" travels. `stop.IsCancellationRequested` asks it; `await Task.Delay(time, stop)` ends early with an `OperationCanceledException` when it is cancelled.
- `catch (X) when (condition)` is an **exception filter**: the `catch` applies only if the condition is true.
- The waiting is passed in as a function, `delay`. In production it is `Task.Delay`. In the tests it is a fake that returns at once, so an hour of polling runs in a millisecond.
- Two separate `try` blocks: one around the work, one around the wait. They react differently.

**A plan in plain words**

1. Loop while stop has not been requested.
2. `try` the work. If it throws `OperationCanceledException` **and** stop was requested: leave the loop. If it throws anything else: call `onError` and go on.
3. `try` the wait. If it throws `OperationCanceledException`: leave the loop.
4. After the loop the method simply ends.

<details>
<summary>Hint 1</summary>

The order of the two `catch` clauses matters. The specific one, with the filter, comes first:

```csharp
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    break;
}
catch (Exception error)
{
    onError(error);
}
```

</details>

<details>
<summary>Hint 2</summary>

The wait comes *after* the `try`/`catch` of the work, not inside the `try`. Then it also happens
after a failed round, which is exactly when you want a pause.

</details>

**Common mistakes**

- No `catch` around the work. The first database hiccup ends the loop, and the service is "running" and does nothing until somebody notices.
- Skipping the wait after an error (`continue` in the `catch`). A dependency that is down is then called thousands of times a second.
- Treating every `OperationCanceledException` as "we are stopping". A timeout inside the work (module 24) throws the same type. Without the filter, one slow ERP call silently ends the service.
- Letting the cancellation exception escape. The caller then has to tell a normal stop from a crash.

**Check it:** `make test M=29 EX=1` &nbsp;·&nbsp; Windows: `.\course test 29 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Start fast, stop clean: `ServiceRunner`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Windows calls "start" and expects an answer within seconds, while your work runs for months.
Later it calls "stop" and will not wait for ever either. File: `Exercises/ServiceRunner.cs`.

**New ideas you will use**

- `Task.Run(() => ...)` starts work on a thread-pool thread and returns a `Task` for it at once. You keep that task in a field, so that "stop" can wait for it.
- A `CancellationTokenSource` is the sending end of a token: `source.Token` is handed to the work, `source.Cancel()` asks it to stop.
- `Task.WhenAny(a, b)` finishes when the first of two tasks finishes, and tells you which. With `Task.Delay(timeout)` as the second task it is a wait with a limit (module 24).
- Awaiting a task that failed throws its exception. In `StopAsync` that must not happen, so the final await sits in a `try`/`catch`.

**A plan in plain words**

`Start()`:

1. Already started: `InvalidOperationException`.
2. Create the token source and keep it.
3. `_running = Task.Run(() => _run(token))`. Return.

`StopAsync(timeout)`:

1. Never started: return `true`.
2. Cancel the token source.
3. `await Task.WhenAny(_running, Task.Delay(timeout))`.
4. The delay finished first: return `false`.
5. Otherwise `await _running` in a `try`/`catch` that swallows the exception, and return `true`.

<details>
<summary>Hint 1</summary>

```csharp
_stopSource = new CancellationTokenSource();
var token = _stopSource.Token;
_running = Task.Run(() => _run(token));
```

</details>

<details>
<summary>Hint 2</summary>

```csharp
var first = await Task.WhenAny(_running, Task.Delay(timeout));
if (first != _running) return false;
```

</details>

**Common mistakes**

- `_running = _run(token)` without `Task.Run`. If the work does anything before its first `await`, such as opening a database connection, `Start` waits for it, and Windows reports "the service did not respond in a timely fashion".
- `await`ing the work in `Start`, or calling `.Wait()` on it. `Start` then never returns.
- Stopping by cancelling and returning at once. The process then exits in the middle of a write.
- Waiting without a limit. One stuck network call keeps the service in "Stopping" until somebody kills the process.

**Check it:** `make test M=29 EX=2` &nbsp;·&nbsp; Windows: `.\course test 29 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · Same program, different plant: `LayeredSettings`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Look a setting up in several sources, let the strongest one win, and fail clearly when a setting
is missing or nonsense. File: `Exercises/LayeredSettings.cs`.

**New ideas you will use**

- The layers are a list of dictionaries, weakest first. Looking from the **end** of the list finds the strongest value first.
- An `out` parameter must be given a value on every path, also when you return `false`.
- `int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out number)`: parsing that says "no" instead of throwing, and that does not depend on the language settings of the server (module 22).
- An exception message is for the person who has to fix it. Name the key, and show the bad value.

**A plan in plain words**

1. `TryGet`: go through the layers from the last to the first. The first one that has the key: return `true` with its value. None: `value = null`, return `false`.
2. `GetRequired`: use `TryGet`. Not found, or only white space: throw `ConfigurationException` with the key in the message.
3. `GetInt`: not found: the default. Parses: the number. Otherwise throw `ConfigurationException` with the key and the value.

<details>
<summary>Hint 1</summary>

```csharp
for (var i = _layers.Count - 1; i >= 0; i--)
{
    if (_layers[i].TryGetValue(key, out value)) return true;
}
```

</details>

<details>
<summary>Hint 2</summary>

`GetRequired` and `GetInt` both call your own `TryGet`. Neither looks at `_layers` directly.

</details>

**Common mistakes**

- Looking from the first layer. The default then beats the server's own setting, and no change on the server has any effect.
- Returning the default when a number cannot be parsed. `Poll:Seconds = "3O"` (with a letter O) then silently becomes 5, and somebody spends a day wondering why their change is ignored.
- `int.Parse` without a culture, or with the server's. It works on your machine.
- "A required setting is missing." Which one?

**Check it:** `make test M=29 EX=3` &nbsp;·&nbsp; Windows: `.\course test 29 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · No passwords in files or logs: `Secrets`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Let the configuration point at a secret instead of containing it, and clean a connection string
before it is written to a log. File: `Exercises/Secrets.cs`.

**New ideas you will use**

- A **reference** in configuration: the value `secret:SqlPassword` means "ask the secret store for SqlPassword".
- `text.StartsWith(prefix, StringComparison.Ordinal)` compares exact characters. Always say which comparison you mean (module 22).
- `text.Substring(n)` is the rest of the text from position `n`.
- A connection string is `key=value` parts joined by `;`. `Split(';')`, change some parts, `string.Join(";", parts)`.
- `text.IndexOf('=')` finds the **first** equals sign. A password may contain more of them.

**A plan in plain words**

`Resolve(configured, store)`:

1. `null`, or not starting with `secret:`: return it as it is.
2. The name is the text after the prefix.
3. Ask the store. Found: return the secret. Not found: `SecretNotFoundException(name)`.

`Redact(connectionString)`:

1. `null`: return `null`.
2. Split at `;`.
3. For each part: find the first `=`. None: leave the part. Otherwise the key is the text before it; if the trimmed key is in `SensitiveKeys`, the part becomes `key + "=***"`.
4. Join with `;`.

<details>
<summary>Hint 1</summary>

```csharp
var equals = parts[i].IndexOf('=');
if (equals < 0) continue;

var key = parts[i].Substring(0, equals);
```

</details>

<details>
<summary>Hint 2</summary>

Keep the key exactly as it was written (`key + "=***"`), and trim only for the lookup:
`SensitiveKeys.Contains(key.Trim())`. The set already ignores upper and lower case.

</details>

**Common mistakes**

- Putting the secret's **value** into the exception message "to help debugging". Exceptions are logged.
- `part.Split('=')` and taking element 1 as the value. A password `a=b=c` then leaves `=b=c` in the log.
- A case-sensitive check for `Password`. Real connection strings say `PASSWORD`, `password` and `Pwd`.
- Redacting at some call sites. Do it in the one place where connection strings are turned into text for logs.

**Check it:** `make test M=29 EX=4` &nbsp;·&nbsp; Windows: `.\course test 29 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · One id for the whole journey: `TraceContext`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Read the `traceparent` header of an incoming call, create the context for your own step, and
write the header for the next call. File: `Exercises/TraceContext.cs`.

**New ideas you will use**

- `TryParse` style: return `bool`, hand the result out through an `out` parameter, never throw. Headers come from outside, and a bad one must not break the request.
- Validate strictly, then trust: after the checks, the rest of the program can rely on the ids being well formed.
- An **immutable** object: `CreateChild` returns a new context and leaves the old one unchanged.
- `Convert.ToInt32("01", 16)` reads hex text as a number. `& 1` keeps its lowest bit.

**A plan in plain words**

`TryParse(header, out context)`:

1. Set `context = null` first. `null` header: `false`.
2. `Split('-')`. Not exactly 4 parts: `false`.
3. Part 0 must be `"00"`. Part 1: 32 lower-case hex digits, not all zero. Part 2: 16, not all zero. Part 3: 2 hex digits. The helpers `IsLowerHex` and `IsAllZero` are given.
4. `sampled` is the lowest bit of the flags.
5. Create the context (trace id, span id, no parent, sampled) and return `true`.

`CreateChild(newSpanId)`: same trace id, the new span id, this span id as the parent, same sampled flag.

`ToHeader()`: `00-`, trace id, `-`, span id, `-`, then `01` or `00`.

<details>
<summary>Hint 1</summary>

One `if (...) return false;` per rule, in the order of the header. It reads like the
specification, and the first broken rule ends the method.

</details>

<details>
<summary>Hint 2</summary>

```csharp
var sampled = (Convert.ToInt32(parts[3], 16) & 1) == 1;
```

</details>

**Common mistakes**

- Throwing on a bad header. An attacker, or a buggy client, then takes your endpoint down with one header.
- Accepting upper-case hex, or ids of any length. Other programs in the chain will reject what you passed on, and the trace breaks somewhere else.
- Sending the incoming header on unchanged. Then two different steps have the same span id, and the trace viewer cannot tell which caused which.
- Starting a new trace id in every program. That is the situation tracing is meant to end.

**Check it:** `make test M=29 EX=5` &nbsp;·&nbsp; Windows: `.\course test 29 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · The id is always at hand: `TraceScope`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

Make the trace context available to every log line and every outgoing call of one request,
without passing it through twenty method signatures. File: `Exercises/TraceScope.cs`.

**New ideas you will use**

- `AsyncLocal<T>`: a variable whose value belongs to the current **flow of async work**. It follows the work across every `await` and into tasks started from it. Two requests running at the same time each see their own value.
- Why not a `static` field: all requests share it, and overwrite each other. Why not `[ThreadStatic]`: after an `await` the work may continue on another thread, and the value stays behind.
- The **scope pattern**: `using (TraceScope.Begin(context)) { ... }`. `Begin` sets the value and returns an `IDisposable`; its `Dispose` puts the previous value back at the closing brace, also when an exception is thrown.
- "Previous", not "null": scopes can be nested.

**A plan in plain words**

1. `Restorer.Dispose` (6a): set `Ambient.Value` back to `_previous`.
2. `Begin` (6b): remember the current value, set the new one, return `new Restorer(previous)`.
3. `Format` (6c): no current context: `"[trace=-] " + message`. Otherwise `"[trace=<id> span=<id>] " + message`.

<details>
<summary>Hint 1</summary>

The order inside `Begin` matters: read the old value **before** you overwrite it.

```csharp
var previous = Ambient.Value;
Ambient.Value = context;
return new Restorer(previous);
```

</details>

<details>
<summary>Hint 2</summary>

`Format` reads `Ambient.Value` once into a local variable, then decides.

</details>

**Common mistakes**

- Setting the value to `null` in `Dispose`. The outer scope's context is then lost when an inner scope ends.
- Calling `Begin` without `using`. The context stays set for whatever runs next on this flow.
- Expecting a value set inside an awaited method to be visible in the caller afterwards. Values flow **down** into called code, not back up. That is a feature: a callee cannot disturb its caller.
- Using an ambient value for things that are really parameters. It is for cross-cutting information such as trace ids, the current user or a culture. For everything else, hidden inputs make code hard to follow.

**Check it:** `make test M=29 EX=6` &nbsp;·&nbsp; Windows: `.\course test 29 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

### Exercise 7 · Running is not working: `HealthChecker`

![Animated explanation of exercise 7](media/ex7.gif)

<sub>Too fast? [Open the same clip as a video](media/ex7.mp4) that you can pause and step through.</sub>

Ask every dependency whether it is all right, at the same time, and sum the answers up in one
status that a monitoring system can act on. File: `Exercises/HealthChecker.cs`.

**New ideas you will use**

- Three states, not two. **Degraded** means "working, but look at me": the buffer is filling, a fallback is in use. It should raise a warning, not an alarm at night.
- A method that cannot throw (`CheckOneAsync`), as in module 28's hub: a check that fails *is* an answer, namely "unhealthy".
- `Task.WhenAll(checks.Select(CheckOneAsync))` runs all checks together and keeps their order.
- An `enum` has numbers underneath. With `Healthy = 0, Degraded = 1, Unhealthy = 2`, the worst status is simply the largest.

**A plan in plain words**

1. `CheckOneAsync`: `try` to await the check and build an entry from its result. `catch`: an entry with `Unhealthy` and the exception's message.
2. `CheckAsync`: start `CheckOneAsync` for every check, await all. Start with `Healthy` and raise it to any entry's status that is worse. Return the report.
3. `ToHttpStatus`: `Unhealthy` is 503, everything else 200.

<details>
<summary>Hint 1</summary>

```csharp
var entries = await Task.WhenAll(checks.Select(CheckOneAsync));
```

`Select(CheckOneAsync)` passes the method itself; it is short for `Select(check => CheckOneAsync(check))`.

</details>

<details>
<summary>Hint 2</summary>

```csharp
var worst = HealthStatus.Healthy;
foreach (var entry in entries)
{
    if (entry.Status > worst) worst = entry.Status;
}
```

</details>

**Common mistakes**

- Letting one failing check throw out of `CheckAsync`. The health endpoint then answers with an error page and no detail, at the very moment the detail is needed.
- Running the checks one after the other. Three dependencies with a five-second timeout each make a fifteen-second health check, and the monitor gives up first.
- 503 for degraded. A load balancer then takes a working server out of rotation.
- Putting connection strings or exception stack traces into the description. Health endpoints are read by many systems; treat their output like a log (exercise 4).

**Check it:** `make test M=29 EX=7` &nbsp;·&nbsp; Windows: `.\course test 29 7`

**Solution explained:** passed, or truly stuck? [Watch exercise 7 solved line by line](Solutions/README.md#exercise-7).

## Things a senior would point out

- **Design for being killed.** Graceful shutdown is the polite case. Power cuts, `taskkill /f`
  and a host that gives you five seconds are the others. If losing the process at any line is
  safe (checkpoints in module 26, peek-then-remove in module 28, idempotency in module 24),
  shutdown stops being frightening.
- **Fail fast at start-up, never in the loop.** Read and validate all settings, resolve all
  secrets and open one connection before reporting "started". A service that refuses to start
  with a clear message in the Event Log is found in a minute. One that starts and fails every
  five seconds is found on Monday.
- **Back off when a dependency is down.** The loop waits its normal interval after an error. For
  a database that is down for an hour, grow the wait (module 24) so that the log is not a
  million identical lines.
- **Make the deployment boring.** Stop, copy, start, from a script, the same way every time, with
  the previous version kept beside it for rollback. Somebody will do it at night, tired.
- **One service, one job, one account.** A service that polls the MES, serves an API and cleans
  up files has three reasons to be restarted and needs the rights of all three.
- **Know what a restart repeats.** Automatic recovery restarts a crashing service. If the crash
  comes from one poisonous record, it now crashes every minute. Dead-letter the record
  (module 25) and count the restarts.
- **Never log a secret, and assume you will.** Redact centrally, review what your HTTP and SQL
  libraries log at debug level, and treat log files as sensitive anyway.
- **Rotate what can be rotated.** A password that was typed into a file in 2019 and never
  changed is known to everyone who has left since. gMSAs rotate by themselves, which is most of
  their value.
- **Synchronize the clocks.** Traces, logs and store-and-forward timestamps from several machines
  only line up if the machines agree on the time. Log in UTC.
- **Sample traces, never logs of errors.** Recording every span of every request is expensive at
  volume; that is what the sampled flag is for. Errors and the trace id on every line are not
  optional.
- **A health check must be cheap and must not lie.** `SELECT 1` proves the server answers, not
  that your table is reachable. Check the thing you depend on, with a short timeout, and never
  let the health check itself overload the dependency.
- **Monitor from outside, too.** A service cannot report that it is dead. Something else has to
  notice the silence: a monitor that expects a heartbeat is module 28's device monitor pointed at
  your own software.
- **Write the runbook while you remember.** What it does, how to start and stop it, where the
  logs are, what the three most likely failures look like and what to do. The reader is a
  colleague at three in the night, possibly you.

**Where next:** this was the last module of the integration track. Modules 23 to 29 fit
together into one picture: calls and webhooks, retried and idempotent, connected by messages,
driven by workflows that survive restarts, fast through batching and caching, fed by devices,
and hosted in a service you can leave alone. A good way to make it stick is to build a small
end-to-end piece of it for a process you know from work, starting from the
[capstone](../../capstone/README.md).
