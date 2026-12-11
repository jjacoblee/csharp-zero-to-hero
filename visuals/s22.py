from lib import *


class S22E1a(Sol):
    title = "22 · Solution 1 · Money, part 1: immutable values"
    goal = 'Traced with new Money(10, "EUR") and then WithAmount(15)'
    module, anchor = "22", "public sealed class Money"
    rows = (0, 17)
    steps = [
        ("public sealed class Money", "sealed: nobody can inherit from it, which keeps equality simple. IEquatable promises a typed Equals.", ""),
        ("currency == null", "Guard first. C# 7.3 has no nullable reference types, so null is checked at run time.", 'currency = "EUR": fine'),
        (("Amount = amount", "Currency = currency"), "The only place where the values are ever set.", 'Amount = 10\nCurrency = "EUR"'),
        (("public decimal Amount", "public string Currency"), "Get-only properties: no setter exists, not even a private one.", "read-only after construction"),
        ("return new Money", "'Changing' the amount makes a NEW object. The original stays as it was.", 'original: 10 EUR\nresult:   15 EUR'),
    ]
    why = [
        "This is what `public record Money(decimal Amount, string Currency);` expands to. Knowing the long form lets you read Framework code and appreciate what the short form does.",
        "An object that can never change can be shared between threads, cached and used as a dictionary key without any defensive copying.",
        "`WithAmount` is the hand-written version of the `with` expression (`money with { Amount = 15 }`).",
        "`nameof(currency)` instead of the string `\"currency\"`: renaming the parameter renames it in the message too.",
    ]


class S22E1b(Sol):
    title = "22 · Solution 1 · Money, part 2: Equals and GetHashCode"
    goal = "Traced comparing 12.5 EUR with 12.50 EUR, and with null"
    module, anchor = "22", "public sealed class Money"
    rows = (19, 36)
    steps = [
        ("other is null", "Comparing with nothing is never equal. 'is null' cannot be redirected to our own == operator.", "other = null: false"),
        ("Amount == other.Amount", "Equal when both values are equal. For decimal, 12.5 and 12.50 are the same number.", "12.5 == 12.50: true\nEUR == EUR: true"),
        ("obj as Money", "The untyped Equals, used by old collections. 'as' gives null for any other type, and null is handled above.", 'obj = "12.50 EUR" (a string): false'),
        ("unchecked", "Hash arithmetic may overflow. That is fine and expected, so switch overflow checking off here.", ""),
        ("GetHashCode() * 397", "Mix both hash codes. Multiplying by a prime keeps (a, b) and (b, a) apart.", "same values in, same number out"),
    ]
    why = [
        "The rule that must never break: objects that are equal return the same hash code. A dictionary first looks in the bucket for the hash code and only then calls `Equals`.",
        "Both parts of the hash come from values that cannot change, so the hash of an object never changes while it sits in a collection.",
        "`HashCode.Combine(Amount, Currency)` is the modern one-liner. It does not exist on .NET Framework unless the team adds the Microsoft.Bcl.HashCode package.",
        "`IEquatable<Money>` lets `List<Money>.Contains`, `Dictionary<Money, ...>` and LINQ call the typed method directly, without casting.",
    ]


class S22E1c(Sol):
    title = "22 · Solution 1 · Money, part 3: operators and ToString"
    goal = "Traced with a == b, null == a, and ToString on a German Windows"
    module, anchor = "22", "public sealed class Money"
    rows = (38, 52)
    steps = [
        ("left is null", "The operator is static, so either side can be null. Two nulls are equal.", "null == a: false\nnull == null: true"),
        ("left.Equals(right)", "Otherwise the instance Equals does the work. One definition of equality, used everywhere.", "a == b: true"),
        ("!(left == right)", "!= is defined through ==, so the two can never disagree.", "a != b: false"),
        ("CultureInfo.InvariantCulture", "Format with a fixed culture: two decimals, always a dot.", '"12.50 EUR" (not "12,50 EUR")'),
    ]
    why = [
        "Inside the operator, `left == null` would call this same operator again, without end. `is null` always means a plain reference check.",
        "Without the operators, `a == b` on a class compares references and is `false` for two equal `Money` objects, while `a.Equals(b)` is `true`. That mismatch is a classic source of bugs.",
        "`ToString()` without a culture uses the language of the machine. A log line, a file name or an API payload must not change with the server's regional settings.",
    ]


