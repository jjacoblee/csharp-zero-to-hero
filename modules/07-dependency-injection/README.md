# 07 · Dependency injection deep dive

**Level:** intermediate → advanced · **Time:** 3 hours · **Prerequisites:** 01–06. The basics of
DI (constructor injection, registrations, the three lifetimes) are explained from scratch in
*In plain words* below.

<!-- real-world:start -->
## Real-world example

**The situation.** You need to change how recipes are validated, but the logic does `new
ModbusClient("10.1.4.20")` halfway down the method. The only way to test a change is at the machine,
on a weekend, with the line stopped.

**What goes wrong.** Code that creates its own dependencies cannot be tested without them, so nobody
tests it and every change is a risk. When a container is added later, a long-lived service holds on
to a short-lived database context and reads stale data for days.

**The solved pattern.** **Ask for what you need; let one place decide what you get.** The class asks
for an `IPlcClient` in its constructor. One composition root decides which implementation: the real
one in the plant, a fake in tests. Lifetimes are chosen on purpose. Exercises 1 and 2 register
several implementations, 3 adds caching without touching the class, 4 registers generic types, 5
fixes the stale-data bug, and 6 swaps in a fake for a test.

**Interview version:** "Name the SOLID principles."
**Job version:** test the recipe rules on your laptop with a fake PLC, then connect the real one in
a single line.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

Most classes need help from other classes. An `OrderService` needs something that talks to the
database and something that sends email. Those helpers are its **dependencies**.

There are two ways for a class to get them:

- It can **make them itself** (`new SqlDatabase(...)` inside the class). Now the class is welded
  to that exact database. You cannot test it without one, and changing it means editing the class.
- It can **ask for them** in its constructor and let someone else hand them over. That is
  **dependency injection** (DI). The class says *what* it needs, usually as an interface, and
  does not care which concrete class arrives.

Think of a wall socket. A lamp does not contain a power station. It has a plug (the interface),
and whatever is behind the wall (grid, solar, generator) can change without the lamp knowing.

The "someone else" is the **container**: a registry you fill at startup with lines like "when
anyone asks for `IEmailSender`, give them an `SmtpEmailSender`". When the app needs an
`OrderService`, the container reads its constructor, builds each thing it asks for (and whatever
*those* ask for), and hands back a finished object.

```mermaid
flowchart LR
    subgraph Startup["1 · Startup: register"]
      R1["IEmailSender → SmtpEmailSender"]
      R2["IOrderRepository → SqlOrderRepository"]
      R3["OrderService"]
    end
    Startup --> C(("container"))
    C -- "2 · someone asks for OrderService" --> B["container reads the constructor:<br/>OrderService(IOrderRepository, IEmailSender)"]
    B --> O["3 · builds the dependencies first,<br/>then the OrderService"]
```

The other big idea is **lifetime**: how long the container keeps an object before making a new one.

```mermaid
gantt
    title How long each lifetime lives (two web requests)
    dateFormat X
    axisFormat %s
    section Singleton
    one object for the whole app        :0, 10
    section Scoped
    one per request (request 1)         :1, 4
    one per request (request 2)         :6, 9
    section Transient
    new every time it is asked for      :1, 2
    another                             :2, 3
    another                             :7, 8
```

The rule that follows from it: **a long-lived object must not hold a shorter-lived one.** A
singleton that keeps a scoped object has captured it for the life of the app (a *captive
dependency*, exercise 5).

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **dependency** | another object a class needs in order to do its job |
| **interface** | a list of methods with no code: a promise about what something can do |
| **dependency injection** | giving a class its dependencies from outside, normally through the constructor |
| **container / service provider** | the object that knows how to build everything |
| **register** | tell the container "for this type, use that class, with this lifetime" |
| **resolve** | ask the container for an object |
| **singleton** | one shared object for the whole application |
| **scoped** | one object per scope. In a web app, a scope is one HTTP request |
| **transient** | a new object every time one is requested |
| **keyed service** | a registration with a name, so there can be several for one interface |
| **decorator** | a wrapper with the same interface as the thing it wraps, adding something around it |
| **open generic** | a registration for `IRepository<>` that works for every `T` |
| **captive dependency** | a short-lived object stuck inside a long-lived one |
| **composition root** | the one place (usually `Program.cs`) where everything is registered |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> The ideas here (constructor injection, lifetimes, captive dependencies, decorators) apply
> unchanged, but classic ASP.NET has **no built-in container**. Teams add Autofac, Unity, Ninject or
> Simple Injector, or use `Microsoft.Extensions.DependencyInjection` (it supports .NET Framework
> 4.6.2 and later) behind a small adapter. [Module 22](../22-dotnet-framework/README.md), exercise
> 5, builds that adapter and the composition root. Keyed services exist in the Microsoft package
> from version 8; other containers call them named registrations.

