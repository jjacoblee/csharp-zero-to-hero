using System.Diagnostics.Metrics;
using TaskTracker.Api.Domain;

namespace TaskTracker.Api.Infrastructure;

/// <summary>
/// Custom metrics via System.Diagnostics.Metrics. Any OpenTelemetry exporter (or
/// <c>dotnet-counters monitor -n TaskTracker.Api --counters TaskTracker</c>) can read these.
/// </summary>
public sealed class TaskMetrics
{
    public const string MeterName = "TaskTracker";

    private readonly Counter<long> _created;
    private readonly Counter<long> _completed;
    private int _overdue;

    public TaskMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);
        _created = meter.CreateCounter<long>("tasktracker.tasks.created", description: "Tasks created");
        _completed = meter.CreateCounter<long>("tasktracker.tasks.completed", description: "Tasks completed");
        meter.CreateObservableGauge("tasktracker.tasks.overdue", () => Volatile.Read(ref _overdue), description: "Open tasks past their due date");
    }

    public void TaskCreated(TaskPriority priority) =>
        _created.Add(1, new KeyValuePair<string, object?>("priority", priority.ToString()));

    public void TaskCompleted() => _completed.Add(1);

    public void SetOverdue(int count) => Volatile.Write(ref _overdue, count);
}
