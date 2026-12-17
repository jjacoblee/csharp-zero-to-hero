# 18 · Architecture: domain models, the dependency rule and vertical slices

**Level:** expert · **Time:** 3 hours · **Prerequisites:** 05, 07, 11

<!-- real-world:start -->
## Real-world example

**The situation.** The batch release rules live in the click handler of a WinForms screen:
`btnRelease_Click` is 400 lines with SQL in the middle. Now the new web screen needs the same rules.

**What goes wrong.** You cannot test a rule without clicking a button. The web screen copies the
rules, and within a year the two screens release batches differently. A change for one breaks the
other, because nobody can see where a rule starts and ends.

**The solved pattern.** **Rules in the middle, everything else depends on them.** A domain object
protects its own rules (a batch cannot be released before its checks pass). Screens and the database
depend on the rules, never the other way round. Each feature lives in one folder, from request to
database (a "vertical slice"). Exercise 1 builds the domain object, 2 and 3 send requests through
one pipeline with validation, 4 is one slice, and 5 wires it up.

**Interview version:** "Design Twitter."
**Job version:** move one rule out of a click handler so both screens and a test can use it, without
stopping the line.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

**Architecture** is how you divide a program into parts, and which part is allowed to know about
which. In a small program it hardly matters. In a program that ten people change for five years,
it decides whether a change takes an hour or a week.

Three ideas carry most of the weight.

### 1. Dependencies point inwards

Put the **business rules** (what a work item is, when it may be completed) in the centre, and make
them depend on nothing: no database, no web framework. Everything technical sits around the
outside and depends on the centre, never the other way round.

```mermaid
flowchart TB
    subgraph OUT["Infrastructure and web: databases, HTTP, email"]
      subgraph APP["Application: use cases ('create a work item')"]
        DOM["Domain: business rules<br/>WorkItem, DomainException, events"]
      end
    end
    OUT -. "knows about" .-> APP
    APP -. "knows about" .-> DOM
```

