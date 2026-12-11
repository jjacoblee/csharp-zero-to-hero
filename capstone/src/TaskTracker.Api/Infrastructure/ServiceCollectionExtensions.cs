using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using TaskTracker.Api.Data;
using TaskTracker.Api.Domain;
using TaskTracker.Api.Features.Tasks;

namespace TaskTracker.Api.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTaskTracker(this IServiceCollection services)
    {
        // Options: bound, validated, and checked at startup (module 08).
        services.AddOptions<TaskTrackerOptions>()
            .BindConfiguration(TaskTrackerOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Data. The connection string is read when the context is first needed, not here, so tests
        // (and environment variables) can override configuration (modules 10 and 11).
        services.AddDbContext<TaskDb>((provider, db) =>
            db.UseSqlite(provider.GetRequiredService<IConfiguration>().GetConnectionString("Tasks")));

        // TryAdd: a test can register its own TimeProvider first, or replace this one.
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<TaskService>();
        services.AddSingleton<TaskMetrics>();
        services.AddHostedService<OverdueScanner>();

        // Errors as RFC 9457 problem details (module 09).
        services.AddProblemDetails();
        services.AddExceptionHandler<DomainRuleExceptionHandler>();

        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

        // Enums as strings on the wire: "High", not 2.
        services.ConfigureHttpJsonOptions(json => json.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        return services;
    }
}

public sealed class DomainRuleExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DomainRuleException) return false;

        await Results.Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Business rule violated",
            detail: exception.Message).ExecuteAsync(httpContext);
        return true;
    }
}

public sealed class DatabaseHealthCheck(TaskDb db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Cannot connect to the task database.");
}
