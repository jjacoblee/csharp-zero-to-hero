from lib import *


class S09E1a(Sol):
    title = "09 · Solution 1 · MapTodos: the two GET endpoints"
    goal = "Traced with  GET /todos/7  (exists)  and  GET /todos/99  (does not)"
    module, anchor = "09", "MapTodos("
    rows = (0, 7)
    steps = [
        ("MapGroup", "A route group is a shared prefix. Everything mapped on 'todos' starts with /todos.", 'prefix = "/todos"'),
        ('MapGet("/",', "GET /todos. The parameter ITodoStore is filled in by the DI container. The returned list becomes JSON, status 200.", "200 OK\n[ {id:7, title:\"Milk\"} ]"),
        ("{id:int}", "The route has a hole named id. ':int' means: only match when it is a whole number.", "GET /todos/7    id = 7\nGET /todos/abc  no match, 404"),
        ("Results<Ok<Todo>, NotFound>", "The return type lists EVERY possible answer. The compiler then checks the code returns only those.", "possible: 200 with a Todo, or 404"),
        ("store.Find(id) is { } todo", "'is { } todo' means: if the result is not null, call it todo.", "Find(7)  = Todo 7   -> 200 OK\nFind(99) = null     -> 404 Not Found"),
    ]
    why = [
        "`TypedResults` plus a `Results<...>` return type make the possible status codes part of the method's signature. They show up in the generated OpenAPI document without extra attributes, and a forgotten case is a compile error.",
        "The route constraint `{id:int}` rejects `/todos/abc` before your code runs.",
        "Handlers take their dependencies as parameters. There is no controller class and no constructor.",
    ]


class S09E1b(Sol):
    title = "09 · Solution 1 · MapTodos: POST and DELETE"
    goal = 'Traced with  POST /todos  { "title": "  Milk " }'
    module, anchor = "09", "MapTodos("
    rows = (9, 27)
    steps = [
        ("MapPost", "The parameter CreateTodo is read from the JSON body automatically, because it is a complex type.", 'body.Title = "  Milk "'),
        ("IsNullOrWhiteSpace", "Validate first. An empty or missing title...", "title empty?  no"),
        ("ValidationProblem", "...would return 400 with a standard 'problem details' body that names the field.", '(if empty) 400\n{ errors: { title: ["Title is required."] } }'),
        ("store.Add", "Otherwise store it, trimmed. The store assigns the id.", 'todo = Todo(1, "Milk", false)'),
        ("TypedResults.Created", "201 Created, with a Location header that says where the new item lives.", "201 Created\nLocation: /todos/1"),
        ("MapDelete", "DELETE: Remove returns true or false, which maps directly to 204 or 404.", "DELETE /todos/1   -> 204 No Content\nDELETE /todos/99  -> 404 Not Found"),
        ("return app", "Return the builder so that Program.cs can chain app.MapTodos().MapAdmin().", ""),
    ]
    why = [
        "201 with a `Location` header is the HTTP convention for \"created\"; clients and tools rely on it.",
        "`ValidationProblem` produces the RFC 9457 problem-details shape that every .NET client and most front ends already understand.",
        "A duplicate title makes `store.Add` throw. The endpoint does not catch it: exercise 4 turns that exception into a 409 in one central place.",
    ]


class S09E2(Sol):
    title = "09 · Solution 2 · RequestIdMiddleware"
    goal = "Traced with a request that has no X-Request-Id header"
    module, anchor = "09", "class RequestIdMiddleware("
    steps = [
        ("RequestDelegate next", "Middleware receives 'next': the rest of the pipeline, as a function it may call.", "next = everything after me"),
        ("Headers[HeaderName]", "On the way IN: read the header the caller may have sent.", "requestId = null"),
        ("Guid.NewGuid", "None was sent, so create one.", 'requestId = "9f1c2e..."'),
        ("context.Items", "Store it where later middleware and endpoints of THIS request can find it.", 'Items["RequestId"] = "9f1c2e..."'),
        ("OnStarting", "Register a callback that runs just before the response headers are sent.", "callback registered (not run yet)"),
        ("await next(context)", "Hand over to the rest of the pipeline and wait for it.", "endpoint runs ..."),
        ("Response.Headers[HeaderName]", "As the response starts, the callback adds the header. The caller gets the id back.", "X-Request-Id: 9f1c2e..."),
    ]
    why = [
        "Headers cannot be changed once the body has started to be sent. Setting the header *after* `await next(context)` would be too late for any endpoint that writes a body. `OnStarting` runs at the last safe moment.",
        "Accepting an incoming id lets one id follow a request across several services, which is how logs get correlated (module 15).",
        "Constructor parameters of class-based middleware are created once (singleton). Per-request services belong in the `InvokeAsync` parameter list.",
    ]


