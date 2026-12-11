using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace M09.MinimalApis.Exercises;

// ----- Given: the domain. Nothing to change here. ---------------------------------------------
public record Todo(int Id, string Title, bool Done);

public record CreateTodo(string? Title);

public record Stats(int Count);

public sealed class DuplicateTitleException(string title) : Exception($"A todo titled '{title}' already exists.");

public interface ITodoStore
{
    IReadOnlyList<Todo> All();
    Todo? Find(int id);
    Todo Add(string title);       // throws DuplicateTitleException
    bool Remove(int id);
}

public sealed class InMemoryTodoStore : ITodoStore
{
    private readonly Lock _gate = new();
    private readonly List<Todo> _todos = [];
    private int _nextId = 1;

    public IReadOnlyList<Todo> All() { lock (_gate) return [.. _todos]; }

    public Todo? Find(int id) { lock (_gate) return _todos.Find(t => t.Id == id); }

    public Todo Add(string title)
    {
        lock (_gate)
        {
            if (_todos.Exists(t => t.Title.Equals(title, StringComparison.OrdinalIgnoreCase)))
                throw new DuplicateTitleException(title);

            var todo = new Todo(_nextId++, title, Done: false);
            _todos.Add(todo);
            return todo;
        }
    }

    public bool Remove(int id) { lock (_gate) return _todos.RemoveAll(t => t.Id == id) > 0; }
}

public static class TodoEndpoints
{
    // EXERCISE 1: The CRUD endpoints, on a route group "/todos":
    //   GET    /todos           -> 200 with all todos
    //   GET    /todos/{id}      -> 200 with the todo, or 404        ({id} must be an int)
    //   POST   /todos           -> body CreateTodo. Blank/missing title -> 400 validation problem
    //                              with an error under the key "title". Otherwise add it (trimmed)
    //                              and return 201 with a Location header "/todos/{id}" and the todo.
    //   DELETE /todos/{id}      -> 204, or 404
    //   Hints: MapGroup, TypedResults.Ok/NotFound/Created/NoContent/ValidationProblem,
    //          and the return type Results<Ok<Todo>, NotFound>.
    public static IEndpointRouteBuilder MapTodos(this IEndpointRouteBuilder app)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 3b: GET /admin/stats -> 200 { "count": <number of todos> }, protected by ApiKeyFilter.
    //   Hint: app.MapGroup("/admin").AddEndpointFilter<ApiKeyFilter>()
    public static IEndpointRouteBuilder MapAdmin(this IEndpointRouteBuilder app)
    {
        throw new NotImplementedException("TODO");
    }
}

// EXERCISE 2: Class-based middleware. For every request:
//   - take the id from the incoming "X-Request-Id" header, or generate one (Guid "N" format) if absent
//   - store it in HttpContext.Items["RequestId"]
//   - make sure the RESPONSE carries the same "X-Request-Id" header, INCLUDING error responses
//     produced by the exception handler (which clears headers that were set earlier).
//     Hint: context.Response.OnStarting(...) runs just before headers are sent.
public sealed class RequestIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Request-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        await next(context); // TODO: this middleware does nothing yet
    }
}

// EXERCISE 3a: An endpoint filter. Compare the "X-Api-Key" request header with the configuration
//   value "Admin:ApiKey". Missing, wrong, or no key configured at all -> 401 (TypedResults.Unauthorized()).
//   Otherwise continue to the endpoint.
public sealed class ApiKeyFilter(IConfiguration configuration) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        throw new NotImplementedException("TODO");
    }
}

// EXERCISE 4: Map a domain exception to a proper HTTP response in ONE place.
//   For DuplicateTitleException: write a 409 problem-details response with
//   title "Duplicate title" and the exception message as detail, and return true.
//   For anything else: return false (the default handler will produce the 500).
//   Hint: await Results.Problem(...).ExecuteAsync(httpContext)
public sealed class DuplicateTitleHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        return false; // TODO
    }
}

// EXERCISE 5: Compose the application, like Program.cs would.
public static class TodoApp
{
    // Register: ITodoStore -> InMemoryTodoStore (singleton), problem details, DuplicateTitleHandler.
    public static void ConfigureServices(IServiceCollection services)
    {
        // TODO
    }

    // Build the pipeline. ORDER MATTERS: the request-id middleware first, then the exception
    // handler, then the endpoints (todos and admin).
    public static void Configure(WebApplication app)
    {
        // TODO
    }
}