The centre says what it *needs* through an interface (`IWorkItemRepository`: "something that can
store work items"). The outside provides it (an in-memory list, or a SQL database). The interface
is called a **port**, the implementation an **adapter**. Result: you can test all the rules
without a database, and swap the database without touching the rules.

### 2. Objects protect their own rules

Compare two ways of completing a work item:

```csharp
item.CompletedAt = DateTime.Now;      // anyone can do this, even for an unassigned item
item.Complete(now);                   // the item checks the rules itself, or throws
```

In the second style the properties have private setters, and the only way to change the object is
through methods that enforce the rules. Such a rule is called an **invariant**: something that is
always true ("a completed item has an assignee"). An object that guards its invariants is called a
**rich domain model**; the cluster it guards is an **aggregate**.

### 3. One feature, one place

Instead of spreading a feature over `Controllers/`, `Services/`, `Validators/`, keep everything
for one use case together. That is a **vertical slice**.

```mermaid
flowchart LR
    subgraph L["By layer: one feature touches every folder"]
      direction TB
      c["Controllers/"] --- s["Services/"] --- v["Validators/"] --- r["Repositories/"]
    end
    subgraph V["By feature: one folder per use case"]
      direction TB
      a["CreateWorkItem/<br/>command + validator + handler"]
      b["CompleteWorkItem/<br/>command + validator + handler"]
    end
```

A **mediator** connects the slices to the outside. You send it a small **request** object
("create a work item with this title"). It finds the one **handler** for that request type and
runs it, wrapped in shared steps such as validation or logging (**pipeline behaviors**). It is the
same onion as the HTTP middleware of module 09, applied to your own requests.

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **domain** | the business problem the software is about, and the code that models it |
| **invariant** | a rule that must hold at all times |
| **aggregate** | an object (with its parts) that is changed only through its own methods |
| **domain event** | a record of something that happened: `WorkItemCompleted` |
| **port / adapter** | an interface the core needs / a class that fulfils it with real technology |
| **repository** | a port for storing and finding aggregates |
| **command** | a request to change something. A **query** asks for data without changing anything |
| **handler** | the class that carries out one kind of request |
| **mediator / dispatcher** | routes a request object to its handler |
| **pipeline behavior** | a step wrapped around every handler |
| **vertical slice** | all the code of one use case, kept together |
| **composition root** | the one place where interfaces are wired to implementations (DI registration) |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> Architecture is independent of the runtime: domain model, mediator, vertical slices and the
> trade-offs are the same. Two practical notes. Old code bases often use the Web Forms or MVC
> project as the place for everything, and the first refactoring is moving logic into class
> libraries. Make those libraries target `netstandard2.0`: they then run on Framework today and on
> modern .NET after a migration.
>
> More: [module 22, .NET Framework for modern .NET developers](../22-dotnet-framework/README.md).

## The short version, for experienced developers

The language part of this module is small. The judgment part is what gets you called "the
architect". The goal is to be able to explain, in a design review, **why** a codebase is shaped
the way it is, and to recognise when a pattern is paying rent and when it is ceremony.

## Coming from TypeScript

| Idea | TypeScript world | .NET world |
| --- | --- | --- |
| Request pipeline with cross-cutting steps | NestJS interceptors / guards / pipes | MediatR-style `IPipelineBehavior`, endpoint filters, middleware |
| Command/query bus | `@nestjs/cqrs` `CommandBus` | MediatR, Wolverine, or 40 lines of your own (exercise 2) |
| Validation of a DTO | `class-validator`, zod | FluentValidation, data annotations, or a plain `IValidator<T>` |
| Ports and adapters | interface + provider token | interface in the core project + implementation in an infrastructure project |
| Enforced layering | eslint import rules, Nx boundaries | **project references**: the compiler refuses the wrong dependency |

That last row is the real difference. In .NET a layer is usually a *project* (`.csproj`), and a
project can only see what it references. `Domain` referencing nothing is a compile-time guarantee,
not a lint rule.

## The three shapes you will meet

**Layered (N-tier).** `Controllers -> Services -> Repositories -> Database`. Simple and familiar.
Its failure mode: the domain depends on the data layer, everything is an "XService", and logic
leaks into whichever layer was open at the time.

**Clean / onion / hexagonal.** Same boxes, but the dependency arrows are inverted so they all
point at the domain:

```
        Api (composition root)  ──────────────┐
          │                                   │
          ▼                                   ▼
     Application  ───────────►  Domain  ◄───  Infrastructure
   (use cases, ports)      (entities, rules)   (EF Core, HTTP, queues: adapters)
```

The core declares interfaces (`IWorkItemRepository`, `IClock`); the edges implement them; DI
(module 07) plugs them together in `Program.cs`. Pays off when the domain is rich and long-lived.
Failure mode: four projects and six files to add one field to a CRUD screen.

**Vertical slices.** Organise by *feature*, not by technical layer. Everything for "create work
item" (request, validator, handler, endpoint) lives in one folder or one file. Slices share the
domain model and little else. Pays off for speed of change; a change touches one folder. Failure
mode: duplicated logic that should have been pushed down into the domain.

These combine well: a clean domain core, with the application layer organised as slices. That is
what the exercises build, and what the capstone's `Features/Tasks` folder is a small version of.

## Rich domain models

```csharp
public sealed class WorkItem
{
    public string? Assignee { get; private set; }       // nobody outside can set it

    public void Complete(DateTimeOffset now)            // the ONLY way to complete
    {
        if (Assignee is null) throw new DomainException("Unassigned work cannot be completed.");
        CompletedAt = now;
        _events.Add(new WorkItemCompleted(Id, now));    // a fact, for others to react to
    }
}
```

- **Invariants live in the entity.** `private set` plus intention-revealing methods. If a rule can
  be broken by forgetting to call a service, it will be.
- **An aggregate** is a cluster of objects changed together through one root, and saved in one transaction.
- **Domain events** record what happened so side effects (email, audit, projections) stay out of
  the entity. Dispatch them after a successful save.
- **Time is a parameter** (`now`) or a `TimeProvider` (module 11), never `DateTime.UtcNow` inside the domain.

## A mediator is a dictionary and a loop

`Dispatcher.Send(request)` looks up the handler for the request's type and wraps it in behaviors,
exactly like middleware wraps an endpoint (module 09). Writing one yourself (exercise 2) removes
the magic, and teaches the closed-generic-over-a-runtime-type trick that DI-heavy libraries use
everywhere:

```csharp
var type = typeof(Pipeline<,>).MakeGenericType(request.GetType(), typeof(TResponse));
var pipeline = (IPipeline<TResponse>)ActivatorUtilities.CreateInstance(services, type);
```

Know the licensing landscape too: MediatR and AutoMapper moved to commercial licences in 2025, which
is one reason many teams now hand-roll this or call handlers directly. Check the current terms
before adding either to a new project.

## Run it

```bash
dotnet test --project modules/18-architecture --filter-namespace "*.Examples"
dotnet test --project modules/18-architecture --filter-namespace "*.Tests"
```

## Exercises, step by step

Open `Exercises/Architecture.cs`. The five exercises build on each other and together form a small but complete application core: a domain object, a mediator, a validation step, one feature, and the wiring.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `WorkItem`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Model a work item that cannot be put into a nonsensical state. It needs a title; it can be assigned to someone; it can be completed, but only when assigned and only once. Every successful change records an event.

**New ideas you will use**

- Make the properties `{ get; private set; }` so only the class's own methods can change them.
- Each method has the same shape: first check the rules and throw `DomainException` if one is broken; then change the state; then add an event to a private list.
- Expose the events as `IReadOnlyList<DomainEvent>` so callers can read but not modify them.

**A plan in plain words**

1. Constructor: blank title throws; store the title trimmed.
2. `AssignTo`: blank assignee throws; a completed item throws; the same assignee as before does nothing and records nothing; otherwise set `Assignee` and add `WorkItemAssigned`.
3. `Complete(now)`: no assignee throws; already completed throws; otherwise set `CompletedAt` and add `WorkItemCompleted`.
4. `ClearEvents` empties the list.

<details>
<summary>Hint 1</summary>

`public IReadOnlyList<DomainEvent> Events => _events;` where `_events` is a `List<DomainEvent>`.

</details>

<details>
<summary>Hint 2</summary>

The order of the checks matters for which message a test sees. Follow the order in the exercise comment.

</details>

**Common mistakes**

- Recording an event when nothing changed (assigning the same person again). Whoever reacts to the event would send a second notification.
- Calling `DateTimeOffset.UtcNow` inside `Complete`. The time is passed in so tests, and the domain, do not depend on the system clock.

**Check it:** `make test M=18 EX=1` &nbsp;·&nbsp; Windows: `.\course test 18 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `Dispatcher.Send`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Write the mediator. `Send(request)` finds the handler for that request type, wraps it in all registered pipeline behaviors, runs the chain and returns the result.

**New ideas you will use**

- The difficulty: `Send` receives an `IRequest<TResponse>`, but must ask the container for `IRequestHandler<TheConcreteRequestType, TResponse>`. The concrete type is only known at run time, through `request.GetType()`.
- The trick: a small private generic class `Pipeline<TRequest, TResponse>` that takes the handler and the behaviors in its constructor. Create it for the right types with `typeof(Pipeline<,>).MakeGenericType(request.GetType(), typeof(TResponse))`, and let `ActivatorUtilities.CreateInstance(services, type)` fill in its constructor from DI.
- Building the chain: start with a function that calls the handler. Then, for each behavior **in reverse order**, replace it with a function that calls that behavior and passes the previous function as `next`. The first registered behavior ends up outermost.

**A plan in plain words**

1. Declare a private interface `IPipeline<TResponse>` with `Run(request, ct)`, so `Send` can call the pipeline without knowing `TRequest`.
2. Implement `Pipeline<TRequest, TResponse>`: cast the request to `TRequest`, build the chain, call it.
3. `Send`: make the closed type, create the instance, call `Run`.

<details>
<summary>Hint 1</summary>

Inside the loop, copy `next` into a local first: `var inner = next; next = () => behavior.Handle(typed, inner, ct);`. Without the copy, every lambda would refer to the final value of `next` and call itself forever.

</details>

<details>
<summary>Hint 2</summary>

A missing handler should give `InvalidOperationException`. Constructor injection through `ActivatorUtilities` does that for you.

</details>

**Common mistakes**

- Looping over the behaviors in registration order. The last one then becomes the outermost and the order is reversed.

**Check it:** `make test M=18 EX=2` &nbsp;·&nbsp; Windows: `.\course test 18 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · `ValidationBehavior`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

A pipeline behavior that runs before every handler. It asks all validators for this request type for errors. If there are any, it throws one `ValidationException` containing all of them and the handler is never called.

**New ideas you will use**

- Inject `IEnumerable<IValidator<TRequest>>`. DI gives you every registered validator for that type, or an empty sequence if there is none.

**A plan in plain words**

1. Collect: `validators.SelectMany(v => v.Validate(request)).ToList()`.
2. If the list is not empty, throw `new ValidationException(errors)`.
3. Otherwise `return next();`.

<details>
<summary>Hint 1</summary>

Reporting **all** errors at once is a kindness to the user: they fix the form in one go, not one message at a time.

</details>

**Common mistakes**

- Throwing on the first error only. The test with two failing validators expects both messages.
- Calling `next()` and validating afterwards. The handler has then already changed data.

**Check it:** `make test M=18 EX=3` &nbsp;·&nbsp; Windows: `.\course test 18 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · `CreateWorkItem`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Build one complete feature as a vertical slice: a command (given), a validator and a handler, all nested in one static class.

**New ideas you will use**

- The validator checks the **shape** of the input (is there a title, is it too long). The domain object checks the **business rules**. Both layers exist on purpose.
- A validator that returns `IEnumerable<string>` can use `yield return` for each problem it finds.

**A plan in plain words**

1. Validator: blank title yields `"Title is required."`; otherwise, more than 100 characters yields `"Title is too long."`.
2. Handler: create a `WorkItem` with `Guid.NewGuid()` and the title. If the command has an assignee, call `AssignTo`.
3. Add the item to the repository and return its id.

<details>
<summary>Hint 1</summary>

The handler has nothing to await, so it returns `Task.FromResult(item.Id)`.

</details>

**Common mistakes**

- Setting the assignee by some back door instead of `item.AssignTo(...)`. The method is the only place where the rules and the event live.

**Check it:** `make test M=18 EX=4` &nbsp;·&nbsp; Windows: `.\course test 18 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · `AddWorkItems`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Write the composition root: the extension method that registers every piece with the DI container, so that an application only has to call `services.AddWorkItems()`.

**New ideas you will use**

- The repository holds the data in memory, so there must be exactly one: singleton. The other services are scoped.
- An **open generic** registration covers all type arguments at once: `services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>))`. The empty `<,>` means "for any two types".

**A plan in plain words**

1. Register the repository as a singleton behind `IWorkItemRepository`.
2. Register `Dispatcher` as scoped.
3. Register `ValidationBehavior<,>` as an open generic `IPipelineBehavior<,>`.
4. Register `CreateWorkItem.Handler` as `IRequestHandler<CreateWorkItem.Command, Guid>` and `CreateWorkItem.Validator` as `IValidator<CreateWorkItem.Command>`.

<details>
<summary>Hint 1</summary>

The test builds the container with `ValidateOnBuild = true` and `ValidateScopes = true` (module 08). A missing or mismatched registration fails right there, with a message naming the service that could not be created.

</details>

**Common mistakes**

- Registering only the concrete class (`AddScoped<CreateWorkItem.Handler>()`). The dispatcher asks for the **interface**, and finds nothing.

**Check it:** `make test M=18 EX=5` &nbsp;·&nbsp; Windows: `.\course test 18 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- **Architecture is about the cost of change.** Ask "what change are we making cheap, and what are
  we making expensive?" before adding a layer.
- **Don't abstract what you won't swap.** A repository interface over EF Core's `DbSet` (already a
  repository and unit of work) often adds a layer and removes `Include`, projections and
  `ExecuteUpdate`. Many teams inject the `DbContext` into handlers and keep interfaces for things
  that truly vary: clocks, email, payment gateways, other services.
- **A mediator hides the call graph.** "Go to definition" lands on `Send`. If you have no
  cross-cutting behaviors, inject the handler and call it.
- **CQRS is not event sourcing** and does not need two databases. It just means the read path
  (project straight to DTOs) need not go through the write model.
- **Enforce the rules.** Project references first; architecture tests (NetArchTest, ArchUnitNET)
  for what references cannot express.
- **Modular monolith before microservices.** Module boundaries inside one deployable give most of
  the benefit without the distributed-systems bill.
- **Write decisions down.** A short ADR (context, decision, consequences) per significant choice is
  the most senior artefact in any repo.