class S22E2a(Sol):
    title = "22 · Solution 2 · Cost"
    goal = "Traced with a Letter of 50 grams, then a fragile Parcel of 2.5 kg"
    module, anchor = "22", "Cost(object item)"
    steps = [
        ("switch (item)", "The switch looks at the object itself, case by case from the top.", "item = Letter(50)"),
        ("case null", "Not null.", ""),
        ("case Letter letter when", "It is a Letter, so 'letter' is now a typed variable. But the condition is false.", "50 <= 20: false"),
        ("case Letter _", "Any other Letter. The _ says the variable is not needed.", "returns 2.50"),
        ("case Parcel parcel when", "Second call: a Parcel, and it is fragile.", "item = Parcel(2.5, fragile)"),
        ("parcel.Kilograms * 3.00m", "5.00 base price plus 3.00 for each kilogram.", "5.00 + 2.5 * 3.00 = 12.50"),
        ("default", "Anything that is none of the known types is refused with a message that names it.", '"a string": ArgumentException'),
    ]
    why = [
        "The specific case (`Letter ... when`) is written above the general one (`Letter _`). In the other order the compiler reports that the second case can never run.",
        "In C# 8 and later the same logic is a switch expression: `item switch { Letter { Grams: <= 20 } => 1.00m, Letter => 2.50m, ... }`. The statement form here does exactly the same on C# 7.3.",
        "`ArgumentNullException` for null and `ArgumentException` for a wrong type: two different mistakes by the caller, two different exceptions.",
        "A long `if (item is Letter) ... else if (item is Parcel)` chain with casts is the pre-C# 7 style you will still find. The switch is shorter and the compiler checks it.",
    ]


class S22E2b(Sol):
    title = "22 · Solution 2 · TryParseSize"
    goal = 'Traced with "30x40", then with "30x-4"'
    module, anchor = "22", "TryParseSize("
    steps = [
        ("size = (0, 0)", "An out parameter must be set before returning. Setting the failure value first covers every early exit.", "size = (0, 0)"),
        ("text == null", "null is not a size.", 'text = "30x40"'),
        ("Split", "Cut at every x or X.", 'parts = ["30", "40"]'),
        ("parts.Length != 2", "Exactly two parts, or it is not a size.", "2 parts: go on"),
        ("parts[0]", "int.TryParse is itself a Try method. 'out var width' declares the variable right here.", "width = 30"),
        ("parts[1]", "The same for the height.", "height = 40"),
        ("size = (width, height)", "Success: now set the real result.", "size = (30, 40)"),
        ("return true", "", "returns true"),
        ("parts[1]", 'Second call, "30x-4": it parses, but the number is not greater than 0.', "height = -4: return false\nsize stays (0, 0)"),
    ]
    why = [
        "The Try pattern is how .NET says \"this may fail and that is normal\": `int.TryParse`, `Dictionary.TryGetValue`. It costs no exception and forces the caller to look at the `bool`.",
        "On modern .NET with nullable reference types, returning a nullable result is an alternative. Without them, a `bool` plus `out` is the form the compiler can check.",
        "The tuple with names (`Width`, `Height`) returns two values without declaring a class for them. Tuples came with C# 7.0 and work on .NET Framework 4.7 and later.",
        "`||` stops at the first true part, so `width <= 0` is only evaluated when parsing worked.",
    ]


