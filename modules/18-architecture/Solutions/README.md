# Solutions explained · 18 · Architecture: domain models, the dependency rule and vertical slices

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### WorkItem: construction and state

*Traced with  new WorkItem(id, "  Fix login  ")*

![Line-by-line walkthrough of WorkItem: construction and state](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
public sealed class WorkItem
{
    private readonly List<DomainEvent> _events = [];

    public WorkItem(Guid id, string title)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("A work item needs a title.");
        Id = id;
        Title = title.Trim();
    }

    public Guid Id { get; }
    public string Title { get; }
    public string? Assignee { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public bool IsCompleted => CompletedAt is not null;
    public IReadOnlyList<DomainEvent> Events => _events;
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The aggregate keeps a private list of things that happened to it. | `_events = [ ]` |
| 7 | The constructor refuses to create an invalid object. A WorkItem without a title can never exist. | `"  Fix login  ": ok` |
| 9 | Normalise once, at the door. | `Title = "Fix login"` |
| 12 | Id and Title have no setter at all: fixed for life. |  |
| 14 | Assignee and CompletedAt can change, but ONLY from inside this class. | `Assignee = null`<br>`CompletedAt = null` |
| 16 | Derived values are computed, not stored, so they can never disagree with the data. | `IsCompleted = false` |
| 17 | Outsiders may read the events, not add to them. | `Events: read-only view` |

**Why it is written this way**

- If every property had a public setter, the rules ("completed work cannot be reassigned") would have to be re-checked by every caller, and one of them would forget. Here the object itself is the only place that can change its state.
- An object that is valid from construction onward removes whole families of null and "half-filled" bugs downstream.

### WorkItem: behaviour

*Traced with  AssignTo("ada")  then  Complete(now)*

![Line-by-line walkthrough of WorkItem: behaviour](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
public void AssignTo(string assignee)
{
    if (string.IsNullOrWhiteSpace(assignee)) throw new DomainException("An assignee is required.");
    if (IsCompleted) throw new DomainException("A completed work item cannot be reassigned.");
    if (assignee == Assignee) return;

    Assignee = assignee;
    _events.Add(new WorkItemAssigned(Id, assignee));
}

public void Complete(DateTimeOffset now)
{
    if (Assignee is null) throw new DomainException("Unassigned work cannot be completed.");
    if (IsCompleted) throw new DomainException("The work item is already completed.");

    CompletedAt = now;
    _events.Add(new WorkItemCompleted(Id, now));
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | AssignTo: first the rules. An empty assignee is refused... | `"ada": ok` |
| 4 | ...and so is changing a completed item. | `IsCompleted = false: ok` |
| 5 | Assigning the same person again is not an error; it simply does nothing (and records nothing). | `null != "ada": continue` |
| 7 | Only now does the state change... | `Assignee = "ada"` |
| 8 | ...and the fact is recorded as an event. | `_events = [WorkItemAssigned]` |
| 13 | Complete: unassigned work cannot be completed, and not twice. | `Assignee = "ada": ok` |
| 16 | 'now' is a parameter: the domain does not read the clock itself, so it stays easy to test. | `CompletedAt = 12:00` |
| 17 | Record the event. | `_events = [WorkItemAssigned,`<br>`           WorkItemCompleted]` |

**Why it is written this way**

- Methods are named after what the business does (`AssignTo`, `Complete`), not after fields (`SetAssignee`). The rules live with the verb.
- Domain events let other parts react (send an email, update a report) without the aggregate knowing about them.
- The domain class depends on nothing: no database, no HTTP, no clock. It is the most valuable and the most testable code in the system.

## Exercise 2

### Dispatcher.Send

*Traced with  Send(new CreateWorkItem.Command("Fix login"))*

![Line-by-line walkthrough of Dispatcher.Send](../media/sol2a.gif)

<sub>[Open as a video](../media/sol2a.mp4) to pause on any step.</sub>

```csharp
public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
{
    var pipelineType = typeof(Pipeline<,>).MakeGenericType(request.GetType(), typeof(TResponse));
    var pipeline = (IPipeline<TResponse>)ActivatorUtilities.CreateInstance(services, pipelineType);
    return pipeline.Run(request, ct);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The caller hands over a request object. The compiler knows only its RESPONSE type. | `TResponse = Guid`<br>`request type: known only at run time` |
| 3 | Build the closed generic type at run time from the request's real type. | `Pipeline<Command, Guid>` |
| 4 | Ask DI to construct it. Its constructor asks for the handler and all behaviors for exactly these types. | `handler = CreateWorkItem.Handler`<br>`behaviors = [Validation]` |
| 5 | Run it through a small non-generic-in-request interface, so no further reflection is needed. | `returns Task<Guid>` |

**Why it is written this way**

- The dispatcher decouples the sender from the handler: an endpoint sends a command and has no reference to the class that handles it.
- Reflection is used once, to bridge from "type known at run time" to strongly typed generic code. Everything after that line is ordinary, fast, type-checked C#.
- This is, in miniature, what libraries like MediatR do. Having built it, you can judge whether a project needs one.

### Pipeline.Run: wrapping the handler

*Traced with behaviors = [Logging, Validation]*

![Line-by-line walkthrough of Pipeline.Run: wrapping the handler](../media/sol2b.gif)

<sub>[Open as a video](../media/sol2b.mp4) to pause on any step.</sub>

```csharp
public Task<TResponse> Run(IRequest<TResponse> request, CancellationToken ct)
{
    var typed = (TRequest)request;
    Func<Task<TResponse>> next = () => handler.Handle(typed, ct);

    foreach (var behavior in behaviors.Reverse())
    {
        var inner = next;
        next = () => behavior.Handle(typed, inner, ct);
    }

    return next();
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Cast once to the real request type. | `typed = Command` |
| 4 | Start with the innermost step: 'call the handler'. It is only a function for now; nothing runs yet. | `next = handler` |
| 6 | Walk the behaviors BACKWARDS, so that the first registered ends up outermost. | `order: Validation, then Logging` |
| 8 | Keep the current chain in a fresh variable for the lambda to capture. | `inner = handler` |
| 9 | Wrap: the new 'next' calls the behavior, which may call inner. | `next = Validation( handler )` |
| 9 | Second round wraps again. | `next = Logging( Validation( handler ) )` |
| 12 | Finally call the outermost function. The request travels inward, the response back out. | `Logging > Validation > handler` |

**Why it is written this way**

- This is the middleware pattern from module 09, built by hand: each behavior receives "the rest" as a function and decides whether, and when, to call it.
- The local `inner` is essential. A lambda captures the *variable*, not its value; without a fresh variable per round, every lambda would call the final `next`, itself, forever.
- Cross-cutting concerns (validation, logging, transactions) are written once and apply to every request.

## Exercise 3

### ValidationBehavior

*Traced with a Command whose Title is ""*

![Line-by-line walkthrough of ValidationBehavior](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public Task<TResponse> Handle(TRequest request, Func<Task<TResponse>> next,
        CancellationToken ct)
    {
        var errors = validators.SelectMany(v => v.Validate(request)).ToList();
        if (errors.Count > 0) throw new ValidationException(errors);

        return next();
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | DI injects every validator registered for this request type. There may be none. | `validators = [CreateWorkItem.Validator]` |
| 8 | Run them all and flatten their messages into one list. | `errors = ["Title is required."]` |
| 9 | Any error: throw, and do NOT call next. The handler never sees invalid input. | `ValidationException (1 error)` |
| 11 | No errors: pass the request on unchanged. | `(valid) handler runs` |

**Why it is written this way**

- Handlers can assume their input is valid, so they contain only business logic.
- Because the behavior is an open generic, adding validation to a new feature means writing a validator class and registering it. No plumbing.
- An endpoint or exception handler turns `ValidationException` into a 400 response in one place (module 09).

## Exercise 4

### CreateWorkItem: one feature, one file

*Traced with  Command("Fix login", "ada")*

![Line-by-line walkthrough of CreateWorkItem: one feature, one file](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public static class CreateWorkItem
{
    public sealed record Command(string Title, string? Assignee = null) : IRequest<Guid>;

    public sealed class Validator : IValidator<Command>
    {
        public IEnumerable<string> Validate(Command command)
        {
            if (string.IsNullOrWhiteSpace(command.Title)) yield return "Title is required.";
            else if (command.Title.Length > 100) yield return "Title is too long.";
        }
    }

    public sealed class Handler(IWorkItemRepository repository) : IRequestHandler<Command, Guid>
    {
        public Task<Guid> Handle(Command request, CancellationToken ct)
        {
            var item = new WorkItem(Guid.NewGuid(), request.Title);
            if (request.Assignee is not null) item.AssignTo(request.Assignee);

            repository.Add(item);
            return Task.FromResult(item.Id);
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The request: plain data, plus the type of answer it expects (a Guid). | `Command("Fix login", "ada")` |
| 5 | The input rules for this feature. |  |
| 9 | Each broken rule yields a message. No broken rules, no messages. | `errors = [ ]` |
| 14 | The handler holds the actual use case. It gets what it needs injected. | `repository = InMemoryWorkItemRepository` |
| 18 | Create the aggregate. Its constructor enforces the domain rules again: the last line of defence. | `WorkItem(3f2a..., "Fix login")` |
| 19 | Optional step, through the aggregate's own method. | `Assignee = "ada"` |
| 21 | Store it. | `repository: 1 item` |
| 22 | Return the new id. | `returns 3f2a...` |

**Why it is written this way**

- Everything about the feature sits together: request, rules, behaviour. To change "create work item" you open one file. This is *vertical slice* organisation, as opposed to folders per technical layer.
- Input validation ("is the title too long for the form?") and domain invariants ("a work item has a title") overlap on purpose: the first gives friendly messages, the second can never be bypassed.

## Exercise 5

### AddWorkItems: the composition root

*The one place that knows every concrete class*

![Line-by-line walkthrough of AddWorkItems: the composition root](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public static IServiceCollection AddWorkItems(this IServiceCollection services)
{
    services.AddSingleton<IWorkItemRepository, InMemoryWorkItemRepository>();
    services.AddScoped<Dispatcher>();
    services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
    services.AddScoped<IRequestHandler<CreateWorkItem.Command, Guid>, CreateWorkItem.Handler>();
    services.AddScoped<IValidator<CreateWorkItem.Command>, CreateWorkItem.Validator>();
    return services;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The in-memory repository holds the data, so there must be exactly one. | `IWorkItemRepository  singleton` |
| 4 | The dispatcher. | `Dispatcher  scoped` |
| 5 | An open generic registration: the validation behavior applies to EVERY request type. | `IPipelineBehavior<,> -> ValidationBehavior<,>` |
| 6 | The handler for this feature, under its closed interface. | `IRequestHandler<Command, Guid> -> Handler` |
| 7 | And its validator. | `IValidator<Command> -> Validator` |
| 8 | With these five lines, dispatcher.Send(command) works end to end. | `Send > Validation > Handler > repository` |

**Why it is written this way**

- All other code depends on interfaces. Only this method names implementations, so swapping the repository for a database-backed one is a one-line change.
- Dependencies point inward: features know the domain; the domain knows nothing. The composition root, at the outer edge, ties it together.
- Real projects often scan the assembly for handlers and validators instead of listing them. Listing them by hand first shows what that scanning does.
