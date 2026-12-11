using System.Net;
using System.Net.Http.Json;
using M20.Deployment.Support;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

namespace M20.Deployment.Tests;

public class EnvConfigTests
{
    private static readonly Dictionary<string, string?> Defaults = new()
    {
        ["ConnectionStrings:Tasks"] = "Data Source=local.db",
        ["Logging:Level"] = "Information",
        ["Feature:Export"] = "false",
    };

    [Fact]
    public void Ex1_Defaults_apply_when_the_environment_is_silent()
    {
        var config = EnvConfig.Build(Defaults, new Dictionary<string, string?>(), "APP_");

        Assert.Equal("Data Source=local.db", config["ConnectionStrings:Tasks"]);
    }

    [Fact]
    public void Ex1_Prefixed_variables_override_and_nest_with_double_underscore()
    {
        var env = new Dictionary<string, string?>
        {
            ["APP_ConnectionStrings__Tasks"] = "Data Source=/data/prod.db",
            ["APP_Feature__Export"] = "true",
            ["APP_Brand"] = "Acme",
        };

        var config = EnvConfig.Build(Defaults, env, "APP_");

        Assert.Equal("Data Source=/data/prod.db", config["ConnectionStrings:Tasks"]);
        Assert.Equal("Data Source=/data/prod.db", config.GetConnectionString("Tasks"));
        Assert.True(config.GetValue<bool>("Feature:Export"));
        Assert.Equal("Acme", config["Brand"]);
        Assert.Equal("Information", config["Logging:Level"]);
    }

    [Fact]
    public void Ex1_Unprefixed_variables_are_ignored()
    {
        var env = new Dictionary<string, string?> { ["PATH"] = "/usr/bin", ["Logging__Level"] = "Debug" };

        var config = EnvConfig.Build(Defaults, env, "APP_");

        Assert.Null(config["PATH"]);
        Assert.Equal("Information", config["Logging:Level"]);
    }

    [Fact]
    public void Ex1_Matching_is_case_insensitive()
    {
        var env = new Dictionary<string, string?> { ["app_LOGGING__LEVEL"] = "Warning" };

        var config = EnvConfig.Build(Defaults, env, "APP_");

        Assert.Equal("Warning", config["Logging:Level"]);
    }
}

public class DependencyHealthCheckTests
{
    private static Task<HealthCheckResult> Check(Func<CancellationToken, Task<bool>> probe, CancellationToken ct = default) =>
        new DependencyHealthCheck("billing-api", probe).CheckHealthAsync(new HealthCheckContext(), ct);

    [Fact]
    public async Task Ex2_Healthy_when_the_probe_succeeds() =>
        Assert.Equal(HealthStatus.Healthy, (await Check(_ => Task.FromResult(true))).Status);

    [Fact]
    public async Task Ex2_Unhealthy_when_the_probe_says_no()
    {
        var result = await Check(_ => Task.FromResult(false));

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Equal("billing-api is unavailable.", result.Description);
        Assert.Null(result.Exception);
    }

    [Fact]
    public async Task Ex2_Unhealthy_with_the_exception_when_the_probe_throws()
    {
        var boom = new HttpRequestException("connection refused");

        var result = await Check(_ => throw boom);

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Equal("billing-api is unavailable.", result.Description);
        Assert.Same(boom, result.Exception);
    }

    [Fact]
    public async Task Ex2_A_probe_that_times_out_on_its_own_is_unhealthy()
    {
        // The probe's own internal timeout: the caller's token was never cancelled.
        var result = await Check(_ => throw new TaskCanceledException("the HTTP call timed out"));

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
    }

    [Fact]
    public async Task Ex2_Cancellation_of_the_check_itself_propagates()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Check(async ct => { await Task.Delay(Timeout.Infinite, ct); return true; }, cts.Token));
    }
}

public class StartupGateTests
{
    private sealed class FakeLifetime : IHostApplicationLifetime
    {
        public CancellationTokenSource Stopping { get; } = new();
        public CancellationToken ApplicationStarted => CancellationToken.None;
        public CancellationToken ApplicationStopping => Stopping.Token;
        public CancellationToken ApplicationStopped => CancellationToken.None;
        public void StopApplication() => Stopping.Cancel();
    }

    [Fact]
    public async Task Ex3_Follows_the_application_lifecycle()
    {
        var lifetime = new FakeLifetime();
        var gate = new StartupGate(lifetime);

        var starting = await gate.CheckHealthAsync(new HealthCheckContext());
        gate.MarkReady();
        var running = await gate.CheckHealthAsync(new HealthCheckContext());
        lifetime.StopApplication();
        var stopping = await gate.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal((HealthStatus.Unhealthy, "Starting up."), (starting.Status, starting.Description));
        Assert.Equal(HealthStatus.Healthy, running.Status);
        Assert.Equal((HealthStatus.Unhealthy, "Shutting down."), (stopping.Status, stopping.Description));
    }
}

public class OperationalEndpointTests
{
    private static Task<TestApp> StartAsync(Func<bool> databaseUp, Dictionary<string, string?>? configuration = null) =>
        TestApp.StartAsync(
            app => app.MapOperations(),
            services => services.AddOperations(_ => Task.FromResult(databaseUp())),
            configuration);

    [Fact]
    public async Task Ex4_Registers_both_readiness_checks_with_the_ready_tag()
    {
        await using var app = await StartAsync(() => true);

        var registrations = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<HealthCheckServiceOptions>>().Value.Registrations;

        Assert.Equal(["database", "startup"], registrations.Select(r => r.Name).Order());
        Assert.All(registrations, r => Assert.Contains(OperationsSetup.ReadyTag, r.Tags));
    }

    [Fact]
    public async Task Ex5_Not_ready_until_startup_work_has_finished()
    {
        await using var app = await StartAsync(() => true);

        var before = await app.Client.GetAsync("/health/ready");
        app.Services.GetRequiredService<StartupGate>().MarkReady();   // proves the check IS the singleton
        var after = await app.Client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, before.StatusCode);
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
    }

    [Fact]
    public async Task Ex5_A_database_outage_fails_readiness_but_not_liveness()
    {
        var databaseUp = true;
        await using var app = await StartAsync(() => databaseUp);
        app.Services.GetRequiredService<StartupGate>().MarkReady();

        databaseUp = false;
        var ready = await app.Client.GetAsync("/health/ready");
        var live = await app.Client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);

        databaseUp = true;
        Assert.Equal(HttpStatusCode.OK, (await app.Client.GetAsync("/health/ready")).StatusCode);
    }

    [Fact]
    public async Task Ex5_Liveness_is_ok_even_before_startup_completes()
    {
        await using var app = await StartAsync(() => false);

        Assert.Equal(HttpStatusCode.OK, (await app.Client.GetAsync("/health/live")).StatusCode);
    }

    [Fact]
    public async Task Ex5_Version_reports_what_the_pipeline_stamped()
    {
        await using var app = await StartAsync(() => true, new() { ["Build:Version"] = "2.4.1", ["Build:Commit"] = "9f3c2ab" });

        var info = await app.Client.GetFromJsonAsync<BuildInfo>("/version");

        Assert.Equal(new BuildInfo("2.4.1", "9f3c2ab", "Test"), info);
    }

    [Fact]
    public async Task Ex5_Version_has_safe_defaults_for_local_runs()
    {
        await using var app = await StartAsync(() => true);

        Assert.Equal(new BuildInfo("0.0.0-dev", "local", "Test"), await app.Client.GetFromJsonAsync<BuildInfo>("/version"));
    }
}
