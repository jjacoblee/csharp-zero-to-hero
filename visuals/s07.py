from lib import *


class S07E1a(Sol):
    title = "07 · Solution 1 · AddNotifications: the registrations"
    goal = "What the container knows after each line"
    module, anchor = "07", "AddNotifications("
    steps = [
        ("this IServiceCollection", "An extension method on IServiceCollection: the app calls services.AddNotifications() once, at startup.", "registrations: (none yet)"),
        ("AddSingleton<MessageLog>", "A registration is a recipe, not an object. This one says: one MessageLog for the whole application.", "MessageLog          singleton"),
        ("EmailNotifier", "'When someone asks for INotifier, build an EmailNotifier.'", "MessageLog          singleton\nINotifier -> Email  singleton"),
        ("SmsNotifier", "A SECOND registration for the same interface does not replace the first. Both are kept, in order.", "MessageLog          singleton\nINotifier -> Email  singleton\nINotifier -> Sms    singleton"),
        ("AddScoped<NotificationService>", "The service that uses them: one per scope (in a web app, one per request).", "MessageLog          singleton\nINotifier -> Email  singleton\nINotifier -> Sms    singleton\nNotificationService scoped"),
        ("return services", "Returning the collection lets callers chain: services.AddNotifications().AddStorage()...", "4 registrations"),
    ]
    why = [
        "Registering several implementations of one interface is how plug-in style designs work in .NET: add a third notifier and no existing class changes.",
        "`MessageLog` must be a singleton here because both notifiers and the test need to see the **same** log.",
        "Asking for a single `INotifier` would give the **last** one registered (Sms). Asking for `IEnumerable<INotifier>` gives all of them.",
    ]


class S07E1b(Sol):
    title = "07 · Solution 1 · NotificationService: using all of them"
    goal = 'Traced with  Broadcast("hi")'
    module, anchor = "07", "class NotificationService("
    steps = [
        ("IEnumerable<INotifier>", "The constructor asks for IEnumerable<INotifier>. The container fills in EVERY registered notifier.", "notifiers = [Email, Sms]"),
        ("foreach", "Broadcast simply loops over whatever it was given.", 'message = "hi"'),
        ("foreach", "First the email notifier writes to the shared log...", 'log = ["email:hi"]'),
        ("foreach", "...then the SMS notifier. The order is the order of registration.", 'log = ["email:hi", "sms:hi"]'),
    ]
    why = [
        "The class never names `EmailNotifier` or `SmsNotifier`. It depends only on the interface, so it can be tested with fake notifiers.",
        "The parentheses after the class name are a **primary constructor**: the parameter `notifiers` is available in the whole class without writing a field.",
    ]


class S07E2(Sol):
    title = "07 · Solution 2 · AddStorage"
    goal = "Two implementations of one interface, picked by name"
    module, anchor = "07", "AddStorage("
    steps = [
        ('"local"', "A KEYED registration: the same interface, stored under the key \"local\".", 'IBlobStore ["local"] -> LocalBlobStore'),
        ('"cloud"', "And a second one under \"cloud\". They do not compete: each has its own key.", 'IBlobStore ["local"] -> LocalBlobStore\nIBlobStore ["cloud"] -> CloudBlobStore'),
        ("AddTransient<BackupService>", "BackupService is transient: a new one every time it is requested.", "BackupService        transient"),
        ("AddTransient<BackupService>", "Its constructor says [FromKeyedServices(\"cloud\")] IBlobStore target, so the container picks by key.", 'BackupService.target = CloudBlobStore\nTargetName = "cloud-bucket"'),
    ]
    why = [
        "Keyed services answer \"which of several implementations?\" without a factory class or a `switch` on a string.",
        "A plain `IBlobStore` parameter (without the attribute) would fail: nothing is registered *without* a key.",
        "Before .NET 8 this needed a hand-written factory or a third-party container.",
    ]


class S07E3a(Sol):
    title = "07 · Solution 3 · CachedPriceService: the decorator"
    goal = 'Traced with  GetPrice("ABC")  twice'
    module, anchor = "07", "class CachedPriceService("
    steps = [
        ("IPriceService inner", "A decorator IMPLEMENTS the interface and also HOLDS another implementation of it.", "inner = SlowPriceService"),
        ("_cache = []", "It adds one thing of its own: a dictionary of prices already asked for.", "_cache = { }"),
        ("TryGetValue", "GetPrice(\"ABC\"): not in the cache.", 'sku = "ABC"\nfound?  no'),
        ("inner.GetPrice", "Ask the real service, and store the answer on the way out.", 'inner.Calls = 1\n_cache = { ABC: 4.5 }'),
        ("return price", "Return it.", "returns 4.5"),
        ("TryGetValue", "Second call: found. The slow service is not touched.", 'sku = "ABC"\nfound: 4.5\ninner.Calls = 1'),
    ]
    why = [
        "Caching is added **without changing** `SlowPriceService` and without its callers knowing. That is the point of a decorator: new behaviour by wrapping.",
        "The same shape adds logging, retries or timing around any interface.",
    ]


