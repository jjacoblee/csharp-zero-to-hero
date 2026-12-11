# Capstone · Task tracker API

A small but complete ASP.NET Core service that uses what the modules teach, in one place. Read it
after module 09, then keep coming back: each stage below extends it with a later module.

```bash
dotnet run --project capstone/src/TaskTracker.Api      # http://localhost:5080
dotnet test --project capstone/tests/TaskTracker.Api.Tests
```

```bash
curl -X POST localhost:5080/tasks -H "Content-Type: application/json" \
     -d '{"title":"Read module 07","priority":"High"}'
curl "localhost:5080/tasks?status=open&page=1&pageSize=10"
curl -X POST localhost:5080/tasks/1/complete
curl localhost:5080/health/ready
curl localhost:5080/openapi/v1.json        # Development only
```

## The shape of the service

```mermaid
flowchart LR
    C["Client<br/>(curl, browser, another service)"] --> MW["Middleware pipeline<br/>errors, logging"]
    MW --> EP["Features/Tasks/TaskEndpoints.cs<br/>routes, validation, status codes"]
    EP --> SV["Features/Tasks/TaskService.cs<br/>the use cases"]
    SV --> DM["Domain/TaskItem.cs<br/>business rules"]
    SV --> DB["Data/TaskDb.cs<br/>EF Core"]
    DB --> SQL[("SQLite")]
    BG["Infrastructure/OverdueScanner.cs<br/>background service"] --> SV
    BG --> MT
    SV --> MT["Infrastructure/TaskMetrics.cs<br/>counters"]
```

A request enters on the left and travels to the right; each box only knows the boxes it points
at. New to some of these words? The [glossary](../docs/GLOSSARY.md) explains them, and the table
below says which module teaches each part.

## Where things live, and which module explains them

| File | What to notice | Module |
| --- | --- | --- |
| `Program.cs` | composition root: services, then middleware, then endpoints | 07, 09 |
| `Infrastructure/ServiceCollectionExtensions.cs` | one `AddTaskTracker()` extension; lifetimes; `TryAdd` so tests can substitute | 07 |
| `Infrastructure/TaskTrackerOptions.cs` | options bound, validated, and checked at startup | 08 |
| `Features/Tasks/TaskEndpoints.cs` | route group, typed results, validation problems, paging | 09 |
| `Features/Tasks/TaskService.cs` | use cases; `TimeProvider` instead of `DateTime.UtcNow` | 11, 18 |
| `Domain/TaskItem.cs` | an entity that guards its own rules; `DomainRuleException` → 409 | 06, 18 |
| `Data/TaskDb.cs` | `DbContext`, model configuration, UTC conversion | 10 |
| `Infrastructure/TaskMetrics.cs` | counters with `IMeterFactory` | 12 |
| `Infrastructure/OverdueScanner.cs` | a `BackgroundService` creating a scope per run | 14 |
| `tests/.../TaskTrackerFactory.cs` | `WebApplicationFactory` with an in-memory SQLite database and a fake clock | 11 |
| `Dockerfile`, `docker-compose.yml` | multi-stage image, non-root, env-based config | 20 |

## Staged challenges

These are open-ended: there is no reference solution, the existing tests are your safety net, and
you write a new test first for each one. They are ordered to follow the modules.

1. **Tags** (after 10). Tasks get zero or more tags (many-to-many). `GET /tasks?tag=home`. Add a migration instead of `EnsureCreated`.
2. **Search and sorting** (after 03, 10). `?q=` on title, `?sort=dueDate|priority|-createdAt`. Check the generated SQL: no client-side evaluation, no N+1.
3. **Optimistic concurrency** (after 10). Return an `ETag`, require `If-Match` on `PUT`, answer `412` on a stale write.
4. **Notifications** (after 07). An `INotifier` with two implementations and a logging decorator; the overdue scanner notifies through every registered notifier. Fake it in tests.
5. **Outbound webhook** (after 13). On completion, POST to a configured URL through a typed `HttpClient` with a resilience pipeline. Test with a stub handler.
6. **Background queue** (after 14, 16). Move the webhook call off the request path with a bounded `Channel<T>` and a worker; no lost work on graceful shutdown.
7. **Observability** (after 12). Source-generated log messages, an `ActivitySource` span around each use case, a histogram for request duration by endpoint.
8. **Authentication and ownership** (after 19). JWT bearer auth; every task has an owner; users see only their own tasks (resource-based authorization); an admin policy sees all.
9. **Rate limiting and caching** (after 09, 19). `AddRateLimiter` per user; output caching for `GET /tasks/{id}` with invalidation on write.
10. **Slices** (after 18). Reorganise `Features/Tasks` into one slice per use case behind your own dispatcher with a validation behavior. Judge honestly whether it got better.
11. **Ship it** (after 20). Add the `StartupGate` readiness check and `/version`, build the image, and make CI publish it.

When all eleven are done you have built, tested, secured, observed and shipped a real service, and
can explain every decision in it. That is the job.
