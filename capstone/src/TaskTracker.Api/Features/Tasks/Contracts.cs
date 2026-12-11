using TaskTracker.Api.Domain;

namespace TaskTracker.Api.Features.Tasks;

// The wire contract. Deliberately separate from the entity: the API can stay stable while the
// model changes, and clients can never set fields they should not (over-posting).

public sealed record CreateTaskRequest(string? Title, string? Notes = null, DateTime? DueAt = null, TaskPriority Priority = TaskPriority.Normal);

public sealed record UpdateTaskRequest(string? Title, string? Notes, DateTime? DueAt, TaskPriority Priority);

public sealed record TaskResponse(
    int Id,
    string Title,
    string? Notes,
    TaskPriority Priority,
    DateTime? DueAt,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    bool IsOverdue)
{
    public static TaskResponse From(TaskItem task, DateTime now) => new(
        task.Id, task.Title, task.Notes, task.Priority, task.DueAt, task.CreatedAt, task.CompletedAt, task.IsOverdue(now));
}

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

public enum TaskStatusFilter
{
    All,
    Open,
    Done,
    Overdue,
}
