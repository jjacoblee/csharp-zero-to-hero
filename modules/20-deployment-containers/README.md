# 20 · Deployment: configuration, health, containers and CI

**Level:** advanced → expert · **Time:** 3 hours · **Prerequisites:** 08, 09, 12, 14

<!-- real-world:start -->
## Real-world example

**The situation.** The service works on your machine and fails on the plant server: a different
path, a missing setting. And every deploy stops it in the middle of writing a batch.

**What goes wrong.** The code is rebuilt for each environment, so what you tested is not what runs.
"Running" in the Services window says nothing about whether it can reach the database. The deploy
kills the process mid-write, and someone fixes the half-written batch by hand.

**The solved pattern.** **Build once, configure from outside, report real health, stop gracefully.**
One build moves through test and production unchanged; only the settings differ. Health checks test
the database and the devices, not just the process. The service says "not ready" while it starts and
again as it stops, and it finishes its current work before exiting. Containers package all of this.
Exercise 1 reads settings from the environment, 2 checks a dependency, 3 is the ready flag, and 4
and 5 wire it up.

**Interview version:** "What is Docker?"
**Job version:** deploy on a Tuesday afternoon without anyone on the line noticing.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

Writing the program is half the job. The other half is **running** it: on a server, for months,
through updates, crashes and traffic peaks, usually as several identical copies behind a **load
balancer** that spreads requests across them. This module covers what your code must do to be a
good citizen there.

### Containers

A **container image** is a sealed box with your application and everything it needs to run (the
.NET runtime, system libraries). The same box runs identically on your laptop, in the test
environment and in production. A **Dockerfile** is the recipe for building the box. A program such
as Kubernetes (an **orchestrator**) starts the boxes, watches them and replaces broken ones.

```mermaid
flowchart LR
    S["Source code"] -- "docker build" --> I["Image<br/>app + runtime"]
    I -- "same image" --> D["Dev<br/>APP_Logging__Level=Debug"]
    I -- "same image" --> T["Test"]
    I -- "same image" --> P["Production<br/>APP_ConnectionStrings__Tasks=..."]
```

### Rule 1: build once, configure from outside

You do not build a "production version". You build **one** image, and each environment supplies
its own settings, usually as **environment variables**. In .NET the setting `Logging:Level` can be
overridden by a variable named `Logging__Level` (two underscores, because `:` is not allowed in
variable names on every system).

### Rule 2: tell the platform how you are

The orchestrator regularly calls two small endpoints, called **probes**:

| Probe | The question | If the answer is "no" |
| --- | --- | --- |
| **liveness** `/health/live` | "Is this process still working at all?" | it is killed and restarted |
| **readiness** `/health/ready` | "Should I send requests to this copy right now?" | it gets no traffic, but is left alone |

They must not be the same check. If the database is down, your app is *not ready*, but restarting
it would not help. A liveness probe that checks the database turns a database hiccup into a
restart storm.

### Rule 3: start and stop politely

```mermaid
sequenceDiagram
    participant O as Orchestrator
    participant A as Your app
    participant LB as Load balancer
    O->>A: start
    Note over A: migrations, warm-up
    LB->>A: ready?
    A-->>LB: 503 Starting up.
    Note over A: MarkReady()
    LB->>A: ready?
    A-->>LB: 200
    LB->>A: real traffic
    O->>A: stop (SIGTERM)
    A-->>LB: 503 Shutting down.
    Note over LB: stops sending traffic
    Note over A: finishes requests in flight, exits
```