class S07E3b(Sol):
    title = "07 · Solution 3 · AddPricing: wiring the decorator"
    goal = "What happens when someone asks for IPriceService"
    module, anchor = "07", "AddPricing("
    steps = [
        ("AddSingleton<SlowPriceService>", "Register the real service under its OWN class name, not under the interface.", "SlowPriceService  singleton"),
        ("AddSingleton<IPriceService>", "Register the interface with a factory: a function the container calls to build the object.", "IPriceService -> (factory)"),
        ("sp.GetRequiredService", "Inside the factory, sp is the container. Ask it for the real service...", "sp.GetRequiredService<SlowPriceService>()"),
        ("new CachedPriceService", "...and wrap it. Anyone who asks for IPriceService now receives the cached wrapper.", "IPriceService = Cached( Slow )"),
    ]
    why = [
        "If both classes were registered as `IPriceService`, the decorator's constructor would ask for `IPriceService` and receive **itself**: an endless loop. Registering the inner one by class name breaks the circle.",
        "Both are singletons, so there is one cache and one inner service for the application's lifetime.",
    ]


class S07E4(Sol):
    title = "07 · Solution 4 · AddRepositories"
    goal = "One registration that covers every type"
    module, anchor = "07", "AddRepositories("
    steps = [
        ("typeof(IRepository<>)", "The empty <> means 'for ANY type argument'. This is an open generic registration.", "IRepository<>  ->  InMemoryRepository<>"),
        ("typeof(IRepository<>)", "Someone asks for IRepository<Order>: the container closes the generic and builds InMemoryRepository<Order>.", "IRepository<Order>\n  -> InMemoryRepository<Order>"),
        ("typeof(IRepository<>)", "Someone else asks for IRepository<Customer>: a different, separate instance.", "IRepository<Customer>\n  -> InMemoryRepository<Customer>"),
        ("typeof(IRepository<>)", "Singleton means one per CLOSED type: every user of IRepository<Order> shares the same list.", "one instance per T"),
    ]
    why = [
        "Without open generics you would add one registration line for every entity type, forever.",
        "The non-generic overload `AddSingleton(Type, Type)` is needed because `IRepository<>` without a type argument cannot be written as a generic type parameter.",
        "This works because generics are real at run time in .NET (module 05).",
    ]


class S07E5a(Sol):
    title = "07 · Solution 5 · AddScheduling: mixed lifetimes"
    goal = "A singleton that needs a scoped service"
    module, anchor = "07", "AddScheduling("
    steps = [
        ("UnitOfWorkTracker", "A singleton that records every unit of work ever created (so the tests can look).", "UnitOfWorkTracker  singleton"),
        ("AddScoped<IUnitOfWork", "The unit of work is SCOPED: it is meant to live for one piece of work, then be disposed.", "IUnitOfWork        scoped"),
        ("ReportScheduler", "The scheduler is a SINGLETON: it lives as long as the application.", "ReportScheduler    singleton"),
        ("ReportScheduler", "A singleton must not take a scoped service in its constructor: it would hold on to it forever.", "singleton -> scoped  =  captive dependency"),
    ]
    why = [
        "With `ValidateScopes` switched on (the tests do this) the container refuses to inject a scoped service into a singleton. The error names both services.",
        "The fix is not to change lifetimes until the error goes away. It is to let the singleton create a short-lived scope whenever it needs one. Part 2 shows how.",
    ]


class S07E5b(Sol):
    title = "07 · Solution 5 · ReportScheduler: a scope per run"
    goal = "Traced with one call of RunOnce()"
    module, anchor = "07", "class ReportScheduler("
    steps = [
        ("IServiceScopeFactory", "Instead of the scoped service, inject the factory that can CREATE scopes. It is itself a singleton.", "scopeFactory: safe to keep"),
        ("CreateScope", "Each run opens a fresh scope: a small, short-lived container.", "scope #1 opened"),
        ("GetRequiredService<IUnitOfWork>", "Resolve the scoped service FROM THE SCOPE. It belongs to this scope only.", "unitOfWork = new UnitOfWork\nId = 3f2a..."),
        ("return unitOfWork.Id", "Use it.", "returns 3f2a..."),
        ("using var scope", "'using' disposes the scope when the method ends, and the scope disposes everything it created.", "scope #1 disposed\nunitOfWork.IsDisposed = true"),
        ("CreateScope", "The next RunOnce() gets a new scope and a new unit of work with a different Id.", "scope #2 opened\nId = 9c1b..."),
    ]
    why = [
        "This is exactly what ASP.NET Core does for you on every web request. Background code has no request, so it must create the scope itself (module 14).",
        "Resolving from `scope.ServiceProvider` matters. Resolving from the root container would create an object that is never disposed.",
    ]


class S07E6(Sol):
    title = "07 · Solution 6 · ReplaceWithFake"
    goal = "Traced with a container that already has the real IClock registered"
    module, anchor = "07", "ReplaceWithFake<TService>("
    steps = [
        ("where TService : class", "The constraint is needed because AddSingleton(instance) only accepts reference types.", "TService = IClock\nregistrations: IClock -> SystemClock"),
        ("RemoveAll<TService>", "Remove EVERY existing registration of the service.", "registrations: (IClock removed)"),
        ("AddSingleton(fake)", "Register the object the test built. The container will hand out exactly this instance.", "registrations: IClock -> fake"),
        ("return services", "Return the collection for chaining.", "tests now control the clock"),
    ]
    why = [
        "Adding the fake *without* removing the original also seems to work, because the last registration wins. But `IEnumerable<TService>` would then contain both, real and fake. `RemoveAll` states the intent and avoids that trap.",
        "Registering an **instance** lets the test keep a reference to it and inspect it afterwards.",
        "This helper is what integration tests use to swap the clock, the email sender or an HTTP client (module 11).",
    ]