## The short version, for experienced developers

This module is about using the built-in container the way a senior
does: knowing every registration shape, making the container **prove** your graph is valid at
startup, and solving the problems that come up on real teams without reaching for a third-party
container.

## NestJS / Inversify → Microsoft.Extensions.DependencyInjection

| NestJS / Inversify | .NET |
| --- | --- |
| `@Injectable()` + `providers: [X]` | `services.AddScoped<X>()`. No decorator: the constructor **is** the declaration |
| `{ provide: TOKEN, useClass: X }` | `services.AddScoped<IX, X>()`. The interface type is the token |
| `{ provide: TOKEN, useFactory: (dep) => ..., inject: [Dep] }` | `services.AddScoped<IX>(sp => new X(sp.GetRequiredService<Dep>()))` |
| `{ provide: TOKEN, useValue: obj }` | `services.AddSingleton<IX>(obj)` |
| `@Inject('name')` / named bindings | keyed services: `AddKeyedSingleton<IX, X>("name")` + `[FromKeyedServices("name")]` |
| `@Inject() xs: IX[]` (multi-inject) | take `IEnumerable<IX>` in the constructor |
| `Scope.DEFAULT` / `REQUEST` / `TRANSIENT` | `Singleton` / `Scoped` / `Transient` |
| `ModuleRef.resolve()` | `IServiceProvider.GetRequiredService<T>()` (avoid: service locator) |
| a Nest `Module` | an extension method `services.AddBilling()` grouping registrations |
| `onModuleDestroy` | `IDisposable` / `IAsyncDisposable`, called by the container |

## Registration shapes

```csharp
services.AddSingleton<IClock, SystemClock>();                         // interface -> implementation
services.AddScoped<OrderService>();                                   // concrete type as itself
services.AddSingleton<IClock>(new FixedClock(now));                   // existing instance
services.AddScoped<IRepo>(sp => new Repo(sp.GetRequiredService<Db>(), "orders")); // factory
services.AddSingleton(typeof(IRepository<>), typeof(Repository<>));   // open generic
services.AddKeyedSingleton<ICache, RedisCache>("redis");              // keyed
services.TryAddSingleton<IClock, SystemClock>();                      // only if none registered (for libraries)
services.AddSingleton<IHandler, A>(); services.AddSingleton<IHandler, B>(); // many: inject IEnumerable<IHandler>
```

Resolving a single `IHandler` when several are registered gives you the **last** one.

## Make the container check your work

```csharp
var provider = services.BuildServiceProvider(new ServiceProviderOptions
{
    ValidateScopes = true,   // scoped service resolved from the root, or captured by a singleton -> exception
    ValidateOnBuild = true,  // every registration is constructed-on-paper at startup -> missing deps fail NOW
});
```

ASP.NET Core enables both automatically when `ASPNETCORE_ENVIRONMENT=Development`. In production
they are off for startup speed, which is exactly why a captive dependency can pass code review,
pass local testing in a hurry, and corrupt data in production. Add one test that builds your real
container with both flags on.

## Singleton needs scoped: `IServiceScopeFactory`

Background services, timers and message handlers are singletons but need per-operation services
(a `DbContext`). Create a scope per unit of work:

```csharp
public sealed class Worker(IServiceScopeFactory scopes)
{
    public async Task HandleAsync(Message m, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        ...
    }
}
```

## Decorators without a library

The container has no `Decorate` method (Scrutor adds one). A factory does the job:

```csharp
services.AddSingleton<SqlPriceService>();
services.AddSingleton<IPriceService>(sp => new CachedPriceService(sp.GetRequiredService<SqlPriceService>()));
```

## Disposal

