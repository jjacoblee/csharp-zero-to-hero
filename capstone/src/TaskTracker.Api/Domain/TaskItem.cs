namespace TaskTracker.Api.Domain;

public enum TaskPriority
{
    Low,
    Normal,
    High,
}

/// <summary>Thrown when a business rule is broken. Mapped to HTTP 409 in one place.</summary>
public sealed class DomainRuleException(string message) : Exception(message);

/// <summary>
/// The aggregate. State changes only through methods, so the rules cannot be bypassed:
/// setters are private and EF Core is perfectly happy with that.
/// </summary>
public sealed class TaskItem
{
    private TaskItem() { }   // for EF Core materialization

    public TaskItem(string title, DateTime createdAt, string? notes = null, DateTime? dueAt = null, TaskPriority priority = TaskPriority.Normal)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        Title = title.Trim();
        Notes = notes;
        DueAt = dueAt;
        Priority = priority;
        CreatedAt = createdAt;
    }

    public int Id { get; private set; }
    public string Title { get; private set; } = "";
    public string? Notes { get; private set; }
    public TaskPriority Priority { get; private set; }
    public DateTime? DueAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    public bool IsCompleted => CompletedAt is not null;

    public bool IsOverdue(DateTime now) => !IsCompleted && DueAt < now;

    public void Update(string title, string? notes, DateTime? dueAt, TaskPriority priority)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        Title = title.Trim();
        Notes = notes;
        DueAt = dueAt;
        Priority = priority;
    }

    public void Complete(DateTime now)
    {
        if (IsCompleted) throw new DomainRuleException("Task is already completed.");
        CompletedAt = now;
    }

    public void Reopen()
    {
        if (!IsCompleted) throw new DomainRuleException("Task is not completed.");
        CompletedAt = null;
    }
}