class S09E3a(Sol):
    title = "09 · Solution 3 · ApiKeyFilter"
    goal = 'Traced with configured key "s3cret" and header  X-Api-Key: wrong'
    module, anchor = "09", "class ApiKeyFilter("
    steps = [
        ("IEndpointFilter", "An endpoint filter wraps ONE endpoint (or group), not the whole application.", ""),
        ('configuration["Admin:ApiKey"]', "The expected key comes from configuration, never from source code.", 'expected = "s3cret"'),
        ('Headers["X-Api-Key"]', "The key the caller presented.", 'provided = "wrong"'),
        ("IsNullOrEmpty(expected)", "Two ways to fail: no key is configured at all, or the keys differ.", "expected empty?  no\nprovided != expected?  yes"),
        ("Unauthorized()", "Return 401 WITHOUT calling next. The endpoint never runs.", "401 Unauthorized"),
        ("await next(context)", "With the right key, next runs the endpoint and its result passes back through.", "(right key) 200 { count: 3 }"),
    ]
    why = [
        "Checking `IsNullOrEmpty(expected)` first closes a classic hole: if the setting is missing and the caller sends no header, both are null and `null != null` is false, so the request would be let in.",
        "A filter is the right size for a rule that applies to some endpoints. Middleware is for rules that apply to every request.",
    ]


class S09E3b(Sol):
    title = "09 · Solution 3 · MapAdmin"
    goal = "Attach the filter to a whole group"
    module, anchor = "09", "MapAdmin("
    steps = [
        ("AddEndpointFilter<ApiKeyFilter>", "Every endpoint in the /admin group now passes through ApiKeyFilter first.", "/admin/*  ->  ApiKeyFilter  ->  endpoint"),
        ('MapGet("/stats"', "The endpoint itself stays trivial: it has no idea a key check exists.", "GET /admin/stats\n200 { count: 3 }"),
        ("return app", "Return the builder for chaining.", ""),
    ]
    why = [
        "Putting the filter on the group means a new admin endpoint is protected automatically. Protection that must be remembered per endpoint gets forgotten.",
        "Returning a record (`Stats`) rather than an anonymous object gives the response a named, documented shape.",
    ]


class S09E4(Sol):
    title = "09 · Solution 4 · DuplicateTitleHandler"
    goal = "Traced with a DuplicateTitleException thrown by POST /todos"
    module, anchor = "09", "class DuplicateTitleHandler"
    steps = [
        ("IExceptionHandler", "Handlers are asked, one after another, whether they can deal with an exception that escaped an endpoint.", "exception = DuplicateTitleException"),
        ("is not DuplicateTitleException", "Not mine? Return false and the next handler (or the default 500) takes over.", "is it mine?  yes"),
        ("Results.Problem", "Build a problem-details response: status 409 and the exception's message as detail.", "409 Conflict\ntitle: Duplicate title"),
        ("ExecuteAsync", "Write that response to the HTTP context.", "response written"),
        ("return true", "true means: handled, stop looking.", "handled"),
    ]
    why = [
        "The endpoint code stays free of `try/catch`. The rule \"a duplicate is a 409\" exists exactly once.",
        "Returning `false` for other exceptions keeps the default behaviour for genuine bugs: a 500 without leaking details.",
        "Exceptions for *expected* outcomes are slow and easy to miss; a result type is often better (module 16). This exercise shows the mapping mechanism for the cases where an exception does fit.",
    ]


class S09E5(Sol):
    title = "09 · Solution 5 · TodoApp: composing the application"
    goal = "What Program.cs does, in order"
    module, anchor = "09", "class TodoApp"
    steps = [
        ("AddSingleton<ITodoStore", "Part 1, services. One store for the whole app (it holds the data in memory).", "ITodoStore -> InMemoryTodoStore  singleton"),
        ("AddProblemDetails", "Switch on the standard error body format.", "errors are problem-details JSON"),
        ("AddExceptionHandler", "Register the handler from exercise 4.", "handlers: [DuplicateTitleHandler]"),
        ("UseMiddleware<RequestIdMiddleware>", "Part 2, the pipeline. ORDER MATTERS: the request id comes first so that even error responses carry it.", "pipeline: RequestId"),
        ("UseExceptionHandler", "The exception handler wraps everything that comes after it.", "pipeline: RequestId > ExceptionHandler"),
        ("MapTodos", "Finally the endpoints.", "pipeline: RequestId > ExceptionHandler > endpoints"),
    ]
    why = [
        "Services are *what exists*; the pipeline is *what happens to a request, in which order*. Keeping the two methods apart mirrors the two halves of every `Program.cs`.",
        "If `UseExceptionHandler` came before the request-id middleware, an error response would be produced outside it and would lack the id header.",
        "Extracting both halves into methods is what lets the tests start the real application in memory.",
    ]