The container disposes what it creates: scoped services when the scope ends, singletons at
shutdown. Two traps: a **transient `IDisposable` resolved from the root** lives until the app stops
(a leak), and an instance you registered with `AddSingleton(instance)` is **not** disposed for you.

## Run it

```bash
dotnet test --project modules/07-dependency-injection --filter-namespace "*.Examples"
dotnet test --project modules/07-dependency-injection --filter-namespace "*.Tests"
```

## Exercises, step by step

Open `Exercises/Registrations.cs`. Each exercise has two halves: a small class to finish, and an `AddXxx` extension method at the bottom of the file where you register things with the container. `services.AddSingleton<IFoo, Foo>()` reads as "when someone asks for `IFoo`, give them a `Foo`, and keep one for the whole app".

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · Every `INotifier`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

The app can notify people by email and by SMS, and tomorrow maybe by push. `NotificationService.Broadcast` should send through **every** notifier that is registered, without knowing how many or which ones there are.

**New ideas you will use**

- You can register the same interface more than once. Asking for `IEnumerable<INotifier>` gives all of them, in registration order.
- A **primary constructor**: `class NotificationService(IEnumerable<INotifier> notifiers)` declares the constructor parameter right on the class line.

**A plan in plain words**

1. `Broadcast`: loop over the notifiers and call `Send(message)` on each.
2. `AddNotifications`: register `MessageLog` as a singleton, then `EmailNotifier` and `SmsNotifier` as `INotifier` singletons in that order, then `NotificationService` as scoped.

<details>
<summary>Hint 1</summary>

`services.AddSingleton<INotifier, EmailNotifier>(); services.AddSingleton<INotifier, SmsNotifier>();`

</details>

<details>
<summary>Hint 2</summary>

Every `AddXxx` method must end with `return services;` so calls can be chained.

</details>

**Common mistakes**

- Asking for a single `INotifier` in a constructor when several are registered gives you the **last** one registered, silently.

**Check it:** `make test M=07 EX=1` &nbsp;·&nbsp; Windows: `.\course test 07 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Keyed services

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

There are two places to store files, local disk and cloud. Both implement `IBlobStore`. `BackupService` must always get the cloud one.

**New ideas you will use**

- `AddKeyedSingleton<IBlobStore, CloudBlobStore>("cloud")` registers under a key.
- `[FromKeyedServices("cloud")]` on a constructor parameter asks for the registration with that key.

**A plan in plain words**

1. Put the attribute on `BackupService`'s constructor parameter.
2. `AddStorage`: register both stores with their keys, and `BackupService` as transient.

<details>
<summary>Hint 1</summary>

`public sealed class BackupService([FromKeyedServices("cloud")] IBlobStore target)`

</details>

**Common mistakes**

- A keyed registration is invisible to a plain, un-keyed request for `IBlobStore`. Without the attribute the container says no service is registered.

**Check it:** `make test M=07 EX=2` &nbsp;·&nbsp; Windows: `.\course test 07 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · A caching decorator

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Looking up a price is slow. Wrap the slow service in one that remembers prices it has already fetched. Callers keep asking for `IPriceService` and do not know (or care) that there are now two layers.

**New ideas you will use**

- A **decorator** implements the same interface as the object it wraps, and holds that object as `inner`.
- A **factory registration** gives the container a lambda to build the object: `services.AddSingleton<IFoo>(sp => new Foo(...))`. `sp` is the service provider, so you can resolve other things inside.

**A plan in plain words**

1. `CachedPriceService.GetPrice`: keep a dictionary from SKU to price. On a miss, ask `inner` and store the answer.
2. `AddPricing`: register `SlowPriceService` as itself (singleton). Then register `IPriceService` with a factory that creates a `CachedPriceService` around the `SlowPriceService`.

<details>
<summary>Hint 1</summary>

`services.AddSingleton<IPriceService>(sp => new CachedPriceService(sp.GetRequiredService<SlowPriceService>()));`

</details>

**Common mistakes**

- Registering `CachedPriceService` as `IPriceService` the normal way. Its constructor asks for an `IPriceService`, the container offers a `CachedPriceService`, which asks for an `IPriceService`... a circular dependency.

