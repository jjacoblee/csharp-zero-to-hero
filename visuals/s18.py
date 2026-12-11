from lib import *


class S18E1a(Sol):
    title = "18 · Solution 1 · WorkItem: construction and state"
    goal = 'Traced with  new WorkItem(id, "  Fix login  ")'
    module, anchor = "18", "sealed class WorkItem"
    rows = (0, 16)
    steps = [
        ("List<DomainEvent> _events", "The aggregate keeps a private list of things that happened to it.", "_events = [ ]"),
        ("IsNullOrWhiteSpace(title)", "The constructor refuses to create an invalid object. A WorkItem without a title can never exist.", '"  Fix login  ": ok'),
        ("Title = title.Trim()", "Normalise once, at the door.", 'Title = "Fix login"'),
        ("public Guid Id { get; }", "Id and Title have no setter at all: fixed for life.", ""),
        ("private set", "Assignee and CompletedAt can change, but ONLY from inside this class.", "Assignee = null\nCompletedAt = null"),
        ("IsCompleted =>", "Derived values are computed, not stored, so they can never disagree with the data.", "IsCompleted = false"),
        ("IReadOnlyList<DomainEvent> Events", "Outsiders may read the events, not add to them.", "Events: read-only view"),
    ]
    why = [
        "If every property had a public setter, the rules (\"completed work cannot be reassigned\") would have to be re-checked by every caller, and one of them would forget. Here the object itself is the only place that can change its state.",
        "An object that is valid from construction onward removes whole families of null and \"half-filled\" bugs downstream.",
    ]


class S18E1b(Sol):
    title = "18 · Solution 1 · WorkItem: behaviour"
    goal = 'Traced with  AssignTo("ada")  then  Complete(now)'
    module, anchor = "18", "sealed class WorkItem"
    rows = (18, 35)
    steps = [
        ("IsNullOrWhiteSpace(assignee)", "AssignTo: first the rules. An empty assignee is refused...", '"ada": ok'),
        ("cannot be reassigned", "...and so is changing a completed item.", "IsCompleted = false: ok"),
        ("assignee == Assignee", "Assigning the same person again is not an error; it simply does nothing (and records nothing).", "null != \"ada\": continue"),
        ("Assignee = assignee", "Only now does the state change...", 'Assignee = "ada"'),
        ("new WorkItemAssigned", "...and the fact is recorded as an event.", "_events = [WorkItemAssigned]"),
        ("Assignee is null", "Complete: unassigned work cannot be completed, and not twice.", "Assignee = \"ada\": ok"),
        ("CompletedAt = now", "'now' is a parameter: the domain does not read the clock itself, so it stays easy to test.", "CompletedAt = 12:00"),
        ("new WorkItemCompleted", "Record the event.", "_events = [WorkItemAssigned,\n           WorkItemCompleted]"),
    ]
    why = [
        "Methods are named after what the business does (`AssignTo`, `Complete`), not after fields (`SetAssignee`). The rules live with the verb.",
        "Domain events let other parts react (send an email, update a report) without the aggregate knowing about them.",
        "The domain class depends on nothing: no database, no HTTP, no clock. It is the most valuable and the most testable code in the system.",
    ]


class S18E2a(Sol):
    title = "18 · Solution 2 · Dispatcher.Send"
    goal = "Traced with  Send(new CreateWorkItem.Command(\"Fix login\"))"
    module, anchor = "18", "Task<TResponse> Send<TResponse>("
    steps = [
        ("IRequest<TResponse> request", "The caller hands over a request object. The compiler knows only its RESPONSE type.", "TResponse = Guid\nrequest type: known only at run time"),
        ("MakeGenericType", "Build the closed generic type at run time from the request's real type.", "Pipeline<Command, Guid>"),
        ("ActivatorUtilities.CreateInstance", "Ask DI to construct it. Its constructor asks for the handler and all behaviors for exactly these types.", "handler = CreateWorkItem.Handler\nbehaviors = [Validation]"),
        ("pipeline.Run", "Run it through a small non-generic-in-request interface, so no further reflection is needed.", "returns Task<Guid>"),
    ]
    why = [
        "The dispatcher decouples the sender from the handler: an endpoint sends a command and has no reference to the class that handles it.",
        "Reflection is used once, to bridge from \"type known at run time\" to strongly typed generic code. Everything after that line is ordinary, fast, type-checked C#.",
        "This is, in miniature, what libraries like MediatR do. Having built it, you can judge whether a project needs one.",
    ]


