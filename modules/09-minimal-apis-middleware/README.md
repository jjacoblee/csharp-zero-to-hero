# 09 · ASP.NET Core: minimal APIs and middleware

**Level:** intermediate · **Time:** 3 hours · **Prerequisites:** 04, 07, 08

<!-- real-world:start -->
## Real-world example

**The situation.** The MES team wants `GET /lines/{id}/status` from your service. A week later,
quality wants three more endpoints, and maintenance wants two.

**What goes wrong.** Every endpoint repeats the API key check, the logging, the `try/catch` and its
own error format. One of them forgets the key check. Errors come back as an HTML page, or as `200
OK` with the word "error" in the body, and the MES team parses them by hand.

**The solved pattern.** **Write the shared work once, around every request.** The middleware
pipeline runs request ids, authentication, logging and error handling before and after each
endpoint, so each endpoint is a few lines of real logic. Errors use the standard "problem details"
format (RFC 9457), so every caller handles them the same way. Exercise 1 maps the endpoints, 2 is
middleware, 3 guards a group of endpoints, 4 turns an exception into a clean error, and 5 puts it
together.

**Interview version:** "What happens when you type a URL into a browser?"
**Job version:** add an endpoint in five lines, knowing that security, logging and errors are
already handled.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

A **web API** is a program that other programs talk to over HTTP, the same protocol your browser
uses. A client sends a **request**; the API sends back a **response**.

A request has four parts worth knowing:

- a **verb** saying what kind of action: `GET` (read), `POST` (create), `PUT` (replace), `DELETE`
- a **path** saying which thing: `/todos/7`
- **headers**: small labelled notes such as `Content-Type: application/json` or an API key
- an optional **body**: the data, usually JSON (text like `{"title": "Buy milk"}`)

A response has a **status code** (a three-digit summary), headers, and an optional body.

| Code | Means | Typical use |
| --- | --- | --- |
| `200 OK` | it worked, here is the data | a successful `GET` |
| `201 Created` | it worked and made something new | a successful `POST` |
| `204 No Content` | it worked, nothing to send back | a successful `DELETE` |
| `400 Bad Request` | your request is wrong | a missing or invalid field |
| `401 Unauthorized` | I do not know who you are | missing or wrong credentials |
| `404 Not Found` | that thing does not exist | unknown id |
| `409 Conflict` | it clashes with the current state | a duplicate |
| `500 Internal Server Error` | the server broke | an unhandled exception |

Rule of thumb: **4xx is the caller's fault, 5xx is the server's.**

ASP.NET Core is the .NET framework for building these. An **endpoint** is one verb + path wired to
a function: `app.MapGet("/todos/{id}", ...)`. Before a request reaches the endpoint it passes
through a chain of **middleware**, each of which can look at it, change it, or answer it early.
On the way back out, the response passes through the same chain in reverse.

```mermaid
sequenceDiagram
    participant C as Client
    participant M1 as Middleware 1 (request id)
    participant M2 as Middleware 2 (error handler)
    participant E as Endpoint
    C->>M1: GET /todos/7
    M1->>M2: next()
    M2->>E: next()
    E-->>M2: 200 OK + JSON
    M2-->>M1: (passes back out)
    M1-->>C: 200 OK + X-Request-Id header
```

```mermaid
flowchart LR
    R["Request"] --> RT{"routing:<br/>verb + path"}
    RT -- "GET /todos" --> A["list all"]
    RT -- "GET /todos/7" --> B["find one → 200 or 404"]
    RT -- "POST /todos" --> C["validate → 201 or 400"]
    RT -- "DELETE /todos/7" --> D["remove → 204 or 404"]
    RT -- "no match" --> N["404"]
```

