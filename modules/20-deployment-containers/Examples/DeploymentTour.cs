using System.Net;
using M20.Deployment.Support;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

namespace M20.Deployment.Examples;

public class DeploymentTour
{
    [Fact]
    public void Later_configuration_sources_win()
    {
        // The default order in WebApplication.CreateBuilder: appsettings.json, appsettings.{Environment}.json,
        // user secrets (Development only), environment variables, command line. Last one wins.
        // That is how ONE build artefact runs in every environment: the image never changes, the environment does.
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Db:Host"] = "localhost", ["Db:Port"] = "5432" })   // "appsettings.json"
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Db:Host"] = "db.internal" })                        // "environment"
            .Build();

        Assert.Equal("db.internal", config["Db:Host"]);
        Assert.Equal("5432", config["Db:Port"]);
    }

    [Fact]
    public void Environment_variables_use_double_underscore_for_nesting()
    {
        // ':' is not legal in env var names on every platform, so Db__Host maps to Db:Host.
        Environment.SetEnvironmentVariable("M20TOUR_Db__Host", "from-env");
        try
        {
            var config = new ConfigurationBuilder().AddEnvironmentVariables(prefix: "M20TOUR_").Build();

            Assert.Equal("from-env", config["Db:Host"]);
            Assert.Equal("from-env", config.GetSection("Db")["Host"]);
        }
        finally
        {
            Environment.SetEnvironmentVariable("M20TOUR_Db__Host", null);
        }
    }

    [Fact]
    public async Task Health_endpoints_report_200_or_503()
    {
        var healthy = true;
        await using var app = await TestApp.StartAsync(
            web => web.MapHealthChecks("/health"),
            services => services.AddHealthChecks()
                .AddCheck("toggle", () => healthy ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("down")));

        Assert.Equal(HttpStatusCode.OK, (await app.Client.GetAsync("/health")).StatusCode);
        Assert.Equal("Healthy", await app.Client.GetStringAsync("/health"));

        healthy = false;

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await app.Client.GetAsync("/health")).StatusCode);
    }

    [Fact]
    public async Task Tags_split_liveness_from_readiness()
    {
        // Liveness: "restart me if this fails". Readiness: "stop sending me traffic if this fails".
        // A database outage must fail readiness only. If it failed liveness, the orchestrator would
        // restart every healthy instance in a loop and turn a blip into an outage.
        await using var app = await TestApp.StartAsync(
            web =>
            {
                web.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
                web.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });
            },
            services => services.AddHealthChecks()
                .AddCheck("database", () => HealthCheckResult.Unhealthy("db is down"), tags: ["ready"]));

        Assert.Equal(HttpStatusCode.OK, (await app.Client.GetAsync("/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await app.Client.GetAsync("/health/ready")).StatusCode);
    }

    [Fact]
    public async Task The_host_signals_shutdown_through_a_cancellation_token()
    {
        // SIGTERM (docker stop, a Kubernetes rollout) -> ApplicationStopping fires -> in-flight
        // requests and BackgroundServices get HostOptions.ShutdownTimeout (30 s by default) to finish.
        using var host = Host.CreateApplicationBuilder().Build();
        var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
        await host.StartAsync();

        Assert.False(lifetime.ApplicationStopping.IsCancellationRequested);

        await host.StopAsync();

        Assert.True(lifetime.ApplicationStopping.IsCancellationRequested);
        Assert.True(lifetime.ApplicationStopped.IsCancellationRequested);
    }
}
