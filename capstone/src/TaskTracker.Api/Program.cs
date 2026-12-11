using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using TaskTracker.Api.Data;
using TaskTracker.Api.Features.Tasks;
using TaskTracker.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// 1. Services. One extension method per concern keeps this file a table of contents.
builder.Services.AddTaskTracker();
builder.Services.AddOpenApi();

var app = builder.Build();

await app.Services.InitializeDatabaseAsync();

// 2. Middleware. Order is behaviour.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();   // GET /openapi/v1.json
}

// 3. Endpoints.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });   // process is up
app.MapHealthChecks("/health/ready");                                                     // dependencies are up
app.MapTasks();

app.Run();
