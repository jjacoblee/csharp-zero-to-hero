from lib import *


class S20E1(Sol):
    title = "20 · Solution 1 · EnvConfig.Build"
    goal = 'Traced with prefix "APP_" and the variable  APP_Smtp__Port = 2525'
    module, anchor = "20", "IConfiguration Build("
    steps = [
        ("defaults,", "Two inputs: defaults (as from appsettings.json) and the process environment.", 'defaults: Smtp:Port = 25\nenv: APP_Smtp__Port = 2525, PATH = ...'),
        ("StartsWith(prefix", "Keep only variables with our prefix. PATH and the rest are ignored.", "kept: APP_Smtp__Port"),
        ("pair.Key[prefix.Length..]", "Cut the prefix off, and turn the double underscore into a colon.", 'Smtp__Port  ->  "Smtp:Port"'),
        (".AddInMemoryCollection(defaults)", "Sources are layered in order. First the defaults...", "Smtp:Port = 25"),
        (".AddInMemoryCollection(overrides)", "...then the environment. A LATER source wins for the same key.", "Smtp:Port = 2525"),
        (".Build()", "The result is ordinary IConfiguration. The application cannot tell where a value came from.", 'config["Smtp:Port"] = "2525"'),
    ]
    why = [
        "One build artefact, many environments: the same container image runs in test and production, and only environment variables differ (the *twelve-factor* rule).",
        "Double underscore stands for the colon because `:` is not allowed in variable names on Linux.",
        "A prefix keeps your settings apart from the hundreds of unrelated variables on a machine. In real code this is one call: `AddEnvironmentVariables(\"APP_\")`.",
    ]


class S20E2(Sol):
    title = "20 · Solution 2 · DependencyHealthCheck"
    goal = "Three outcomes of probing the database"
    module, anchor = "20", "class DependencyHealthCheck("
    steps = [
        (0, "The check is given a probe: a function that tries the dependency and says true or false.", 'name = "database"'),
        ("await probe(cancellationToken)", "Outcome 1: the probe returns true.", "probe = true"),
        ("HealthCheckResult.Healthy()", "Healthy.", "Healthy"),
        ("Unhealthy($\"{name} is unavailable.\")", "Outcome 2: the probe returns false.", 'Unhealthy "database is unavailable."'),
        ("catch (Exception ex) when", "Outcome 3: the probe THROWS (connection refused, timeout). A health check must report, not crash.", "probe throws SocketException"),
        ("Unhealthy($\"{name} is unavailable.\", ex)", "Unhealthy again, with the exception attached for the logs.", "Unhealthy (with exception)"),
        ("catch (Exception ex) when", "One exception is let through: cancellation that the CALLER asked for.", "caller cancelled -> rethrown"),
    ]
    why = [
        "The orchestrator (Kubernetes, a load balancer) only understands healthy or not. An unhandled exception would turn \"database down\" into a confusing 500.",
        "The filter distinguishes \"the health request itself was cancelled\" from \"the probe timed out internally\". The second is a real failure and must be reported as unhealthy.",
    ]


class S20E3(Sol):
    title = "20 · Solution 3 · StartupGate"
    goal = "The answer over the life of the application"
    module, anchor = "20", "class StartupGate("
    steps = [
        ("volatile bool _ready", "A flag written by the startup code and read by health requests on other threads. 'volatile' makes every read see the latest value.", "_ready = false"),
        ("Starting up.", "Phase 1: the process runs but is still warming up (migrations, caches).", 'Unhealthy "Starting up."\n-> no traffic yet'),
        ("MarkReady()", "Startup finishes and calls MarkReady.", "_ready = true"),
        ("HealthCheckResult.Healthy()", "Phase 2: ready. The load balancer starts sending requests.", "Healthy\n-> receives traffic"),
        ("ApplicationStopping", "Phase 3: shutdown has begun (SIGTERM). This is checked FIRST.", 'Unhealthy "Shutting down."\n-> traffic drains away'),
        ("Task.FromResult", "Nothing asynchronous happened, so wrap the result in a finished task.", ""),
    ]
    why = [
        "\"The process is running\" and \"it can serve requests\" are different facts. Readiness tells the load balancer **when to send traffic**, at both ends of the application's life.",
        "Reporting unhealthy as soon as shutdown starts lets in-flight requests finish while new ones go elsewhere: a deployment without dropped requests.",
    ]


class S20E4(Sol):
    title = "20 · Solution 4 · AddOperations"
    goal = "Registering the health checks"
    module, anchor = "20", "AddOperations("
    steps = [
        ("AddSingleton<StartupGate>", "The gate holds state (the ready flag), so it must be ONE shared instance.", "StartupGate  singleton"),
        ("AddHealthChecks", "Start the list of health checks.", "checks: [ ]"),
        ("AddCheck<StartupGate>", "Check 1 is resolved from DI, so it is that same singleton. Tagged 'ready'.", "checks: [startup #ready]"),
        ('AddCheck("database"', "Check 2: an instance built here around the database probe. Also tagged 'ready'.", "checks: [startup #ready,\n         database #ready]"),
        ("return services", "Tags are labels; exercise 5 uses them to choose which checks an endpoint runs.", ""),
    ]
    why = [
        "If `StartupGate` were not a singleton, the application would call `MarkReady()` on one object while the health endpoint asked another, and readiness would never turn green.",
        "Tags let one set of checks serve several endpoints with different questions.",
    ]


class S20E5(Sol):
    title = "20 · Solution 5 · MapOperations"
    goal = "Three endpoints an orchestrator and an operator rely on"
    module, anchor = "20", "MapOperations("
    steps = [
        ('"/health/live"', "Liveness: 'is the process alive?' The predicate selects NO checks, so it answers 200 whenever the app can respond at all.", "GET /health/live  -> 200\n(runs 0 checks)"),
        ('"/health/ready"', "Readiness: 'can it take traffic?' Runs every check tagged 'ready'.", "GET /health/ready\nstartup + database"),
        ('"/health/ready"', "If the database is down: 503. The instance is taken out of rotation but NOT restarted.", "database down -> 503"),
        ('"/version"', "Which build is running? Values are stamped in by the build pipeline through configuration.", 'GET /version'),
        ('?? "0.0.0-dev"', "'??' supplies a default when the key is missing, as on a developer machine.", '{ version: "1.4.2",\n  commit: "9f1c2e",\n  environment: "Production" }'),
    ]
    why = [
        "Liveness failing means **restart me**. Readiness failing means **stop sending me traffic**. If liveness checked the database, a database outage would make the orchestrator restart every instance in a loop, turning one problem into two.",
        "`/version` answers the first question of every incident: \"which code is actually running there?\"",
    ]
