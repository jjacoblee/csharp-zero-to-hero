using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

namespace M20.Deployment.Exercises;

// EXERCISE 1: Twelve-factor configuration by hand, to see what AddEnvironmentVariables(prefix) does.
//   Start from `defaults` (keys already in "Section:Key" form), then overlay every environment
//   entry whose name starts with `prefix` (case-insensitive):
//     - strip the prefix
//     - "__" becomes ":"            APP_ConnectionStrings__Tasks -> ConnectionStrings:Tasks
//   Entries without the prefix are ignored. Environment wins over defaults.
//   Configuration keys are case-insensitive, so APP_LOGGING__LEVEL overrides Logging:Level.
public static class EnvConfig
{
    public static IConfiguration Build(
        IReadOnlyDictionary<string, string?> defaults,
        IReadOnlyDictionary<string, string?> environment,
        string prefix)
    {
        throw new NotImplementedException("TODO");
    }
}

// EXERCISE 2: A health check for a downstream dependency.
//   - probe returns true            -> Healthy
//   - probe returns false           -> Unhealthy with description "{name} is unavailable."
//   - probe throws                  -> Unhealthy with the same description AND the exception attached
//   - the check's own cancellation  -> let OperationCanceledException propagate (the host is shutting down
//                                      or the probe timed out; that is not the dependency's verdict)
public sealed class DependencyHealthCheck(string name, Func<CancellationToken, Task<bool>> probe) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("TODO");
    }
}

// EXERCISE 3: Readiness that follows the application's lifecycle.
//   Not ready until MarkReady() has been called (migrations run, caches warm...).
//   Not ready again as soon as the host begins shutting down (lifetime.ApplicationStopping),
//   so the load balancer stops routing here BEFORE the process exits: that is a zero-downtime deploy.
//   Descriptions: "Starting up." / "Shutting down."
public sealed class StartupGate(IHostApplicationLifetime lifetime) : IHealthCheck
{
    private volatile bool _ready;

    public void MarkReady() => _ready = true;

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("TODO");
    }
}

public sealed record BuildInfo(string Version, string Commit, string Environment);

public static class OperationsSetup
{
    public const string ReadyTag = "ready";

    // EXERCISE 4: Register the operational services.
    //   - StartupGate as a singleton, and as a health check named "startup" tagged ReadyTag
    //     (the check must be the SAME singleton instance: use AddCheck<StartupGate>)
    //   - a DependencyHealthCheck named "database" tagged ReadyTag that uses `databaseProbe`
    public static IServiceCollection AddOperations(this IServiceCollection services, Func<CancellationToken, Task<bool>> databaseProbe)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 5: Map the operational endpoints.
    //   GET /health/live   -> runs NO checks: 200 as long as the process can answer
    //   GET /health/ready  -> runs only checks tagged ReadyTag: 200 or 503
    //   GET /version       -> BuildInfo from configuration: Build:Version (default "0.0.0-dev"),
    //                         Build:Commit (default "local"), and the host environment name.
    //                         In a container these arrive as Build__Version / Build__Commit env vars
    //                         set by the pipeline, so you can always tell WHAT is running.
    public static IEndpointRouteBuilder MapOperations(this IEndpointRouteBuilder app)
    {
        throw new NotImplementedException("TODO");
    }
}