The tests in this module start a real ASP.NET Core application **in memory** and send real HTTP
requests to it, so what you build is exactly what would run on a server.

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **HTTP** | the request/response protocol of the web |
| **endpoint** | one verb + path and the code that answers it |
| **route** | the path pattern, e.g. `/todos/{id:int}`. `{id:int}` captures a number from the URL |
| **route group** | several endpoints sharing a path prefix and settings |
| **JSON** | the text format for data: `{"id": 1, "title": "Buy milk", "done": false}` |
| **model binding** | ASP.NET Core filling your method's parameters from the route, query string, body and DI |
| **middleware** | a step every request passes through, before and after the endpoint |
| **pipeline** | the ordered chain of middleware |
| **endpoint filter** | like middleware, but attached to specific endpoints |
| **problem details** | the standard JSON shape for an error response (RFC 9457) |
| **`HttpContext`** | the object holding everything about the current request and response |
| **`TypedResults`** | helpers that build responses: `TypedResults.Ok(x)`, `.NotFound()`, `.Created(...)` |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> None of the ASP.NET Core APIs in this module exist on Framework. The equivalents: **Web API 2**
> (`ApiController`, attribute routing, `IHttpActionResult`) for HTTP APIs, **MVC 5** for pages,
> message handlers and filters instead of middleware and endpoint filters, and optionally
> OWIN/Katana for a middleware-style pipeline. The concepts carry over one to one: routing, model
> binding, validation, filters, status codes, problem responses. Hosting is IIS; see [module
> 22](../22-dotnet-framework/README.md).

## The short version, for experienced developers

If you know Express or Fastify, minimal APIs will feel familiar within minutes. The parts worth
slowing down for are the ones that have no Express equivalent: **parameter binding by signature**,
**typed results**, **endpoint filters**, and a pipeline where **order is behaviour**.

## Express / NestJS → ASP.NET Core

| Express / NestJS | ASP.NET Core |
| --- | --- |
| `const app = express()` | `var builder = WebApplication.CreateBuilder(args); var app = builder.Build();` |
| `app.get('/x/:id', (req, res) => ...)` | `app.MapGet("/x/{id}", (int id) => ...)` |
| `req.params`, `req.query`, `req.body`, `req.headers` | lambda parameters, bound by name and type |
| `res.status(201).json(x)` | `return TypedResults.Created(uri, x);` |
| `app.use((req, res, next) => ...)` | `app.Use(async (ctx, next) => { ...; await next(ctx); ... })` |
| `express.Router()` | `app.MapGroup("/prefix")` |
| NestJS guard / interceptor / pipe | endpoint filter (`IEndpointFilter`), authorization policies |
| NestJS exception filter | `IExceptionHandler` + `UseExceptionHandler()` |
| `class-validator` DTOs | `builder.Services.AddValidation()` (.NET 10) or manual checks → `ValidationProblem` |
| `@nestjs/swagger` | `builder.Services.AddOpenApi(); app.MapOpenApi();` |
| `app.listen(3000)` | `app.Run();` (Kestrel; URLs from config / `ASPNETCORE_URLS`) |

## The shape of `Program.cs`

```csharp
var builder = WebApplication.CreateBuilder(args);   // config + logging + DI container, pre-wired

builder.Services.AddProblemDetails();               // 1. register services
builder.Services.AddScoped<IOrders, Orders>();

var app = builder.Build();                          // container is now frozen

app.UseExceptionHandler();                          // 2. middleware, in order
app.UseAuthentication();
app.UseAuthorization();

app.MapGroup("/orders").MapOrders();                // 3. endpoints

app.Run();
```

## Binding rules (minimal APIs)

| Parameter | Comes from |
| --- | --- |
| name matches a route segment `{id}` | route |
| simple type (`int`, `string`, `Guid`, `DateOnly`, enum...) otherwise | query string |
| complex type | JSON body (one per endpoint) |
| a type registered in DI | the container |
| `HttpContext`, `HttpRequest`, `ClaimsPrincipal`, `CancellationToken` | the framework |
| `[FromHeader]`, `[FromQuery]`, `[FromRoute]`, `[FromBody]`, `[FromServices]`, `[AsParameters]` | wherever you say |

A value that cannot be converted, or a missing non-nullable parameter, is an automatic 400.

## Middleware vs endpoint filter

| | Middleware | Endpoint filter |
| --- | --- | --- |
| Runs for | every request (from where it is added) | one endpoint or group |
| Knows the endpoint? | only after `UseRouting` | yes |
| Sees bound arguments? | no | yes (`context.Arguments`) |
| Typical use | logging, auth, CORS, compression, exception handling | validation, API keys, per-endpoint concerns |

Typical middleware order: exception handler → HSTS/HTTPS redirect → static files → routing → CORS →
rate limiter → authentication → authorization → endpoints. Getting it wrong fails silently
(authorization before authentication = everyone is anonymous).

## Errors: problem details everywhere

