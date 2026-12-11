# Solutions explained · 09 · ASP.NET Core: minimal APIs and middleware

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### MapTodos: the two GET endpoints

*Traced with  GET /todos/7  (exists)  and  GET /todos/99  (does not)*

![Line-by-line walkthrough of MapTodos: the two GET endpoints](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
public static IEndpointRouteBuilder MapTodos(this IEndpointRouteBuilder app)
{
    var todos = app.MapGroup("/todos");

    todos.MapGet("/", (ITodoStore store) => store.All());

    todos.MapGet("/{id:int}", Results<Ok<Todo>, NotFound> (int id, ITodoStore store) =>
        store.Find(id) is { } todo ? TypedResults.Ok(todo) : TypedResults.NotFound());
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | A route group is a shared prefix. Everything mapped on 'todos' starts with /todos. | `prefix = "/todos"` |
| 5 | GET /todos. The parameter ITodoStore is filled in by the DI container. The returned list becomes JSON, status 200. | `200 OK`<br>`[ {id:7, title:"Milk"} ]` |
| 7 | The route has a hole named id. ':int' means: only match when it is a whole number. | `GET /todos/7    id = 7`<br>`GET /todos/abc  no match, 404` |
| 7 | The return type lists EVERY possible answer. The compiler then checks the code returns only those. | `possible: 200 with a Todo, or 404` |
| 8 | 'is { } todo' means: if the result is not null, call it todo. | `Find(7)  = Todo 7   -> 200 OK`<br>`Find(99) = null     -> 404 Not Found` |

**Why it is written this way**

- `TypedResults` plus a `Results<...>` return type make the possible status codes part of the method's signature. They show up in the generated OpenAPI document without extra attributes, and a forgotten case is a compile error.
- The route constraint `{id:int}` rejects `/todos/abc` before your code runs.
- Handlers take their dependencies as parameters. There is no controller class and no constructor.

### MapTodos: POST and DELETE

*Traced with  POST /todos  { "title": "  Milk " }*

![Line-by-line walkthrough of MapTodos: POST and DELETE](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
    todos.MapPost("/", Results<Created<Todo>, ValidationProblem> (CreateTodo body,
        ITodoStore store) =>
    {
        if (string.IsNullOrWhiteSpace(body.Title))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["title"] = ["Title is required."],
            });
        }

        var todo = store.Add(body.Title.Trim());
        return TypedResults.Created($"/todos/{todo.Id}", todo);
    });

    todos.MapDelete("/{id:int}", Results<NoContent, NotFound> (int id, ITodoStore store) =>
        store.Remove(id) ? TypedResults.NoContent() : TypedResults.NotFound());

    return app;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The parameter CreateTodo is read from the JSON body automatically, because it is a complex type. | `body.Title = "  Milk "` |
| 4 | Validate first. An empty or missing title... | `title empty?  no` |
| 1 | ...would return 400 with a standard 'problem details' body that names the field. | `(if empty) 400`<br>`{ errors: { title: ["Title is required."] } }` |
| 12 | Otherwise store it, trimmed. The store assigns the id. | `todo = Todo(1, "Milk", false)` |
| 13 | 201 Created, with a Location header that says where the new item lives. | `201 Created`<br>`Location: /todos/1` |
| 16 | DELETE: Remove returns true or false, which maps directly to 204 or 404. | `DELETE /todos/1   -> 204 No Content`<br>`DELETE /todos/99  -> 404 Not Found` |
| 19 | Return the builder so that Program.cs can chain app.MapTodos().MapAdmin(). |  |

**Why it is written this way**

- 201 with a `Location` header is the HTTP convention for "created"; clients and tools rely on it.
- `ValidationProblem` produces the RFC 9457 problem-details shape that every .NET client and most front ends already understand.
- A duplicate title makes `store.Add` throw. The endpoint does not catch it: exercise 4 turns that exception into a 409 in one central place.

## Exercise 2

### RequestIdMiddleware

*Traced with a request that has no X-Request-Id header*

![Line-by-line walkthrough of RequestIdMiddleware](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public sealed class RequestIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Request-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = context.Request.Headers[HeaderName].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(requestId)) requestId = Guid.NewGuid().ToString("N");

        context.Items["RequestId"] = requestId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = requestId;
            return Task.CompletedTask;
        });

        await next(context);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | Middleware receives 'next': the rest of the pipeline, as a function it may call. | `next = everything after me` |
| 7 | On the way IN: read the header the caller may have sent. | `requestId = null` |
| 8 | None was sent, so create one. | `requestId = "9f1c2e..."` |
| 10 | Store it where later middleware and endpoints of THIS request can find it. | `Items["RequestId"] = "9f1c2e..."` |
| 11 | Register a callback that runs just before the response headers are sent. | `callback registered (not run yet)` |
| 17 | Hand over to the rest of the pipeline and wait for it. | `endpoint runs ...` |
| 13 | As the response starts, the callback adds the header. The caller gets the id back. | `X-Request-Id: 9f1c2e...` |

**Why it is written this way**

- Headers cannot be changed once the body has started to be sent. Setting the header *after* `await next(context)` would be too late for any endpoint that writes a body. `OnStarting` runs at the last safe moment.
- Accepting an incoming id lets one id follow a request across several services, which is how logs get correlated (module 15).
- Constructor parameters of class-based middleware are created once (singleton). Per-request services belong in the `InvokeAsync` parameter list.