class S22E3(Sol):
    title = "22 · Solution 3 · SettingsReader.Read"
    goal = 'Traced with StoreName = "Corner Shop", PageSize = "25", no Maintenance key'
    module, anchor = "22", "ShopSettings Read("
    steps = [
        ('appSettings["Shop:StoreName"]', "The indexer returns the text, or null when the key is not in the file.", 'storeName = "Corner Shop"'),
        ("IsNullOrWhiteSpace(storeName)", "Required: missing or blank stops everything, and the message names the key.", "present: go on"),
        ("var pageSize = 20", "Optional: begin with the default.", "pageSize = 20"),
        ('appSettings["Shop:PageSize"]', "Read the text.", 'pageSizeText = "25"'),
        ("pageSizeText != null", "Only when the key exists is there something to check.", "key exists"),
        ("int.TryParse(pageSizeText", "Convert AND check the range. Any failure is a configuration error.", "pageSize = 25, within 1..100"),
        ("var maintenance = false", "The same pattern for the flag: default first.", "maintenance = false"),
        ("maintenanceText != null &&", "No such key in the file, so the default stays.", "maintenanceText = null"),
        ('connectionStrings["Shop"]', "Connection strings have their own section and their own collection.", "connection: found"),
        ("return new ShopSettings", "Everything is converted and valid. From here on the code works with real types.", "ShopSettings(Corner Shop, 25, false, ...)"),
    ]
    why = [
        "All parsing and checking happens once, at start-up, in one method. A wrong value stops the application immediately with a message that names the key, instead of failing in the middle of some request later.",
        "The method receives the two collections as parameters. Production passes `ConfigurationManager.AppSettings` and `ConfigurationManager.ConnectionStrings`; tests pass collections they built in two lines.",
        "Present-but-invalid is an error; absent uses the default. Treating a typo like `PageSize = \"2O\"` as \"use the default\" would hide the mistake.",
        "This is the hand-made version of what `IOptions<T>` with validation does in module 08. With the Microsoft.Extensions.Configuration packages, a Framework application can use that directly.",
    ]


class S22E4(Sol):
    title = "22 · Solution 4 · LoadBothAsync"
    goal = "Traced when the caller blocks on the request thread with .Result"
    module, anchor = "22", "LoadBothAsync("
    steps = [
        ("first()", "Called on the request thread. The source starts its work and returns a task.", "thread: request thread"),
        ("first().ConfigureAwait(false)", "Await WITHOUT capturing the context. The method returns its own unfinished task to the caller...", "caller now blocks in .Result"),
        ("first().ConfigureAwait(false)", "...and when the source is done, the rest continues on a pool thread. The blocked thread is not needed.", 'a = "hello"\nthread: pool thread'),
        ("second().ConfigureAwait(false)", "The same for the second source. Still no need for the request thread.", 'b = "world"\nthread: pool thread'),
        ("return", "The task completes. The blocked caller wakes up with the result.", '.Result = "hello world"'),
    ]
    why = [
        "Without `ConfigureAwait(false)`, each continuation is posted to the request's synchronization context, whose only thread is the one sitting in `.Result`. Neither can move: deadlock.",
        "Library code does not know who calls it. `ConfigureAwait(false)` on every `await` makes it safe for callers that block, and slightly faster for everyone else.",
        "It belongs on both awaits. If the first task happens to be complete already, no thread switch occurs there, and the second `await` would capture the context.",
        "In application code (a controller action, a button click handler) you usually keep the default, because the code after the `await` needs the context: `HttpContext.Current`, or the UI.",
        "ASP.NET Core has no synchronization context, so there `ConfigureAwait(false)` changes nothing. Libraries still use it because they may be called from WinForms, WPF or classic ASP.NET.",
    ]


