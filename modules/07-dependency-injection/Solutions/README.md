# Solutions explained · 07 · Dependency injection deep dive

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### AddNotifications: the registrations

*What the container knows after each line*

![Line-by-line walkthrough of AddNotifications: the registrations](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
public static IServiceCollection AddNotifications(this IServiceCollection services)
{
    services.AddSingleton<MessageLog>();
    services.AddSingleton<INotifier, EmailNotifier>();
    services.AddSingleton<INotifier, SmsNotifier>();
    services.AddScoped<NotificationService>();
    return services;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | An extension method on IServiceCollection: the app calls services.AddNotifications() once, at startup. | `registrations: (none yet)` |
| 3 | A registration is a recipe, not an object. This one says: one MessageLog for the whole application. | `MessageLog          singleton` |
| 4 | 'When someone asks for INotifier, build an EmailNotifier.' | `MessageLog          singleton`<br>`INotifier -> Email  singleton` |
| 5 | A SECOND registration for the same interface does not replace the first. Both are kept, in order. | `MessageLog          singleton`<br>`INotifier -> Email  singleton`<br>`INotifier -> Sms    singleton` |
| 6 | The service that uses them: one per scope (in a web app, one per request). | `MessageLog          singleton`<br>`INotifier -> Email  singleton`<br>`INotifier -> Sms    singleton`<br>`NotificationService scoped` |
| 7 | Returning the collection lets callers chain: services.AddNotifications().AddStorage()... | `4 registrations` |

**Why it is written this way**

- Registering several implementations of one interface is how plug-in style designs work in .NET: add a third notifier and no existing class changes.
- `MessageLog` must be a singleton here because both notifiers and the test need to see the **same** log.
- Asking for a single `INotifier` would give the **last** one registered (Sms). Asking for `IEnumerable<INotifier>` gives all of them.

### NotificationService: using all of them

*Traced with  Broadcast("hi")*

![Line-by-line walkthrough of NotificationService: using all of them](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
public sealed class NotificationService(IEnumerable<INotifier> notifiers)
{
    public void Broadcast(string message)
    {
        foreach (var notifier in notifiers) notifier.Send(message);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The constructor asks for IEnumerable<INotifier>. The container fills in EVERY registered notifier. | `notifiers = [Email, Sms]` |
| 5 | Broadcast simply loops over whatever it was given. | `message = "hi"` |
| 5 | First the email notifier writes to the shared log... | `log = ["email:hi"]` |
| 5 | ...then the SMS notifier. The order is the order of registration. | `log = ["email:hi", "sms:hi"]` |

**Why it is written this way**

- The class never names `EmailNotifier` or `SmsNotifier`. It depends only on the interface, so it can be tested with fake notifiers.
- The parentheses after the class name are a **primary constructor**: the parameter `notifiers` is available in the whole class without writing a field.

## Exercise 2

### AddStorage

*Two implementations of one interface, picked by name*

![Line-by-line walkthrough of AddStorage](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public static IServiceCollection AddStorage(this IServiceCollection services)
{
    services.AddKeyedSingleton<IBlobStore, LocalBlobStore>("local");
    services.AddKeyedSingleton<IBlobStore, CloudBlobStore>("cloud");
    services.AddTransient<BackupService>();
    return services;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | A KEYED registration: the same interface, stored under the key "local". | `IBlobStore ["local"] -> LocalBlobStore` |
| 4 | And a second one under "cloud". They do not compete: each has its own key. | `IBlobStore ["local"] -> LocalBlobStore`<br>`IBlobStore ["cloud"] -> CloudBlobStore` |
| 5 | BackupService is transient: a new one every time it is requested. | `BackupService        transient` |
| 5 | Its constructor says [FromKeyedServices("cloud")] IBlobStore target, so the container picks by key. | `BackupService.target = CloudBlobStore`<br>`TargetName = "cloud-bucket"` |

**Why it is written this way**

- Keyed services answer "which of several implementations?" without a factory class or a `switch` on a string.
- A plain `IBlobStore` parameter (without the attribute) would fail: nothing is registered *without* a key.
- Before .NET 8 this needed a hand-written factory or a third-party container.

## Exercise 3

### CachedPriceService: the decorator

*Traced with  GetPrice("ABC")  twice*

![Line-by-line walkthrough of CachedPriceService: the decorator](../media/sol3a.gif)

<sub>[Open as a video](../media/sol3a.mp4) to pause on any step.</sub>

```csharp
public sealed class CachedPriceService(IPriceService inner) : IPriceService
{
    private readonly Dictionary<string, decimal> _cache = [];

    public decimal GetPrice(string sku)
    {
        if (!_cache.TryGetValue(sku, out var price))
        {
            _cache[sku] = price = inner.GetPrice(sku);
        }
        return price;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | A decorator IMPLEMENTS the interface and also HOLDS another implementation of it. | `inner = SlowPriceService` |
| 3 | It adds one thing of its own: a dictionary of prices already asked for. | `_cache = { }` |
| 7 | GetPrice("ABC"): not in the cache. | `sku = "ABC"`<br>`found?  no` |
| 9 | Ask the real service, and store the answer on the way out. | `inner.Calls = 1`<br>`_cache = { ABC: 4.5 }` |
| 11 | Return it. | `returns 4.5` |
| 7 | Second call: found. The slow service is not touched. | `sku = "ABC"`<br>`found: 4.5`<br>`inner.Calls = 1` |

**Why it is written this way**

- Caching is added **without changing** `SlowPriceService` and without its callers knowing. That is the point of a decorator: new behaviour by wrapping.
- The same shape adds logging, retries or timing around any interface.

### AddPricing: wiring the decorator

*What happens when someone asks for IPriceService*

![Line-by-line walkthrough of AddPricing: wiring the decorator](../media/sol3b.gif)

<sub>[Open as a video](../media/sol3b.mp4) to pause on any step.</sub>

```csharp
public static IServiceCollection AddPricing(this IServiceCollection services)
{
    services.AddSingleton<SlowPriceService>();
    services.AddSingleton<IPriceService>(sp =>
        new CachedPriceService(sp.GetRequiredService<SlowPriceService>()));
    return services;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Register the real service under its OWN class name, not under the interface. | `SlowPriceService  singleton` |
| 4 | Register the interface with a factory: a function the container calls to build the object. | `IPriceService -> (factory)` |
| 5 | Inside the factory, sp is the container. Ask it for the real service... | `sp.GetRequiredService<SlowPriceService>()` |
| 5 | ...and wrap it. Anyone who asks for IPriceService now receives the cached wrapper. | `IPriceService = Cached( Slow )` |

**Why it is written this way**

- If both classes were registered as `IPriceService`, the decorator's constructor would ask for `IPriceService` and receive **itself**: an endless loop. Registering the inner one by class name breaks the circle.
- Both are singletons, so there is one cache and one inner service for the application's lifetime.

## Exercise 4

### AddRepositories

*One registration that covers every type*

![Line-by-line walkthrough of AddRepositories](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public static IServiceCollection AddRepositories(this IServiceCollection services)
{
    services.AddSingleton(typeof(IRepository<>), typeof(InMemoryRepository<>));
    return services;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The empty <> means 'for ANY type argument'. This is an open generic registration. | `IRepository<>  ->  InMemoryRepository<>` |
| 3 | Someone asks for IRepository<Order>: the container closes the generic and builds InMemoryRepository<Order>. | `IRepository<Order>`<br>`  -> InMemoryRepository<Order>` |
| 3 | Someone else asks for IRepository<Customer>: a different, separate instance. | `IRepository<Customer>`<br>`  -> InMemoryRepository<Customer>` |
| 3 | Singleton means one per CLOSED type: every user of IRepository<Order> shares the same list. | `one instance per T` |

**Why it is written this way**

- Without open generics you would add one registration line for every entity type, forever.
- The non-generic overload `AddSingleton(Type, Type)` is needed because `IRepository<>` without a type argument cannot be written as a generic type parameter.
- This works because generics are real at run time in .NET (module 05).

## Exercise 5

### AddScheduling: mixed lifetimes

*A singleton that needs a scoped service*

![Line-by-line walkthrough of AddScheduling: mixed lifetimes](../media/sol5a.gif)

<sub>[Open as a video](../media/sol5a.mp4) to pause on any step.</sub>

```csharp
public static IServiceCollection AddScheduling(this IServiceCollection services)
{
    services.AddSingleton<UnitOfWorkTracker>();
    services.AddScoped<IUnitOfWork, UnitOfWork>();
    services.AddSingleton<ReportScheduler>();
    return services;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | A singleton that records every unit of work ever created (so the tests can look). | `UnitOfWorkTracker  singleton` |
| 4 | The unit of work is SCOPED: it is meant to live for one piece of work, then be disposed. | `IUnitOfWork        scoped` |
| 5 | The scheduler is a SINGLETON: it lives as long as the application. | `ReportScheduler    singleton` |
| 5 | A singleton must not take a scoped service in its constructor: it would hold on to it forever. | `singleton -> scoped  =  captive dependency` |

**Why it is written this way**

- With `ValidateScopes` switched on (the tests do this) the container refuses to inject a scoped service into a singleton. The error names both services.
- The fix is not to change lifetimes until the error goes away. It is to let the singleton create a short-lived scope whenever it needs one. Part 2 shows how.

### ReportScheduler: a scope per run

*Traced with one call of RunOnce()*

![Line-by-line walkthrough of ReportScheduler: a scope per run](../media/sol5b.gif)

<sub>[Open as a video](../media/sol5b.mp4) to pause on any step.</sub>

```csharp
public sealed class ReportScheduler(IServiceScopeFactory scopeFactory)
{
    public Guid RunOnce()
    {
        using var scope = scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        return unitOfWork.Id;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | Instead of the scoped service, inject the factory that can CREATE scopes. It is itself a singleton. | `scopeFactory: safe to keep` |
| 5 | Each run opens a fresh scope: a small, short-lived container. | `scope #1 opened` |
| 6 | Resolve the scoped service FROM THE SCOPE. It belongs to this scope only. | `unitOfWork = new UnitOfWork`<br>`Id = 3f2a...` |
| 7 | Use it. | `returns 3f2a...` |
| 5 | 'using' disposes the scope when the method ends, and the scope disposes everything it created. | `scope #1 disposed`<br>`unitOfWork.IsDisposed = true` |
| 5 | The next RunOnce() gets a new scope and a new unit of work with a different Id. | `scope #2 opened`<br>`Id = 9c1b...` |

**Why it is written this way**

- This is exactly what ASP.NET Core does for you on every web request. Background code has no request, so it must create the scope itself (module 14).
- Resolving from `scope.ServiceProvider` matters. Resolving from the root container would create an object that is never disposed.

## Exercise 6

### ReplaceWithFake

*Traced with a container that already has the real IClock registered*

![Line-by-line walkthrough of ReplaceWithFake](../media/sol6.gif)

<sub>[Open as a video](../media/sol6.mp4) to pause on any step.</sub>

```csharp
public static IServiceCollection ReplaceWithFake<TService>(this IServiceCollection services,
    TService fake)
    where TService : class
{
    services.RemoveAll<TService>();
    services.AddSingleton(fake);
    return services;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The constraint is needed because AddSingleton(instance) only accepts reference types. | `TService = IClock`<br>`registrations: IClock -> SystemClock` |
| 5 | Remove EVERY existing registration of the service. | `registrations: (IClock removed)` |
| 6 | Register the object the test built. The container will hand out exactly this instance. | `registrations: IClock -> fake` |
| 7 | Return the collection for chaining. | `tests now control the clock` |

**Why it is written this way**

- Adding the fake *without* removing the original also seems to work, because the last registration wins. But `IEnumerable<TService>` would then contain both, real and fake. `RemoveAll` states the intent and avoids that trap.
- Registering an **instance** lets the test keep a reference to it and inspect it afterwards.
- This helper is what integration tests use to swap the clock, the email sender or an HTTP client (module 11).