## Exercise 3

### ApiKeyFilter

*Traced with configured key "s3cret" and header  X-Api-Key: wrong*

![Line-by-line walkthrough of ApiKeyFilter](../media/sol3a.gif)

<sub>[Open as a video](../media/sol3a.mp4) to pause on any step.</sub>

```csharp
public sealed class ApiKeyFilter(IConfiguration configuration) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var expected = configuration["Admin:ApiKey"];
        var provided = context.HttpContext.Request.Headers["X-Api-Key"].FirstOrDefault();

        if (string.IsNullOrEmpty(expected) || provided != expected)
        {
            return TypedResults.Unauthorized();
        }

        return await next(context);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | An endpoint filter wraps ONE endpoint (or group), not the whole application. |  |
| 6 | The expected key comes from configuration, never from source code. | `expected = "s3cret"` |
| 7 | The key the caller presented. | `provided = "wrong"` |
| 9 | Two ways to fail: no key is configured at all, or the keys differ. | `expected empty?  no`<br>`provided != expected?  yes` |
| 11 | Return 401 WITHOUT calling next. The endpoint never runs. | `401 Unauthorized` |
| 14 | With the right key, next runs the endpoint and its result passes back through. | `(right key) 200 { count: 3 }` |

**Why it is written this way**

- Checking `IsNullOrEmpty(expected)` first closes a classic hole: if the setting is missing and the caller sends no header, both are null and `null != null` is false, so the request would be let in.
- A filter is the right size for a rule that applies to some endpoints. Middleware is for rules that apply to every request.

### MapAdmin

*Attach the filter to a whole group*

![Line-by-line walkthrough of MapAdmin](../media/sol3b.gif)

<sub>[Open as a video](../media/sol3b.mp4) to pause on any step.</sub>

```csharp
public static IEndpointRouteBuilder MapAdmin(this IEndpointRouteBuilder app)
{
    var admin = app.MapGroup("/admin").AddEndpointFilter<ApiKeyFilter>();
    admin.MapGet("/stats", (ITodoStore store) => new Stats(store.All().Count));
    return app;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Every endpoint in the /admin group now passes through ApiKeyFilter first. | `/admin/*  ->  ApiKeyFilter  ->  endpoint` |
| 4 | The endpoint itself stays trivial: it has no idea a key check exists. | `GET /admin/stats`<br>`200 { count: 3 }` |
| 5 | Return the builder for chaining. |  |

**Why it is written this way**

- Putting the filter on the group means a new admin endpoint is protected automatically. Protection that must be remembered per endpoint gets forgotten.
- Returning a record (`Stats`) rather than an anonymous object gives the response a named, documented shape.

## Exercise 4

### DuplicateTitleHandler

*Traced with a DuplicateTitleException thrown by POST /todos*

![Line-by-line walkthrough of DuplicateTitleHandler](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public sealed class DuplicateTitleHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DuplicateTitleException) return false;

        await Results.Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Duplicate title",
            detail: exception.Message).ExecuteAsync(httpContext);
        return true;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | Handlers are asked, one after another, whether they can deal with an exception that escaped an endpoint. | `exception = DuplicateTitleException` |
| 6 | Not mine? Return false and the next handler (or the default 500) takes over. | `is it mine?  yes` |
| 8 | Build a problem-details response: status 409 and the exception's message as detail. | `409 Conflict`<br>`title: Duplicate title` |
| 11 | Write that response to the HTTP context. | `response written` |
| 12 | true means: handled, stop looking. | `handled` |

**Why it is written this way**

- The endpoint code stays free of `try/catch`. The rule "a duplicate is a 409" exists exactly once.
- Returning `false` for other exceptions keeps the default behaviour for genuine bugs: a 500 without leaking details.
- Exceptions for *expected* outcomes are slow and easy to miss; a result type is often better (module 16). This exercise shows the mapping mechanism for the cases where an exception does fit.

## Exercise 5

### TodoApp: composing the application

*What Program.cs does, in order*

![Line-by-line walkthrough of TodoApp: composing the application](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public static class TodoApp
{
    public static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<ITodoStore, InMemoryTodoStore>();
        services.AddProblemDetails();
        services.AddExceptionHandler<DuplicateTitleHandler>();
    }

    public static void Configure(WebApplication app)
    {
        app.UseMiddleware<RequestIdMiddleware>();
        app.UseExceptionHandler();
        app.MapTodos();
        app.MapAdmin();
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | Part 1, services. One store for the whole app (it holds the data in memory). | `ITodoStore -> InMemoryTodoStore  singleton` |
| 6 | Switch on the standard error body format. | `errors are problem-details JSON` |
| 7 | Register the handler from exercise 4. | `handlers: [DuplicateTitleHandler]` |
| 12 | Part 2, the pipeline. ORDER MATTERS: the request id comes first so that even error responses carry it. | `pipeline: RequestId` |
| 13 | The exception handler wraps everything that comes after it. | `pipeline: RequestId > ExceptionHandler` |
| 14 | Finally the endpoints. | `pipeline: RequestId > ExceptionHandler > endpoints` |

**Why it is written this way**

- Services are *what exists*; the pipeline is *what happens to a request, in which order*. Keeping the two methods apart mirrors the two halves of every `Program.cs`.
- If `UseExceptionHandler` came before the request-id middleware, an error response would be produced outside it and would lack the id header.
- Extracting both halves into methods is what lets the tests start the real application in memory.