Done in this order, users never notice a deployment. That is all "zero-downtime deploy" means.

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **deployment** | putting a new version of the program into service |
| **container / image** | a running sealed box / the template it is started from |
| **Dockerfile** | the recipe that builds an image |
| **orchestrator** | software that runs and supervises containers, e.g. Kubernetes |
| **environment variable** | a named setting the operating system hands to a process |
| **twelve-factor app** | a well-known checklist for cloud-friendly apps; "config in the environment" is one factor |
| **health check** | code that reports whether the app or a dependency is working |
| **liveness / readiness** | "restart me?" / "send me traffic?" |
| **load balancer** | distributes incoming requests over the running copies |
| **graceful shutdown** | finishing current work before exiting |
| **SIGTERM** | the "please stop" signal the platform sends before it kills a process |
| **Native AOT** | compiling to machine code ahead of time: fast start, small image, some limitations |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> Framework applications are deployed to **IIS** on Windows Server (Web Deploy packages, MSI, or
> file copy by the pipeline) or installed as Windows services. Per-environment settings come from
> `web.config` transforms or pipeline variable substitution. Health endpoints are ordinary
> controller actions that the load balancer calls. Linux containers are impossible; Windows
> containers exist, are large, and are rare. Native AOT and trimming do not apply. CI needs a
> Windows build agent with MSBuild.
>
> More: [module 22, .NET Framework for modern .NET developers](../22-dotnet-framework/README.md).

## The short version, for experienced developers

Code that only runs on your machine is a draft. This module covers the last mile: one build
artefact, configured by its environment, observable from outside, shut down politely, built and
tested by a pipeline.

## Coming from Node

| Node | .NET |
| --- | --- |
| `npm ci && npm run build` | `dotnet restore && dotnet publish -c Release` |
| `node dist/main.js` | `dotnet MyApp.dll` (framework-dependent) or a single native executable (self-contained / Native AOT) |
| `FROM node:22 AS build` → `FROM node:22-slim` | `FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build` → `FROM mcr.microsoft.com/dotnet/aspnet:10.0` |
| `process.env.DB_HOST` | `IConfiguration` / options: env var `Db__Host` overrides `Db:Host` in `appsettings.json` |
| `NODE_ENV=production` | `ASPNETCORE_ENVIRONMENT=Production` (`DOTNET_ENVIRONMENT` for non-web hosts) |
| `PORT=8080` | `ASPNETCORE_HTTP_PORTS=8080` (the default in the official images) |
| `process.on('SIGTERM', ...)` | `IHostApplicationLifetime.ApplicationStopping` and the `stoppingToken` |
| `@nestjs/terminus` | `AddHealthChecks()` + `MapHealthChecks()` |
| `actions/setup-node` | `actions/setup-dotnet` |

## One artefact, many environments

Configuration sources are layered and the last one wins: `appsettings.json` →
`appsettings.{Environment}.json` → user secrets (Development) → **environment variables** →
command line. The image contains safe defaults; the platform injects the rest. Nothing is rebuilt
between staging and production, so what you tested is what you ship.

## Health: liveness is not readiness

| Probe | Question | On failure the platform | Should check |
| --- | --- | --- | --- |
| **Liveness** `/health/live` | is the process stuck? | **restarts** the container | nothing external |
| **Readiness** `/health/ready` | can it serve traffic right now? | **stops routing** to it | database, required dependencies, startup finished |

Putting the database in the liveness probe is a classic outage amplifier: the database blips and
the orchestrator restarts every healthy instance.

## Graceful shutdown

`docker stop` and Kubernetes rollouts send **SIGTERM**. The host then fires
`ApplicationStopping`, stops accepting new connections, lets in-flight requests finish, and
cancels the `stoppingToken` of every `BackgroundService` (module 14), within
`HostOptions.ShutdownTimeout` (30 s by default). After that comes SIGKILL. Your part: honour
cancellation tokens, and fail readiness early (exercise 3) so traffic drains before the process exits.

## The files in this repo

- [`capstone/Dockerfile`](../../capstone/Dockerfile): multi-stage build, dependency layer caching, non-root user, env-based config. Read every comment.
- [`capstone/docker-compose.yml`](../../capstone/docker-compose.yml): runs the API with a named volume for its SQLite file.
- [`.dockerignore`](../../.dockerignore): keeps `bin/`, `obj/` and `.git/` out of the build context.
- [`.github/workflows/ci.yml`](../../.github/workflows/ci.yml): restore, build, test on every push and pull request.

```bash
docker build -f capstone/Dockerfile -t tasktracker-api .      # from the repo root
docker run --rm -p 8080:8080 tasktracker-api
curl http://localhost:8080/health/ready

docker compose -f capstone/docker-compose.yml up --build
```