class S22E5a(Sol):
    title = "22 · Solution 5 · ServiceProviderResolver"
    goal = "The adapter between the web framework's interface and the container"
    module, anchor = "22", "public sealed class ServiceProviderResolver"
    rows = (0, 28)
    steps = [
        ("private readonly IServiceProvider", "The container, as the standard .NET interface.", ""),
        ("provider == null", "Guard: an adapter without a container is a programming error.", ""),
        ("_provider.GetService(serviceType)", "GetService, not GetRequiredService: an unknown type gives null. Exactly what the framework expects.", "IClock -> SystemClock\nINotRegistered -> null"),
        ("_provider.GetServices(serviceType)", "All registrations of a type. None registered gives an empty sequence, never null.", "INotRegistered -> empty"),
        ("_provider.CreateScope()", "The framework calls this once per request. A new container scope is wrapped and handed back.", "request 1 -> scope 1\nrequest 2 -> scope 2"),
        ("as IDisposable", "At application shutdown: dispose the container, which disposes all its singletons.", ""),
    ]
    why = [
        "The framework calls the resolver for dozens of its own types (formatters, binders, activators) and treats `null` as \"use my default\". An adapter that throws for unknown types breaks the application before the first request.",
        "This class is the whole integration. Every container has one like it: `AutofacWebApiDependencyResolver`, `UnityDependencyResolver`. Writing it once shows there is no magic in them.",
        "`IServiceProvider` has no `Dispose`, but the object built by `BuildServiceProvider` implements `IDisposable`. The `as ... ?.` form disposes it when it can be disposed.",
    ]


class S22E5b(Sol):
    title = "22 · Solution 5 · The per-request scope"
    goal = "Traced over one request: resolve twice, then the request ends"
    module, anchor = "22", "public sealed class ServiceProviderResolver"
    rows = (30, 53)
    steps = [
        ("private sealed class Scope", "A private nested class: only the resolver can create it.", ""),
        ("_scope = scope", "It holds one container scope: the lifetime of one request.", "scope 1"),
        ("_scope.ServiceProvider.GetService", "Resolve from the SCOPE's provider, not the root. Scoped services are created once per scope.", "IOrderRepository -> repository A"),
        ("_scope.ServiceProvider.GetService", "Asked again within the same request: the same object comes back.", "IOrderRepository -> repository A again"),
        ("_scope.Dispose()", "The request ends, the framework disposes the scope, the scope disposes what it created.", "repository A: disposed"),
    ]
    why = [
        "Resolving request services from the root provider would make them live as long as the application. With a database context that means one shared by all users: wrong data, and not thread-safe.",
        "The scope is where \"one per request\" physically lives. `AddScoped` only has a meaning because something creates and disposes scopes at the right moments.",
        "Disposal is the reason for the interface: connections and transactions opened during the request are released when it ends, even if the action threw.",
    ]


class S22E5c(Sol):
    title = "22 · Solution 5 · CompositionRoot.Build"
    goal = "The one place where the application is wired together"
    module, anchor = "22", "IDependencyResolver Build("
    steps = [
        ("new ServiceCollection", "A list of registrations. Nothing is created yet.", "0 registrations"),
        ("AddSingleton", "One clock for the whole application.", "IClock -> SystemClock (singleton)"),
        ("AddScoped", "One repository per request.", "IOrderRepository -> InMemoryOrderRepository (scoped)"),
        ("AddTransient", "A new controller every time one is asked for.", "OrdersController (transient)"),
        ("ValidateScopes = true", "Build the container, and make it an error to take a scoped service from the root.", "container built"),
        ("return new ServiceProviderResolver", "Wrapped in the adapter, ready to be given to the framework.", "IDependencyResolver"),
    ]
    why = [
        "In a real Framework web application this method is called once from `Global.asax` (`Application_Start`) or the OWIN `Startup` class, followed by `config.DependencyResolver = resolver;`.",
        "Controllers are registered too. Classic ASP.NET does not know how to construct a controller with parameters; with this registration the container does it.",
        "`ValidateScopes` turns the captive-dependency mistake into an immediate exception. ASP.NET Core switches it on in development automatically; here you ask for it.",
        "The rest of the code never sees the container. Classes state what they need in their constructor, exactly as in module 07.",
    ]
