using Microsoft.Extensions.DependencyInjection;

namespace M18.Architecture.Exercises;

// =============================================================================================
// PART 1 - DOMAIN
// =============================================================================================
public sealed class DomainException(string message) : Exception(message);

public abstract record DomainEvent;
public sealed record WorkItemAssigned(Guid WorkItemId, string Assignee) : DomainEvent;
public sealed record WorkItemCompleted(Guid WorkItemId, DateTimeOffset At) : DomainEvent;

// EXERCISE 1: An aggregate that protects its invariants and records what happened.
//   Constructor: title is required (blank -> DomainException) and stored trimmed.
//   AssignTo(assignee):
//     - blank assignee            -> DomainException
//     - item already completed    -> DomainException
//     - same assignee as current  -> nothing happens, no event
//     - otherwise set Assignee and record a WorkItemAssigned event
//   Complete(now):
//     - nobody assigned           -> DomainException ("unassigned work cannot be completed")
//     - already completed         -> DomainException
//     - otherwise set CompletedAt and record a WorkItemCompleted event
//   Events are exposed read-only, in order; ClearEvents empties them (called after dispatching).
public sealed class WorkItem
{
    private readonly List<DomainEvent> _events = [];

    public WorkItem(Guid id, string title)
    {
        Id = id;
        Title = title; // TODO: enforce the rules
    }

    public Guid Id { get; }
    public string Title { get; }
    public string? Assignee { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public bool IsCompleted => CompletedAt is not null;
    public IReadOnlyList<DomainEvent> Events => _events;

    public void AssignTo(string assignee)
    {
        throw new NotImplementedException("TODO");
    }

    public void Complete(DateTimeOffset now)
    {
        throw new NotImplementedException("TODO");
    }

    public void ClearEvents() => _events.Clear();
}

// A port: the application core says what it needs; infrastructure provides it.
public interface IWorkItemRepository
{
    void Add(WorkItem item);
    WorkItem? Find(Guid id);
    IReadOnlyCollection<WorkItem> All { get; }
}

public sealed class InMemoryWorkItemRepository : IWorkItemRepository
{
    private readonly Dictionary<Guid, WorkItem> _items = [];
    public void Add(WorkItem item) => _items.Add(item.Id, item);
    public WorkItem? Find(Guid id) => _items.GetValueOrDefault(id);
    public IReadOnlyCollection<WorkItem> All => _items.Values;
}

// =============================================================================================
// PART 2 - A MINIMAL MEDIATOR (what MediatR gives you, in ~40 lines)
// =============================================================================================
public interface IRequest<TResponse>;

public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken ct);
}

/// <summary>Middleware for requests: wraps the handler (and the behaviors registered after it).</summary>
public interface IPipelineBehavior<in TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, Func<Task<TResponse>> next, CancellationToken ct);
}

// EXERCISE 2: The dispatcher. Send(request) must:
//   - find the IRequestHandler<TRequest, TResponse> for the request's RUNTIME type in the container
//     (a missing handler -> InvalidOperationException, which GetRequiredService gives you)
//   - run every registered IPipelineBehavior<TRequest, TResponse> around it, in registration order
//     (first registered = outermost)
//   - return the handler's result
//   The catch: Send only knows IRequest<TResponse> at compile time, but must resolve services
//   closed over the concrete request type. The usual trick is a small generic helper class
//   Pipeline<TRequest, TResponse> created with typeof(Pipeline<,>).MakeGenericType(request.GetType(), typeof(TResponse))
//   and ActivatorUtilities.CreateInstance, called through a non-generic-in-TRequest interface.
public sealed class Dispatcher(IServiceProvider services)
{
    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
    {
        throw new NotImplementedException("TODO");
    }

    // TODO: private helper types
}

// =============================================================================================
// PART 3 - A CROSS-CUTTING BEHAVIOR
// =============================================================================================
public interface IValidator<in T>
{
    IEnumerable<string> Validate(T instance);
}

public sealed class ValidationException(IReadOnlyList<string> errors) : Exception("Validation failed: " + string.Join("; ", errors))
{
    public IReadOnlyList<string> Errors { get; } = errors;
}

// EXERCISE 3: Run every IValidator<TRequest> before the handler. If there is at least one error,
//   throw ValidationException with ALL errors and do NOT call next. Otherwise call next.
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public Task<TResponse> Handle(TRequest request, Func<Task<TResponse>> next, CancellationToken ct)
    {
        throw new NotImplementedException("TODO");
    }
}

// =============================================================================================
// PART 4 - A VERTICAL SLICE: everything for ONE use case lives together
// =============================================================================================
// EXERCISE 4: The "create work item" feature.
//   Validator: title is required -> error "Title is required."; longer than 100 chars -> "Title is too long."
//   Handler:   create a WorkItem with a new Guid; if the command has an assignee, assign it;
//              add it to the repository; return the id.
public static class CreateWorkItem
{
    public sealed record Command(string Title, string? Assignee = null) : IRequest<Guid>;

    public sealed class Validator : IValidator<Command>
    {
        public IEnumerable<string> Validate(Command command)
        {
            throw new NotImplementedException("TODO");
        }
    }

    public sealed class Handler(IWorkItemRepository repository) : IRequestHandler<Command, Guid>
    {
        public Task<Guid> Handle(Command request, CancellationToken ct)
        {
            throw new NotImplementedException("TODO");
        }
    }
}

public static class ArchitectureServiceExtensions
{
    // EXERCISE 5: The composition root. Register (all scoped, repository singleton):
    //   - IWorkItemRepository -> InMemoryWorkItemRepository (singleton)
    //   - Dispatcher
    //   - ValidationBehavior<,> as an open-generic IPipelineBehavior<,>
    //   - the CreateWorkItem handler and validator behind their interfaces
    public static IServiceCollection AddWorkItems(this IServiceCollection services)
    {
        throw new NotImplementedException("TODO");
    }
}