Publishing without a Dockerfile also works; the SDK can build the image itself:

```bash
dotnet publish capstone/src/TaskTracker.Api -c Release /t:PublishContainer
```

## Run it

```bash
dotnet test --project modules/20-deployment-containers --filter-namespace "*.Examples"
dotnet test --project modules/20-deployment-containers --filter-namespace "*.Tests"
```

## Exercises, step by step

Open `Exercises/Operations.cs`. Nothing here needs Docker: the tests start the app in memory and play the role of the orchestrator. The `Dockerfile` and `compose.yaml` at the repository root are there to read, and to run if you have Docker.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `EnvConfig.Build`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Rebuild by hand what `AddEnvironmentVariables("APP_")` does, to understand it. Start from default settings. Then apply every environment variable whose name starts with the prefix as an override.

**New ideas you will use**

- Three small transformations per variable: keep it only if it starts with the prefix (ignoring case), cut the prefix off, replace `__` with `:`.
- `ConfigurationBuilder` layers sources: when two sources contain the same key, the one added **later** wins. Keys are compared without regard to case.

**A plan in plain words**

1. Filter the environment entries with `StartsWith(prefix, StringComparison.OrdinalIgnoreCase)`.
2. Map each to a new pair: key `pair.Key[prefix.Length..].Replace("__", ":")`, same value.
3. `new ConfigurationBuilder().AddInMemoryCollection(defaults).AddInMemoryCollection(overrides).Build()`.

<details>
<summary>Hint 1</summary>

`KeyValuePair.Create(key, value)` builds the pair without spelling out the type arguments.

</details>

**Common mistakes**

- Adding the environment first and the defaults second. The defaults then override the environment.
- A case-sensitive prefix check. On Windows, variable names are case-insensitive and may arrive as `app_...`.

**Check it:** `make test M=20 EX=1` &nbsp;·&nbsp; Windows: `.\course test 20 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `DependencyHealthCheck`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Write a health check for something the app depends on (a database, another service). It runs a probe function and translates each possible outcome into the right health result.

**New ideas you will use**

- An `IHealthCheck` has one method that returns `HealthCheckResult.Healthy()` or `HealthCheckResult.Unhealthy(description, exception)`.
- Four outcomes: the probe returns `true`; returns `false`; throws; or the check itself is cancelled. Only the last one is not a verdict about the dependency, so it must not be reported as "unhealthy".

**A plan in plain words**

1. `try`: await the probe with the cancellation token. `true` gives Healthy; `false` gives Unhealthy with `"{name} is unavailable."`.
2. `catch` exceptions and return Unhealthy with the same description and the exception attached.
3. Exclude from that catch: an `OperationCanceledException` that happened because **our** token was cancelled. Let it escape.

<details>
<summary>Hint 1</summary>

`catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)`

</details>

<details>
<summary>Hint 2</summary>

Why the second half of that condition? A probe may throw a timeout as an `OperationCanceledException` of its own. That *is* a dependency failure, and our token was not cancelled.

</details>

**Common mistakes**

- Letting a probe exception escape. The whole health endpoint then answers 500 and reports nothing useful.

**Check it:** `make test M=20 EX=2` &nbsp;·&nbsp; Windows: `.\course test 20 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · `StartupGate`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

A readiness check that follows the app's life: not ready while starting up, ready after `MarkReady()` is called, and not ready again from the moment the app begins to shut down.

**New ideas you will use**

- `IHostApplicationLifetime.ApplicationStopping` is a `CancellationToken` that is cancelled when shutdown starts. `IsCancellationRequested` tells you whether that has happened.
- `MarkReady` is called from one thread and the check runs on others, so the flag must be safe to share: `private volatile bool _ready;`.

**A plan in plain words**

1. `MarkReady()` sets the flag.
2. In the check, test shutdown **first**: `Unhealthy("Shutting down.")`.
3. Then: not ready gives `Unhealthy("Starting up.")`; otherwise `Healthy()`.

