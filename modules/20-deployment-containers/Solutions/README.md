# Solutions explained · 20 · Deployment: configuration, health, containers and CI

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### EnvConfig.Build

*Traced with prefix "APP_" and the variable  APP_Smtp__Port = 2525*

![Line-by-line walkthrough of EnvConfig.Build](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
public static IConfiguration Build(
    IReadOnlyDictionary<string, string?> defaults,
    IReadOnlyDictionary<string, string?> environment,
    string prefix)
{
    var overrides = environment
        .Where(pair => pair.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        .Select(pair => KeyValuePair.Create(pair.Key[prefix.Length..].Replace("__", ":"),
            pair.Value));

    return new ConfigurationBuilder()
        .AddInMemoryCollection(defaults)
        .AddInMemoryCollection(overrides)
        .Build();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 2 | Two inputs: defaults (as from appsettings.json) and the process environment. | `defaults: Smtp:Port = 25`<br>`env: APP_Smtp__Port = 2525, PATH = ...` |
| 7 | Keep only variables with our prefix. PATH and the rest are ignored. | `kept: APP_Smtp__Port` |
| 8 | Cut the prefix off, and turn the double underscore into a colon. | `Smtp__Port  ->  "Smtp:Port"` |
| 12 | Sources are layered in order. First the defaults... | `Smtp:Port = 25` |
| 13 | ...then the environment. A LATER source wins for the same key. | `Smtp:Port = 2525` |
| 14 | The result is ordinary IConfiguration. The application cannot tell where a value came from. | `config["Smtp:Port"] = "2525"` |

**Why it is written this way**

- One build artefact, many environments: the same container image runs in test and production, and only environment variables differ (the *twelve-factor* rule).
- Double underscore stands for the colon because `:` is not allowed in variable names on Linux.
- A prefix keeps your settings apart from the hundreds of unrelated variables on a machine. In real code this is one call: `AddEnvironmentVariables("APP_")`.

## Exercise 2

### DependencyHealthCheck

*Three outcomes of probing the database*

![Line-by-line walkthrough of DependencyHealthCheck](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public sealed class DependencyHealthCheck(string name,
    Func<CancellationToken, Task<bool>> probe) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await probe(cancellationToken)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy($"{name} is unavailable.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy($"{name} is unavailable.", ex);
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The check is given a probe: a function that tries the dependency and says true or false. | `name = "database"` |
| 9 | Outcome 1: the probe returns true. | `probe = true` |
| 10 | Healthy. | `Healthy` |
| 11 | Outcome 2: the probe returns false. | `Unhealthy "database is unavailable."` |
| 13 | Outcome 3: the probe THROWS (connection refused, timeout). A health check must report, not crash. | `probe throws SocketException` |
| 15 | Unhealthy again, with the exception attached for the logs. | `Unhealthy (with exception)` |
| 13 | One exception is let through: cancellation that the CALLER asked for. | `caller cancelled -> rethrown` |

**Why it is written this way**

- The orchestrator (Kubernetes, a load balancer) only understands healthy or not. An unhandled exception would turn "database down" into a confusing 500.
- The filter distinguishes "the health request itself was cancelled" from "the probe timed out internally". The second is a real failure and must be reported as unhealthy.

## Exercise 3

### StartupGate

*The answer over the life of the application*

![Line-by-line walkthrough of StartupGate](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public sealed class StartupGate(IHostApplicationLifetime lifetime) : IHealthCheck
{
    private volatile bool _ready;

    public void MarkReady() => _ready = true;

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var result = lifetime.ApplicationStopping.IsCancellationRequested
            ? HealthCheckResult.Unhealthy("Shutting down.")
            : !_ready ? HealthCheckResult.Unhealthy("Starting up.")
            : HealthCheckResult.Healthy();

        return Task.FromResult(result);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | A flag written by the startup code and read by health requests on other threads. 'volatile' makes every read see the latest value. | `_ready = false` |
| 12 | Phase 1: the process runs but is still warming up (migrations, caches). | `Unhealthy "Starting up."`<br>`-> no traffic yet` |
| 5 | Startup finishes and calls MarkReady. | `_ready = true` |
| 13 | Phase 2: ready. The load balancer starts sending requests. | `Healthy`<br>`-> receives traffic` |
| 10 | Phase 3: shutdown has begun (SIGTERM). This is checked FIRST. | `Unhealthy "Shutting down."`<br>`-> traffic drains away` |
| 15 | Nothing asynchronous happened, so wrap the result in a finished task. |  |

**Why it is written this way**

- "The process is running" and "it can serve requests" are different facts. Readiness tells the load balancer **when to send traffic**, at both ends of the application's life.
- Reporting unhealthy as soon as shutdown starts lets in-flight requests finish while new ones go elsewhere: a deployment without dropped requests.

## Exercise 4

### AddOperations

*Registering the health checks*

![Line-by-line walkthrough of AddOperations](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public static IServiceCollection AddOperations(this IServiceCollection services,
    Func<CancellationToken, Task<bool>> databaseProbe)
{
    services.AddSingleton<StartupGate>();
    services.AddHealthChecks()
        .AddCheck<StartupGate>("startup", tags: [ReadyTag])
        .AddCheck("database", new DependencyHealthCheck("database", databaseProbe),
            tags: [ReadyTag]);
    return services;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | The gate holds state (the ready flag), so it must be ONE shared instance. | `StartupGate  singleton` |
| 5 | Start the list of health checks. | `checks: [ ]` |
| 6 | Check 1 is resolved from DI, so it is that same singleton. Tagged 'ready'. | `checks: [startup #ready]` |
| 7 | Check 2: an instance built here around the database probe. Also tagged 'ready'. | `checks: [startup #ready,`<br>`         database #ready]` |
| 9 | Tags are labels; exercise 5 uses them to choose which checks an endpoint runs. |  |

**Why it is written this way**

- If `StartupGate` were not a singleton, the application would call `MarkReady()` on one object while the health endpoint asked another, and readiness would never turn green.
- Tags let one set of checks serve several endpoints with different questions.

## Exercise 5

### MapOperations

*Three endpoints an orchestrator and an operator rely on*

![Line-by-line walkthrough of MapOperations](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public static IEndpointRouteBuilder MapOperations(this IEndpointRouteBuilder app)
{
    app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
    app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check =>
        check.Tags.Contains(ReadyTag) });

    app.MapGet("/version", (IConfiguration config, IHostEnvironment env) => new BuildInfo(
        config["Build:Version"] ?? "0.0.0-dev",
        config["Build:Commit"] ?? "local",
        env.EnvironmentName));

    return app;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Liveness: 'is the process alive?' The predicate selects NO checks, so it answers 200 whenever the app can respond at all. | `GET /health/live  -> 200`<br>`(runs 0 checks)` |
| 4 | Readiness: 'can it take traffic?' Runs every check tagged 'ready'. | `GET /health/ready`<br>`startup + database` |
| 4 | If the database is down: 503. The instance is taken out of rotation but NOT restarted. | `database down -> 503` |
| 7 | Which build is running? Values are stamped in by the build pipeline through configuration. | `GET /version` |
| 8 | '??' supplies a default when the key is missing, as on a developer machine. | `{ version: "1.4.2",`<br>`  commit: "9f1c2e",`<br>`  environment: "Production" }` |

**Why it is written this way**

- Liveness failing means **restart me**. Readiness failing means **stop sending me traffic**. If liveness checked the database, a database outage would make the orchestrator restart every instance in a loop, turning one problem into two.
- `/version` answers the first question of every incident: "which code is actually running there?"
