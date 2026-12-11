using Microsoft.Extensions.DependencyInjection;

namespace M18.Architecture.Solutions;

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
        var pipelineType = typeof(Pipeline<,>).MakeGenericType(request.GetType(), typeof(TResponse));
        var pipeline = (IPipeline<TResponse>)ActivatorUtilities.CreateInstance(services, pipelineType);
        return pipeline.Run(request, ct);
    }

    private interface IPipeline<TResponse>
    {
        Task<TResponse> Run(IRequest<TResponse> request, CancellationToken ct);
    }

    private sealed class Pipeline<TRequest, TResponse>(
        IRequestHandler<TRequest, TResponse> handler,
        IEnumerable<IPipelineBehavior<TRequest, TResponse>> behaviors) : IPipeline<TResponse>
        where TRequest : IRequest<TResponse>
    {
        public Task<TResponse> Run(IRequest<TResponse> request, CancellationToken ct)
        {
            var typed = (TRequest)request;
            Func<Task<TResponse>> next = () => handler.Handle(typed, ct);

            // Wrap from the inside out, so the first registered behavior ends up outermost.
            foreach (var behavior in behaviors.Reverse())
            {
                var inner = next;
                next = () => behavior.Handle(typed, inner, ct);
            }

            return next();
        }
    }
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
        var errors = validators.SelectMany(v => v.Validate(request)).ToList();
        if (errors.Count > 0) throw new ValidationException(errors);

        return next();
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

public static class ArchitectureServiceExtensions
{
    // EXERCISE 5: The composition root. Register (all scoped, repository singleton):
    //   - IWorkItemRepository -> InMemoryWorkItemRepository (singleton)
    //   - Dispatcher
    //   - ValidationBehavior<,> as an open-generic IPipelineBehavior<,>
    //   - the CreateWorkItem handler and validator behind their interfaces
    public static IServiceCollection AddWorkItems(this IServiceCollection services)
    {
        services.AddSingleton<IWorkItemRepository, InMemoryWorkItemRepository>();
        services.AddScoped<Dispatcher>();
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddScoped<IRequestHandler<CreateWorkItem.Command, Guid>, CreateWorkItem.Handler>();
        services.AddScoped<IValidator<CreateWorkItem.Command>, CreateWorkItem.Validator>();
        return services;
    }
}
