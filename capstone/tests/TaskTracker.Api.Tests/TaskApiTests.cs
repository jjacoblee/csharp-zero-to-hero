using System.Diagnostics.Metrics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Hosting;
using TaskTracker.Api.Domain;
using TaskTracker.Api.Features.Tasks;
using TaskTracker.Api.Infrastructure;

namespace TaskTracker.Api.Tests;

public sealed class TaskApiTests : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly TaskTrackerFactory _factory = new();
    private readonly HttpClient _client;

    public TaskApiTests() => _client = _factory.CreateClient();

    public void Dispose() => _factory.Dispose();

    private async Task<TaskResponse> CreateAsync(string title, DateTime? dueAt = null, TaskPriority priority = TaskPriority.Normal)
    {
        var response = await _client.PostAsJsonAsync("/tasks", new CreateTaskRequest(title, DueAt: dueAt, Priority: priority), Json);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private async Task<PagedResponse<TaskResponse>> ListAsync(string query = "") =>
        (await _client.GetFromJsonAsync<PagedResponse<TaskResponse>>($"/tasks{query}", Json))!;

    [Fact]
    public async Task Create_then_get()
    {
        var response = await _client.PostAsJsonAsync("/tasks", new CreateTaskRequest("  Write tests  ", "soon", Priority: TaskPriority.High), Json);
        var created = await response.Content.ReadFromJsonAsync<TaskResponse>(Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/tasks/{created!.Id}", response.Headers.Location?.ToString());
        Assert.Equal(("Write tests", "soon", TaskPriority.High), (created.Title, created.Notes, created.Priority));
        Assert.Equal(_factory.Clock.GetUtcNow().UtcDateTime, created.CreatedAt);
        Assert.Equal(created, await _client.GetFromJsonAsync<TaskResponse>($"/tasks/{created.Id}", Json));
    }

    [Fact]
    public async Task Enums_travel_as_strings()
    {
        await CreateAsync("urgent", priority: TaskPriority.High);

        Assert.Contains("\"priority\":\"High\"", await _client.GetStringAsync("/tasks"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Create_requires_a_title(string? title)
    {
        var response = await _client.PostAsJsonAsync("/tasks", new CreateTaskRequest(title), Json);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("title", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Create_enforces_the_configured_title_length()
    {
        var response = await _client.PostAsJsonAsync("/tasks", new CreateTaskRequest(new string('x', 121)), Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_replaces_the_editable_fields()
    {
        var task = await CreateAsync("old");
        var due = new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc);

        var response = await _client.PutAsJsonAsync($"/tasks/{task.Id}", new UpdateTaskRequest("new", "notes", due, TaskPriority.Low), Json);
        var updated = await response.Content.ReadFromJsonAsync<TaskResponse>(Json);

        Assert.Equal(("new", "notes", due, TaskPriority.Low), (updated!.Title, updated.Notes, updated.DueAt, updated.Priority));
        Assert.Equal(DateTimeKind.Utc, updated.DueAt!.Value.Kind);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PutAsJsonAsync("/tasks/999", new UpdateTaskRequest("x", null, null, TaskPriority.Low), Json)).StatusCode);
    }

    [Fact]
    public async Task Complete_stamps_the_time_and_cannot_be_repeated()
    {
        var task = await CreateAsync("ship it");
        _factory.Clock.Advance(TimeSpan.FromHours(3));

        var first = await _client.PostAsync($"/tasks/{task.Id}/complete", null);
        var second = await _client.PostAsync($"/tasks/{task.Id}/complete", null);

        var completed = await first.Content.ReadFromJsonAsync<TaskResponse>(Json);
        Assert.Equal(task.CreatedAt.AddHours(3), completed!.CompletedAt);

        var problem = await second.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("Task is already completed.", problem!.Detail);
    }

    [Fact]
    public async Task Reopen_clears_completion()
    {
        var task = await CreateAsync("oops");
        await _client.PostAsync($"/tasks/{task.Id}/complete", null);

        var reopened = await (await _client.PostAsync($"/tasks/{task.Id}/reopen", null)).Content.ReadFromJsonAsync<TaskResponse>(Json);

        Assert.Null(reopened!.CompletedAt);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.PostAsync($"/tasks/{task.Id}/reopen", null)).StatusCode);
    }

    [Fact]
    public async Task Status_filters_follow_the_clock()
    {
        var now = _factory.Clock.GetUtcNow().UtcDateTime;
        var soon = await CreateAsync("due in an hour", dueAt: now.AddHours(1));
        var later = await CreateAsync("due tomorrow", dueAt: now.AddDays(1));
        var done = await CreateAsync("already done", dueAt: now.AddHours(1));
        await _client.PostAsync($"/tasks/{done.Id}/complete", null);

        Assert.Empty((await ListAsync("?status=overdue")).Items);

        _factory.Clock.Advance(TimeSpan.FromHours(2));   // no Thread.Sleep: we own time

        var overdue = await ListAsync("?status=Overdue");
        Assert.Equal([soon.Id], overdue.Items.Select(t => t.Id));
        Assert.True(overdue.Items[0].IsOverdue);
        Assert.Equal([soon.Id, later.Id], (await ListAsync("?status=open")).Items.Select(t => t.Id));
        Assert.Equal([done.Id], (await ListAsync("?status=done")).Items.Select(t => t.Id));
        Assert.Equal(3, (await ListAsync()).Total);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.GetAsync("/tasks?status=bogus")).StatusCode);
    }

    [Fact]
    public async Task Listing_is_paged()
    {
        for (var i = 1; i <= 5; i++) await CreateAsync($"task {i}");

        var page2 = await ListAsync("?page=2&pageSize=2");

        Assert.Equal((2, 2, 5), (page2.Page, page2.PageSize, page2.Total));
        Assert.Equal(["task 3", "task 4"], page2.Items.Select(t => t.Title));
        Assert.Equal(100, (await ListAsync("?pageSize=5000")).PageSize);   // clamped
    }

    [Fact]
    public async Task Delete_removes_the_task()
    {
        var task = await CreateAsync("temporary");

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"/tasks/{task.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/tasks/{task.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"/tasks/{task.Id}")).StatusCode);
    }

    [Fact]
    public async Task Health_endpoints_respond()
    {
        Assert.Equal("Healthy", await _client.GetStringAsync("/health/live"));
        Assert.Equal("Healthy", await _client.GetStringAsync("/health/ready"));
    }

    [Fact]
    public async Task Each_factory_has_its_own_database()
    {
        await CreateAsync("only here");
        using var other = new TaskTrackerFactory();

        var elsewhere = await other.CreateClient().GetFromJsonAsync<PagedResponse<TaskResponse>>("/tasks", Json);

        Assert.Equal(0, elsewhere!.Total);
    }

    [Fact]
    public async Task The_overdue_scanner_publishes_a_gauge()
    {
        var now = _factory.Clock.GetUtcNow().UtcDateTime;
        await CreateAsync("late one", dueAt: now.AddMinutes(-5));
        await CreateAsync("late two", dueAt: now.AddMinutes(-1));
        await CreateAsync("on time", dueAt: now.AddDays(1));

        var scanner = _factory.Services.GetServices<IHostedService>().OfType<OverdueScanner>().Single();
        using var gauge = new MetricCollector<int>(
            _factory.Services.GetRequiredService<IMeterFactory>(), TaskMetrics.MeterName, "tasktracker.tasks.overdue");

        await scanner.ScanOnceAsync(CancellationToken.None);
        gauge.RecordObservableInstruments();

        Assert.Equal(2, gauge.LastMeasurement!.Value);
    }
}
