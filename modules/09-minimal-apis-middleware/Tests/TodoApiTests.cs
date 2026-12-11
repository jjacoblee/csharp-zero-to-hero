using System.Net;
using System.Net.Http.Json;
using M09.MinimalApis.Support;
using Microsoft.AspNetCore.Mvc;

namespace M09.MinimalApis.Tests;

public class TodoApiTests
{
    private static Task<TestApp> StartAsync(string? apiKey = "s3cret") =>
        TestApp.StartAsync(TodoApp.Configure, TodoApp.ConfigureServices, new() { ["Admin:ApiKey"] = apiKey });

    [Fact]
    public async Task Ex1_Starts_empty()
    {
        await using var app = await StartAsync();

        Assert.Empty((await app.Client.GetFromJsonAsync<Todo[]>("/todos"))!);
    }

    [Fact]
    public async Task Ex1_Post_creates_and_Get_reads_back()
    {
        await using var app = await StartAsync();

        var response = await app.Client.PostAsJsonAsync("/todos", new CreateTodo("  buy milk  "));
        var created = await response.Content.ReadFromJsonAsync<Todo>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(new Todo(1, "buy milk", false), created);
        Assert.Equal("/todos/1", response.Headers.Location?.ToString());
        Assert.Equal(created, await app.Client.GetFromJsonAsync<Todo>("/todos/1"));
        Assert.Single((await app.Client.GetFromJsonAsync<Todo[]>("/todos"))!);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"title": null}""")]
    [InlineData("""{"title": "   "}""")]
    public async Task Ex1_Post_rejects_a_blank_title_with_a_validation_problem(string json)
    {
        await using var app = await StartAsync();

        var response = await app.Client.PostAsync("/todos", new StringContent(json, System.Text.Encoding.UTF8, "application/json"));
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("title", problem!.Errors.Keys);
        Assert.Empty((await app.Client.GetFromJsonAsync<Todo[]>("/todos"))!);
    }

    [Fact]
    public async Task Ex1_Unknown_ids_are_404()
    {
        await using var app = await StartAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync("/todos/99")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.DeleteAsync("/todos/99")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync("/todos/not-a-number")).StatusCode);
    }

    [Fact]
    public async Task Ex1_Delete_removes()
    {
        await using var app = await StartAsync();
        await app.Client.PostAsJsonAsync("/todos", new CreateTodo("temp"));

        Assert.Equal(HttpStatusCode.NoContent, (await app.Client.DeleteAsync("/todos/1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync("/todos/1")).StatusCode);
    }

    [Fact]
    public async Task Ex2_Every_response_gets_a_request_id()
    {
        await using var app = await StartAsync();

        var response = await app.Client.GetAsync("/todos");

        var id = Assert.Single(response.Headers.GetValues("X-Request-Id"));
        Assert.True(Guid.TryParseExact(id, "N", out _), $"'{id}' should be a Guid in N format.");
    }

    [Fact]
    public async Task Ex2_An_incoming_request_id_is_echoed()
    {
        await using var app = await StartAsync();
        var request = new HttpRequestMessage(HttpMethod.Get, "/todos") { Headers = { { "X-Request-Id", "trace-123" } } };

        var response = await app.Client.SendAsync(request);

        Assert.Equal("trace-123", response.Headers.GetValues("X-Request-Id").Single());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("wrong")]
    public async Task Ex3_Admin_requires_the_api_key(string? key)
    {
        await using var app = await StartAsync();
        var request = new HttpRequestMessage(HttpMethod.Get, "/admin/stats");
        if (key is not null) request.Headers.Add("X-Api-Key", key);

        Assert.Equal(HttpStatusCode.Unauthorized, (await app.Client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task Ex3_Admin_is_locked_when_no_key_is_configured()
    {
        await using var app = await StartAsync(apiKey: null);
        var request = new HttpRequestMessage(HttpMethod.Get, "/admin/stats") { Headers = { { "X-Api-Key", "" } } };

        Assert.Equal(HttpStatusCode.Unauthorized, (await app.Client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task Ex3_Admin_stats_with_the_right_key()
    {
        await using var app = await StartAsync();
        await app.Client.PostAsJsonAsync("/todos", new CreateTodo("one"));
        await app.Client.PostAsJsonAsync("/todos", new CreateTodo("two"));
        var request = new HttpRequestMessage(HttpMethod.Get, "/admin/stats") { Headers = { { "X-Api-Key", "s3cret" } } };

        var response = await app.Client.SendAsync(request);

        Assert.Equal(new Stats(2), await response.Content.ReadFromJsonAsync<Stats>());
    }

    [Fact]
    public async Task Ex4_Duplicate_titles_become_a_409_problem()
    {
        await using var app = await StartAsync();
        await app.Client.PostAsJsonAsync("/todos", new CreateTodo("same"));

        var response = await app.Client.PostAsJsonAsync("/todos", new CreateTodo("SAME"));
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("Duplicate title", problem!.Title);
        Assert.Contains("SAME", problem.Detail);
    }

    [Fact]
    public async Task Ex5_Error_responses_keep_the_request_id()
    {
        await using var app = await StartAsync();
        await app.Client.PostAsJsonAsync("/todos", new CreateTodo("same"));
        var request = new HttpRequestMessage(HttpMethod.Post, "/todos")
        {
            Headers = { { "X-Request-Id", "trace-409" } },
            Content = JsonContent.Create(new CreateTodo("same")),
        };

        var response = await app.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("trace-409", response.Headers.GetValues("X-Request-Id").Single());
    }
}