**Check it:** `make test M=07 EX=3` &nbsp;·&nbsp; Windows: `.\course test 07 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · Open generics

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

You have a generic `InMemoryRepository<T>`. Register it once so that asking for `IRepository<Customer>`, `IRepository<Order>` or any other `T` just works.

**New ideas you will use**

- `typeof(IRepository<>)` with empty angle brackets is the **open** generic type, "IRepository of anything".
- The generic `AddSingleton<TService, TImpl>()` cannot express this, so use the overload that takes two `Type` values.

**A plan in plain words**

1. `AddRepositories`: one line registering the open interface to the open implementation as a singleton.

<details>
<summary>Hint 1</summary>

`services.AddSingleton(typeof(IRepository<>), typeof(InMemoryRepository<>));`

</details>

**Common mistakes**

- Expecting one shared repository. Each closed type (`IRepository<Customer>`, `IRepository<Order>`) gets its own singleton.

**Check it:** `make test M=07 EX=4` &nbsp;·&nbsp; Windows: `.\course test 07 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · Fix a captive dependency

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

`ReportScheduler` is a singleton, like a background job that lives as long as the app. Every time it runs it needs a fresh `IUnitOfWork`, which is scoped. As given, it asks for the unit of work in its constructor, which would trap one instance forever. The container's validation refuses to build it. Fix the design.

**New ideas you will use**

- `IServiceScopeFactory` is a singleton that can create scopes on demand.
- A scope is disposable. `using var scope = ...` disposes it, and every scoped object created in it, at the end of the method.

**A plan in plain words**

1. Change `ReportScheduler` to take an `IServiceScopeFactory` instead.
2. In `RunOnce`: create a scope, resolve `IUnitOfWork` from `scope.ServiceProvider`, return its `Id`.
3. `AddScheduling`: register `UnitOfWorkTracker` (singleton), `IUnitOfWork → UnitOfWork` (scoped), `ReportScheduler` (singleton).

<details>
<summary>Hint 1</summary>

`using var scope = scopeFactory.CreateScope(); var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>(); return unitOfWork.Id;`

</details>

**Common mistakes**

- "Fixing" it by making `IUnitOfWork` a singleton. The error goes away and now every run shares one unit of work, which is the bug the validation was protecting you from.

**Check it:** `make test M=07 EX=5` &nbsp;·&nbsp; Windows: `.\course test 07 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

### Exercise 6 · `ReplaceWithFake<T>`

![Animated explanation of exercise 6](media/ex6.gif)

<sub>Too fast? [Open the same clip as a video](media/ex6.mp4) that you can pause and step through.</sub>

Tests often need to swap one real service (email, payments, the clock) for a fake, leaving the other 200 registrations alone. Write the helper that does it: remove every registration of `TService`, then register the given fake object.

**New ideas you will use**

- `IServiceCollection` is a list of registrations. Until the provider is built you can add, remove and replace entries.
- `services.RemoveAll<TService>()` (from `Microsoft.Extensions.DependencyInjection.Extensions`) removes every registration for that type.
- `services.AddSingleton(instance)` registers an object you already created.

**A plan in plain words**

1. Remove all registrations of `TService`.
2. Add the fake as a singleton instance. Return `services`.

<details>
<summary>Hint 1</summary>

`services.RemoveAll<TService>(); services.AddSingleton(fake); return services;`

</details>

**Common mistakes**

- Only adding the fake. The single-service request would get your fake (last one wins), but `IEnumerable<TService>` would still include the real one, and it would still be constructed.

**Check it:** `make test M=07 EX=6` &nbsp;·&nbsp; Windows: `.\course test 07 6`

**Solution explained:** passed, or truly stuck? [Watch exercise 6 solved line by line](Solutions/README.md#exercise-6).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- Injecting `IServiceProvider` and calling `GetService` in business code is the service-locator
  anti-pattern: dependencies become invisible and untestable. Factories and scope creation are the
  legitimate uses.
- A constructor with eight parameters is the design telling you the class does too much.
- Constructors should only assign fields. No I/O, no async: the container cannot await.
- Lifetime rule of thumb: stateless → singleton, holds per-request state or a `DbContext` → scoped,
  cheap and stateful per use → transient. A service may only depend on equal or longer lifetimes.
- Group registrations per feature in `AddXxx(this IServiceCollection)` extension methods; `Program.cs`
  should read like a table of contents.