class S18E2b(Sol):
    title = "18 · Solution 2 · Pipeline.Run: wrapping the handler"
    goal = "Traced with behaviors = [Logging, Validation]"
    module, anchor = "18", "public Task<TResponse> Run("
    steps = [
        ("(TRequest)request", "Cast once to the real request type.", "typed = Command"),
        ("handler.Handle(typed, ct)", "Start with the innermost step: 'call the handler'. It is only a function for now; nothing runs yet.", "next = handler"),
        ("behaviors.Reverse()", "Walk the behaviors BACKWARDS, so that the first registered ends up outermost.", "order: Validation, then Logging"),
        ("var inner = next", "Keep the current chain in a fresh variable for the lambda to capture.", "inner = handler"),
        ("behavior.Handle(typed, inner, ct)", "Wrap: the new 'next' calls the behavior, which may call inner.", "next = Validation( handler )"),
        ("behavior.Handle(typed, inner, ct)", "Second round wraps again.", "next = Logging( Validation( handler ) )"),
        ("return next()", "Finally call the outermost function. The request travels inward, the response back out.", "Logging > Validation > handler"),
    ]
    why = [
        "This is the middleware pattern from module 09, built by hand: each behavior receives \"the rest\" as a function and decides whether, and when, to call it.",
        "The local `inner` is essential. A lambda captures the *variable*, not its value; without a fresh variable per round, every lambda would call the final `next`, itself, forever.",
        "Cross-cutting concerns (validation, logging, transactions) are written once and apply to every request.",
    ]


class S18E3(Sol):
    title = "18 · Solution 3 · ValidationBehavior"
    goal = 'Traced with a Command whose Title is ""'
    module, anchor = "18", "class ValidationBehavior<TRequest, TResponse>("
    steps = [
        ("IEnumerable<IValidator<TRequest>>", "DI injects every validator registered for this request type. There may be none.", "validators = [CreateWorkItem.Validator]"),
        ("SelectMany", "Run them all and flatten their messages into one list.", 'errors = ["Title is required."]'),
        ("throw new ValidationException", "Any error: throw, and do NOT call next. The handler never sees invalid input.", "ValidationException (1 error)"),
        ("return next()", "No errors: pass the request on unchanged.", "(valid) handler runs"),
    ]
    why = [
        "Handlers can assume their input is valid, so they contain only business logic.",
        "Because the behavior is an open generic, adding validation to a new feature means writing a validator class and registering it. No plumbing.",
        "An endpoint or exception handler turns `ValidationException` into a 400 response in one place (module 09).",
    ]


class S18E4(Sol):
    title = "18 · Solution 4 · CreateWorkItem: one feature, one file"
    goal = 'Traced with  Command("Fix login", "ada")'
    module, anchor = "18", "static class CreateWorkItem"
    steps = [
        ("record Command", "The request: plain data, plus the type of answer it expects (a Guid).", 'Command("Fix login", "ada")'),
        ("class Validator", "The input rules for this feature.", ""),
        ("yield return \"Title is required.\"", "Each broken rule yields a message. No broken rules, no messages.", "errors = [ ]"),
        ("class Handler", "The handler holds the actual use case. It gets what it needs injected.", "repository = InMemoryWorkItemRepository"),
        ("new WorkItem", "Create the aggregate. Its constructor enforces the domain rules again: the last line of defence.", 'WorkItem(3f2a..., "Fix login")'),
        ("item.AssignTo", "Optional step, through the aggregate's own method.", 'Assignee = "ada"'),
        ("repository.Add", "Store it.", "repository: 1 item"),
        ("Task.FromResult", "Return the new id.", "returns 3f2a..."),
    ]
    why = [
        "Everything about the feature sits together: request, rules, behaviour. To change \"create work item\" you open one file. This is *vertical slice* organisation, as opposed to folders per technical layer.",
        "Input validation (\"is the title too long for the form?\") and domain invariants (\"a work item has a title\") overlap on purpose: the first gives friendly messages, the second can never be bypassed.",
    ]


class S18E5(Sol):
    title = "18 · Solution 5 · AddWorkItems: the composition root"
    goal = "The one place that knows every concrete class"
    module, anchor = "18", "AddWorkItems("
    steps = [
        ("AddSingleton<IWorkItemRepository", "The in-memory repository holds the data, so there must be exactly one.", "IWorkItemRepository  singleton"),
        ("AddScoped<Dispatcher>", "The dispatcher.", "Dispatcher  scoped"),
        ("typeof(IPipelineBehavior<,>)", "An open generic registration: the validation behavior applies to EVERY request type.", "IPipelineBehavior<,> -> ValidationBehavior<,>"),
        ("IRequestHandler<CreateWorkItem.Command, Guid>", "The handler for this feature, under its closed interface.", "IRequestHandler<Command, Guid> -> Handler"),
        ("IValidator<CreateWorkItem.Command>", "And its validator.", "IValidator<Command> -> Validator"),
        ("return services", "With these five lines, dispatcher.Send(command) works end to end.", "Send > Validation > Handler > repository"),
    ]
    why = [
        "All other code depends on interfaces. Only this method names implementations, so swapping the repository for a database-backed one is a one-line change.",
        "Dependencies point inward: features know the domain; the domain knows nothing. The composition root, at the outer edge, ties it together.",
        "Real projects often scan the assembly for handlers and validators instead of listing them. Listing them by hand first shows what that scanning does.",
    ]
