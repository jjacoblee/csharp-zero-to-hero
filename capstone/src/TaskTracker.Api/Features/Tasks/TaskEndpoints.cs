using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using TaskTracker.Api.Infrastructure;

namespace TaskTracker.Api.Features.Tasks;

public static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTasks(this IEndpointRouteBuilder app)
    {
        var tasks = app.MapGroup("/tasks").WithTags("Tasks");

        // `status` arrives as a string on purpose: minimal API enum binding is case-sensitive, and
        // "?status=overdue" should work as well as "?status=Overdue".
        tasks.MapGet("/", async Task<Results<Ok<PagedResponse<TaskResponse>>, ValidationProblem>> (
            TaskService service, CancellationToken ct, string? status = null, int? page = null, int? pageSize = null) =>
        {
            var filter = TaskStatusFilter.All;
            if (status is not null && !Enum.TryParse(status, ignoreCase: true, out filter))
            {
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["status"] = [$"Unknown status '{status}'. Use one of: {string.Join(", ", Enum.GetNames<TaskStatusFilter>())}."],
                });
            }

            return TypedResults.Ok(await service.ListAsync(filter, page, pageSize, ct));
        });

        tasks.MapGet("/{id:int}", async Task<Results<Ok<TaskResponse>, NotFound>> (int id, TaskService service, CancellationToken ct) =>
            await service.GetAsync(id, ct) is { } task ? TypedResults.Ok(task) : TypedResults.NotFound());

        tasks.MapPost("/", async Task<Results<Created<TaskResponse>, ValidationProblem>> (
            CreateTaskRequest request, TaskService service, IOptions<TaskTrackerOptions> options, CancellationToken ct) =>
        {
            if (ValidateTitle(request.Title, options.Value) is { } errors) return TypedResults.ValidationProblem(errors);

            var task = await service.CreateAsync(request, ct);
            return TypedResults.Created($"/tasks/{task.Id}", task);
        });

        tasks.MapPut("/{id:int}", async Task<Results<Ok<TaskResponse>, NotFound, ValidationProblem>> (
            int id, UpdateTaskRequest request, TaskService service, IOptions<TaskTrackerOptions> options, CancellationToken ct) =>
        {
            if (ValidateTitle(request.Title, options.Value) is { } errors) return TypedResults.ValidationProblem(errors);

            return await service.UpdateAsync(id, request, ct) is { } task ? TypedResults.Ok(task) : TypedResults.NotFound();
        });

        tasks.MapPost("/{id:int}/complete", async Task<Results<Ok<TaskResponse>, NotFound>> (int id, TaskService service, CancellationToken ct) =>
            await service.CompleteAsync(id, ct) is { } task ? TypedResults.Ok(task) : TypedResults.NotFound());

        tasks.MapPost("/{id:int}/reopen", async Task<Results<Ok<TaskResponse>, NotFound>> (int id, TaskService service, CancellationToken ct) =>
            await service.ReopenAsync(id, ct) is { } task ? TypedResults.Ok(task) : TypedResults.NotFound());

        tasks.MapDelete("/{id:int}", async Task<Results<NoContent, NotFound>> (int id, TaskService service, CancellationToken ct) =>
            await service.DeleteAsync(id, ct) ? TypedResults.NoContent() : TypedResults.NotFound());

        return app;
    }

    private static Dictionary<string, string[]>? ValidateTitle(string? title, TaskTrackerOptions options)
    {
        if (string.IsNullOrWhiteSpace(title))
            return new() { ["title"] = ["Title is required."] };

        if (title.Trim().Length > options.MaxTitleLength)
            return new() { ["title"] = [$"Title must be at most {options.MaxTitleLength} characters."] };

        return null;
    }
}