`AddProblemDetails()` + `UseExceptionHandler()` gives every failure the RFC 9457 JSON shape and
keeps stack traces out of responses. Add `IExceptionHandler` implementations to translate your own
exception types (exercise 4). Expected failures should not be exceptions at all: return
`TypedResults.NotFound()` / `ValidationProblem(...)`.

A subtlety the exercises make you hit: when the exception handler runs it **clears the response**,
including headers set by earlier middleware. Headers that must survive are set in
`Response.OnStarting`.

## Run it

```bash
dotnet test --project modules/09-minimal-apis-middleware --filter-namespace "*.Examples"
dotnet test --project modules/09-minimal-apis-middleware --filter-namespace "*.Tests"
```

The tests boot the real pipeline on an in-memory server (`Support/TestApp.cs`). To poke at a
running API with curl, use the capstone: `dotnet run --project capstone/src/TaskTracker.Api`.

## Exercises, step by step

Open `Exercises/TodoApi.cs`. The todo store (`ITodoStore`) is given. You build the HTTP layer around it. Parameters of an endpoint function are filled in for you: an `int id` comes from the route, a record like `CreateTodo` from the JSON body, and an interface like `ITodoStore` from the DI container.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `MapTodos`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Create the four classic endpoints for a to-do list: list all, get one, create, delete. Each returns the right status code (the exercise comment has the full table).

**New ideas you will use**

- `var todos = app.MapGroup("/todos");` creates a group; `todos.MapGet("/", ...)` then answers `GET /todos`.
- `{id:int}` in a route only matches whole numbers, and binds to an `int id` parameter.
- `Results<Ok<Todo>, NotFound>` as the return type says "this endpoint returns one of these two", which documents the API and lets the compiler check you.
- `store.Find(id) is { } todo` means "is not null, and call it `todo`".

**A plan in plain words**

1. `GET /`: return `store.All()`.
2. `GET /{id:int}`: return `TypedResults.Ok(todo)` if found, otherwise `TypedResults.NotFound()`.
3. `POST /`: if the title is blank, return a validation problem with an error under the key `"title"`. Otherwise add the trimmed title and return `TypedResults.Created($"/todos/{todo.Id}", todo)`.
4. `DELETE /{id:int}`: `NoContent()` if something was removed, otherwise `NotFound()`.

<details>
<summary>Hint 1</summary>

`todos.MapGet("/{id:int}", Results<Ok<Todo>, NotFound> (int id, ITodoStore store) => store.Find(id) is { } todo ? TypedResults.Ok(todo) : TypedResults.NotFound());`

</details>

<details>
<summary>Hint 2</summary>

`return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["title"] = ["Title is required."] });`

</details>

**Common mistakes**

- Returning `200` with `null` for a missing todo. Clients cannot tell "not there" from "there, but empty". Use 404.
- Forgetting the `Location` header on create. `TypedResults.Created(uri, value)` sets it from the first argument.

**Check it:** `make test M=09 EX=1` &nbsp;·&nbsp; Windows: `.\course test 09 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `RequestIdMiddleware`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Give every request an id that appears in the response too, so that a user can quote it and you can find their request in the logs. Use the id the client sent in the `X-Request-Id` header if there is one; otherwise generate one.

**New ideas you will use**

- Class-based middleware has a constructor taking `RequestDelegate next` and a method `InvokeAsync(HttpContext context)`. Calling `await next(context)` runs the rest of the pipeline.
- `context.Items` is a per-request dictionary for passing data between middleware and endpoints.
- `context.Response.OnStarting(callback)` runs the callback just before the response headers are sent.

**A plan in plain words**

1. Read the header. If it is missing or blank, create a new id with `Guid.NewGuid().ToString("N")`.
2. Store it in `context.Items["RequestId"]`.
3. Register an `OnStarting` callback that sets the response header.
4. `await next(context);`

<details>
<summary>Hint 1</summary>

`var requestId = context.Request.Headers[HeaderName].FirstOrDefault();`

</details>

<details>
<summary>Hint 2</summary>

`context.Response.OnStarting(() => { context.Response.Headers[HeaderName] = requestId; return Task.CompletedTask; });`

</details>

**Common mistakes**

- Setting the response header directly before calling `next`. It works for normal responses, but when an endpoint throws, the exception handler clears the headers and yours is lost. The last test checks exactly that.
- Setting the header **after** `await next(context)`. By then the response has usually started and headers can no longer be changed.

**Check it:** `make test M=09 EX=2` &nbsp;·&nbsp; Windows: `.\course test 09 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · `ApiKeyFilter` and `MapAdmin`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