<details>
<summary>Hint 1</summary>

There is nothing to await: `return Task.FromResult(result);`

</details>

**Common mistakes**

- Checking the ready flag first. During shutdown the flag is still true, and the app would keep reporting ready.

**Check it:** `make test M=20 EX=3` &nbsp;·&nbsp; Windows: `.\course test 20 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · `AddOperations`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Register the two checks with the health check system, each under a name and labelled with the tag `ready`.

**New ideas you will use**

- `services.AddHealthChecks()` returns a builder. `.AddCheck<T>(name, tags: [...])` registers a check **type** that is resolved from DI. `.AddCheck(name, instance, tags: [...])` registers a ready-made object.
- `StartupGate` must be one shared object: the startup code calls `MarkReady()` on it and the health system asks it. So register it as a singleton, and use the `AddCheck<StartupGate>` form.

**A plan in plain words**

1. `services.AddSingleton<StartupGate>();`
2. `.AddCheck<StartupGate>("startup", tags: [ReadyTag])`
3. `.AddCheck("database", new DependencyHealthCheck("database", databaseProbe), tags: [ReadyTag])`

<details>
<summary>Hint 1</summary>

The names matter: the tests look for the entries `startup` and `database` in the health report.

</details>

**Common mistakes**

- `.AddCheck("startup", new StartupGate(...))`: that creates a second gate. `MarkReady()` on the DI one never reaches it, and the app is never ready.

**Check it:** `make test M=20 EX=4` &nbsp;·&nbsp; Windows: `.\course test 20 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · `MapOperations`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Expose three endpoints: `/health/live` (is the process alive?), `/health/ready` (can it take traffic?) and `/version` (which build is this?).

**New ideas you will use**

- `app.MapHealthChecks(path, new HealthCheckOptions { Predicate = ... })`. The predicate chooses which registered checks run for that endpoint.
- Liveness runs **no** checks: if the process can answer at all, it is alive. Readiness runs the checks tagged `ready`.
- `/version` reads `Build:Version` and `Build:Commit` from configuration. The build pipeline sets them as environment variables `Build__Version` and `Build__Commit` (exercise 1 explains the double underscore).

**A plan in plain words**

1. `/health/live` with `Predicate = _ => false`.
2. `/health/ready` with `Predicate = check => check.Tags.Contains(ReadyTag)`.
3. `/version`: return `new BuildInfo(config["Build:Version"] ?? "0.0.0-dev", config["Build:Commit"] ?? "local", env.EnvironmentName)`.

<details>
<summary>Hint 1</summary>

`IConfiguration config` and `IHostEnvironment env` can simply be parameters of the endpoint lambda; DI supplies them.

</details>

**Common mistakes**

- Leaving out the predicate on `/health/live`. It then runs every check, including the database, and a database outage gets your healthy app restarted in a loop.

**Check it:** `make test M=20 EX=5` &nbsp;·&nbsp; Windows: `.\course test 20 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- **Pin and patch base images**, and rebuild regularly; most container CVEs come from the base layer.
  The `-chiseled` / `-alpine` / distroless variants shrink the attack surface further.
- **Never bake secrets into an image** or pass them as build args: layers are forever.
- **Database migrations are a deployment step**, not app startup. `EnsureCreated`/`Migrate()` on
  startup races when several instances start together. Use `dotnet ef migrations bundle` or a
  migration job, and make schema changes backwards compatible (expand, migrate, contract).
- **SQLite in a container** is fine for this capstone and wrong for anything with two instances.
- **Stamp the build** (`/version`, or `InformationalVersion` with the commit SHA) so "what is
  running in prod?" has a one-request answer.
- **Set resource limits** and know that the .NET GC reads the container's memory limit.
  `DOTNET_gcServer`, `TieredPGO` and Native AOT are the knobs for startup time and footprint.
- Behind a reverse proxy, configure `UseForwardedHeaders` with known proxies or HTTPS redirects
  and client IPs will be wrong.
- CI should also run `dotnet format --verify-no-changes` and
  `dotnet list package --vulnerable --include-transitive` (module 19).
