using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TaskTracker.Api.Data;
using TaskTracker.Api.Domain;
using TaskTracker.Api.Infrastructure;

namespace TaskTracker.Api.Features.Tasks;

/// <summary>
/// Application logic for tasks. Scoped (it holds a DbContext), with every dependency injected:
/// the database, the clock, settings, a logger and metrics. Nothing here knows about HTTP.
/// </summary>
public sealed partial class TaskService(
    TaskDb db,
    TimeProvider clock,
    IOptions<TaskTrackerOptions> options,
    TaskMetrics metrics,
    ILogger<TaskService> logger)
{
    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;

    public async Task<PagedResponse<TaskResponse>> ListAsync(TaskStatusFilter status, int? page, int? pageSize, CancellationToken ct)
    {
        var now = UtcNow;
        var pageNumber = Math.Max(page ?? 1, 1);
        var size = Math.Clamp(pageSize ?? options.Value.DefaultPageSize, 1, 100);

        var query = status switch
        {
            TaskStatusFilter.Open => db.Tasks.Where(t => t.CompletedAt == null),
            TaskStatusFilter.Done => db.Tasks.Where(t => t.CompletedAt != null),
            TaskStatusFilter.Overdue => db.Tasks.Where(t => t.CompletedAt == null && t.DueAt != null && t.DueAt < now),
            _ => db.Tasks,
        };

        var total = await query.CountAsync(ct);
        var tasks = await query
            .AsNoTracking()
            .OrderBy(t => t.CompletedAt != null)   // open tasks first
            .ThenBy(t => t.DueAt == null)          // then those with a due date
            .ThenBy(t => t.DueAt)
            .ThenBy(t => t.Id)
            .Skip((pageNumber - 1) * size)
            .Take(size)
            .ToListAsync(ct);

        return new PagedResponse<TaskResponse>(tasks.ConvertAll(t => TaskResponse.From(t, now)), pageNumber, size, total);
    }

    public async Task<TaskResponse?> GetAsync(int id, CancellationToken ct)
    {
        var task = await db.Tasks.AsNoTracking().SingleOrDefaultAsync(t => t.Id == id, ct);
        return task is null ? null : TaskResponse.From(task, UtcNow);
    }

    public async Task<TaskResponse> CreateAsync(CreateTaskRequest request, CancellationToken ct)
    {
        var task = new TaskItem(request.Title!, UtcNow, request.Notes, request.DueAt?.ToUniversalTime(), request.Priority);
        db.Tasks.Add(task);
        await db.SaveChangesAsync(ct);

        metrics.TaskCreated(task.Priority);
        LogCreated(task.Id, task.Priority);
        return TaskResponse.From(task, UtcNow);
    }

    public async Task<TaskResponse?> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken ct)
    {
        var task = await db.Tasks.SingleOrDefaultAsync(t => t.Id == id, ct);
        if (task is null) return null;

        task.Update(request.Title!, request.Notes, request.DueAt?.ToUniversalTime(), request.Priority);
        await db.SaveChangesAsync(ct);
        return TaskResponse.From(task, UtcNow);
    }

    public async Task<TaskResponse?> CompleteAsync(int id, CancellationToken ct)
    {
        var task = await db.Tasks.SingleOrDefaultAsync(t => t.Id == id, ct);
        if (task is null) return null;

        task.Complete(UtcNow);   // throws DomainRuleException -> 409
        await db.SaveChangesAsync(ct);

        metrics.TaskCompleted();
        LogCompleted(task.Id);
        return TaskResponse.From(task, UtcNow);
    }

    public async Task<TaskResponse?> ReopenAsync(int id, CancellationToken ct)
    {
        var task = await db.Tasks.SingleOrDefaultAsync(t => t.Id == id, ct);
        if (task is null) return null;

        task.Reopen();
        await db.SaveChangesAsync(ct);
        return TaskResponse.From(task, UtcNow);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct) =>
        await db.Tasks.Where(t => t.Id == id).ExecuteDeleteAsync(ct) > 0;

    public Task<int> CountOverdueAsync(CancellationToken ct)
    {
        var now = UtcNow;
        return db.Tasks.CountAsync(t => t.CompletedAt == null && t.DueAt != null && t.DueAt < now, ct);
    }

    // Source-generated logging: no boxing, no string formatting unless the level is enabled (module 12).
    [LoggerMessage(Level = LogLevel.Information, Message = "Task {TaskId} created with priority {Priority}")]
    private partial void LogCreated(int taskId, TaskPriority priority);

    [LoggerMessage(Level = LogLevel.Information, Message = "Task {TaskId} completed")]
    private partial void LogCompleted(int taskId);
}
