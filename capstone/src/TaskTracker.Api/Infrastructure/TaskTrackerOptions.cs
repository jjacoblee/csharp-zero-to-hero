using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Api.Infrastructure;

public sealed class TaskTrackerOptions
{
    public const string SectionName = "TaskTracker";

    [Range(1, 200)]
    public int MaxTitleLength { get; set; } = 120;

    [Range(1, 100)]
    public int DefaultPageSize { get; set; } = 20;

    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan OverdueScanInterval { get; set; } = TimeSpan.FromMinutes(1);
}