The `/admin` endpoints must only work for callers who send the right key in an `X-Api-Key` header. The expected key comes from configuration (`Admin:ApiKey`). Write the filter, and attach it to an admin route group with one endpoint, `GET /admin/stats`.

**New ideas you will use**

- An `IEndpointFilter` has `InvokeAsync(context, next)`. Return a result to stop, or `await next(context)` to continue to the endpoint.
- `group.AddEndpointFilter<T>()` applies a filter to every endpoint in the group.

**A plan in plain words**

1. Read the expected key from configuration and the provided key from the request header.
2. If no key is configured, or the two differ, return `TypedResults.Unauthorized()`.
3. Otherwise return `await next(context)`.
4. `MapAdmin`: create the `/admin` group with the filter, and map `GET /stats` returning `new Stats(store.All().Count)`.

<details>
<summary>Hint 1</summary>

`if (string.IsNullOrEmpty(expected) || provided != expected) return TypedResults.Unauthorized();`

</details>

**Common mistakes**

- Comparing only `provided != expected`. If the setting is missing, `expected` is `null`, and a request with no header also has `null`: they are equal and the door is wide open. Fail closed.

**Check it:** `make test M=09 EX=3` &nbsp;·&nbsp; Windows: `.\course test 09 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · `DuplicateTitleHandler`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

The store throws `DuplicateTitleException` when a title already exists. Without help, that becomes a `500` error, which blames the server for the caller's mistake. Convert it to a `409 Conflict` with a readable explanation, in one central place.

**New ideas you will use**

- `IExceptionHandler.TryHandleAsync` returns `true` if it wrote a response, or `false` to pass the exception to the next handler.
- `Results.Problem(statusCode:, title:, detail:)` builds a problem-details response. `.ExecuteAsync(httpContext)` writes it.

**A plan in plain words**

1. If the exception is not a `DuplicateTitleException`, return `false`.
2. Otherwise write a 409 problem with title `"Duplicate title"` and the exception's message as detail, and return `true`.

<details>
<summary>Hint 1</summary>

`await Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Duplicate title", detail: exception.Message).ExecuteAsync(httpContext);`

</details>

**Common mistakes**

- Returning `true` for everything. Real bugs would then be reported to clients as conflicts.

**Check it:** `make test M=09 EX=4` &nbsp;·&nbsp; Windows: `.\course test 09 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · `TodoApp`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Put it all together the way a real `Program.cs` does: register the services, then assemble the pipeline. The order of the pipeline lines decides the behaviour.

**New ideas you will use**

- `services.AddProblemDetails()` and `services.AddExceptionHandler<T>()` register error handling; `app.UseExceptionHandler()` puts it in the pipeline.
- Middleware added earlier wraps middleware added later.

**A plan in plain words**

1. `ConfigureServices`: the store as a singleton, problem details, and your exception handler.
2. `Configure`: request-id middleware first, then the exception handler, then the todo and admin endpoints.

<details>
<summary>Hint 1</summary>

`app.UseMiddleware<RequestIdMiddleware>(); app.UseExceptionHandler(); app.MapTodos(); app.MapAdmin();`

</details>

**Common mistakes**

- Putting `UseExceptionHandler()` first. The request-id middleware is then *inside* it, and... try it and see which test fails. Reading that failure teaches more than this sentence.

**Check it:** `make test M=09 EX=5` &nbsp;·&nbsp; Windows: `.\course test 09 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- Keep `Program.cs` thin: one `AddXxx` and one `MapXxx` extension per feature.
- Middleware classes are constructed **once**. Scoped services go in `InvokeAsync` parameters, not
  the constructor (captive dependency again).
- Minimal APIs vs controllers: same engine. Minimal APIs are faster, AOT-friendly and the default
  for new services; controllers still make sense for very large, convention-heavy APIs.
- Never return EF entities directly. Map to response records so the wire contract is deliberate.
- Accept a `CancellationToken` in every handler that does I/O and pass it on.
- Kestrel is production-grade and usually sits behind a reverse proxy; then you need
  `UseForwardedHeaders` for correct scheme and client IP.
