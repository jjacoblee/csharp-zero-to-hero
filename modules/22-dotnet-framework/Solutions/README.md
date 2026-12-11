# Solutions explained · 22 · .NET Framework for modern .NET developers

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### Money, part 1: immutable values

*Traced with new Money(10, "EUR") and then WithAmount(15)*

![Line-by-line walkthrough of Money, part 1: immutable values](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
public sealed class Money : IEquatable<Money>
{
    public Money(decimal amount, string currency)
    {
        if (currency == null) throw new ArgumentNullException(nameof(currency));

        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    public string Currency { get; }

    public Money WithAmount(decimal amount)
    {
        return new Money(amount, Currency);
    }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | sealed: nobody can inherit from it, which keeps equality simple. IEquatable promises a typed Equals. |  |
| 5 | Guard first. C# 7.3 has no nullable reference types, so null is checked at run time. | `currency = "EUR": fine` |
| 7–8 | The only place where the values are ever set. | `Amount = 10`<br>`Currency = "EUR"` |
| 11–13 | Get-only properties: no setter exists, not even a private one. | `read-only after construction` |
| 17 | 'Changing' the amount makes a NEW object. The original stays as it was. | `original: 10 EUR`<br>`result:   15 EUR` |

**Why it is written this way**

- This is what `public record Money(decimal Amount, string Currency);` expands to. Knowing the long form lets you read Framework code and appreciate what the short form does.
- An object that can never change can be shared between threads, cached and used as a dictionary key without any defensive copying.
- `WithAmount` is the hand-written version of the `with` expression (`money with { Amount = 15 }`).
- `nameof(currency)` instead of the string `"currency"`: renaming the parameter renames it in the message too.

### Money, part 2: Equals and GetHashCode

*Traced comparing 12.5 EUR with 12.50 EUR, and with null*

![Line-by-line walkthrough of Money, part 2: Equals and GetHashCode](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
public bool Equals(Money other)
{
    if (other is null) return false;
    return Amount == other.Amount && Currency == other.Currency;
}

public override bool Equals(object obj)
{
    return Equals(obj as Money);
}

public override int GetHashCode()
{
    unchecked
    {
        return (Amount.GetHashCode() * 397) ^ Currency.GetHashCode();
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Comparing with nothing is never equal. 'is null' cannot be redirected to our own == operator. | `other = null: false` |
| 4 | Equal when both values are equal. For decimal, 12.5 and 12.50 are the same number. | `12.5 == 12.50: true`<br>`EUR == EUR: true` |
| 9 | The untyped Equals, used by old collections. 'as' gives null for any other type, and null is handled above. | `obj = "12.50 EUR" (a string): false` |
| 14 | Hash arithmetic may overflow. That is fine and expected, so switch overflow checking off here. |  |
| 16 | Mix both hash codes. Multiplying by a prime keeps (a, b) and (b, a) apart. | `same values in, same number out` |

**Why it is written this way**

- The rule that must never break: objects that are equal return the same hash code. A dictionary first looks in the bucket for the hash code and only then calls `Equals`.
- Both parts of the hash come from values that cannot change, so the hash of an object never changes while it sits in a collection.
- `HashCode.Combine(Amount, Currency)` is the modern one-liner. It does not exist on .NET Framework unless the team adds the Microsoft.Bcl.HashCode package.
- `IEquatable<Money>` lets `List<Money>.Contains`, `Dictionary<Money, ...>` and LINQ call the typed method directly, without casting.

### Money, part 3: operators and ToString

*Traced with a == b, null == a, and ToString on a German Windows*

![Line-by-line walkthrough of Money, part 3: operators and ToString](../media/sol1c.gif)

<sub>[Open as a video](../media/sol1c.mp4) to pause on any step.</sub>

```csharp
public static bool operator ==(Money left, Money right)
{
    if (left is null) return right is null;
    return left.Equals(right);
}

public static bool operator !=(Money left, Money right)
{
    return !(left == right);
}

public override string ToString()
{
    return Amount.ToString("0.00", CultureInfo.InvariantCulture) + " " + Currency;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The operator is static, so either side can be null. Two nulls are equal. | `null == a: false`<br>`null == null: true` |
| 4 | Otherwise the instance Equals does the work. One definition of equality, used everywhere. | `a == b: true` |
| 9 | != is defined through ==, so the two can never disagree. | `a != b: false` |
| 14 | Format with a fixed culture: two decimals, always a dot. | `"12.50 EUR" (not "12,50 EUR")` |

**Why it is written this way**

- Inside the operator, `left == null` would call this same operator again, without end. `is null` always means a plain reference check.
- Without the operators, `a == b` on a class compares references and is `false` for two equal `Money` objects, while `a.Equals(b)` is `true`. That mismatch is a classic source of bugs.
- `ToString()` without a culture uses the language of the machine. A log line, a file name or an API payload must not change with the server's regional settings.

## Exercise 2

### Cost

*Traced with a Letter of 50 grams, then a fragile Parcel of 2.5 kg*

![Line-by-line walkthrough of Cost](../media/sol2a.gif)

<sub>[Open as a video](../media/sol2a.mp4) to pause on any step.</sub>

```csharp
public static decimal Cost(object item)
{
    switch (item)
    {
        case null:
            throw new ArgumentNullException(nameof(item));
        case Letter letter when letter.Grams <= 20:
            return 1.00m;
        case Letter _:
            return 2.50m;
        case Parcel parcel when parcel.Fragile:
            return 5.00m + parcel.Kilograms * 3.00m;
        case Parcel parcel:
            return 5.00m + parcel.Kilograms * 2.00m;
        case Pallet pallet:
            return pallet.Boxes * 40.00m;
        default:
            throw new ArgumentException("Cannot ship a " + item.GetType().Name, nameof(item));
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The switch looks at the object itself, case by case from the top. | `item = Letter(50)` |
| 5 | Not null. |  |
| 7 | It is a Letter, so 'letter' is now a typed variable. But the condition is false. | `50 <= 20: false` |
| 9 | Any other Letter. The _ says the variable is not needed. | `returns 2.50` |
| 11 | Second call: a Parcel, and it is fragile. | `item = Parcel(2.5, fragile)` |
| 12 | 5.00 base price plus 3.00 for each kilogram. | `5.00 + 2.5 * 3.00 = 12.50` |
| 17 | Anything that is none of the known types is refused with a message that names it. | `"a string": ArgumentException` |

**Why it is written this way**

- The specific case (`Letter ... when`) is written above the general one (`Letter _`). In the other order the compiler reports that the second case can never run.
- In C# 8 and later the same logic is a switch expression: `item switch { Letter { Grams: <= 20 } => 1.00m, Letter => 2.50m, ... }`. The statement form here does exactly the same on C# 7.3.
- `ArgumentNullException` for null and `ArgumentException` for a wrong type: two different mistakes by the caller, two different exceptions.
- A long `if (item is Letter) ... else if (item is Parcel)` chain with casts is the pre-C# 7 style you will still find. The switch is shorter and the compiler checks it.

### TryParseSize

*Traced with "30x40", then with "30x-4"*

![Line-by-line walkthrough of TryParseSize](../media/sol2b.gif)

<sub>[Open as a video](../media/sol2b.mp4) to pause on any step.</sub>

```csharp
public static bool TryParseSize(string text, out (int Width, int Height) size)
{
    size = (0, 0);
    if (text == null) return false;

    var parts = text.Split('x', 'X');
    if (parts.Length != 2) return false;

    if (!int.TryParse(parts[0], out var width) || width <= 0) return false;
    if (!int.TryParse(parts[1], out var height) || height <= 0) return false;

    size = (width, height);
    return true;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | An out parameter must be set before returning. Setting the failure value first covers every early exit. | `size = (0, 0)` |
| 4 | null is not a size. | `text = "30x40"` |
| 6 | Cut at every x or X. | `parts = ["30", "40"]` |
| 7 | Exactly two parts, or it is not a size. | `2 parts: go on` |
| 9 | int.TryParse is itself a Try method. 'out var width' declares the variable right here. | `width = 30` |
| 10 | The same for the height. | `height = 40` |
| 12 | Success: now set the real result. | `size = (30, 40)` |
| 13 |  | `returns true` |
| 10 | Second call, "30x-4": it parses, but the number is not greater than 0. | `height = -4: return false`<br>`size stays (0, 0)` |

**Why it is written this way**

- The Try pattern is how .NET says "this may fail and that is normal": `int.TryParse`, `Dictionary.TryGetValue`. It costs no exception and forces the caller to look at the `bool`.
- On modern .NET with nullable reference types, returning a nullable result is an alternative. Without them, a `bool` plus `out` is the form the compiler can check.
- The tuple with names (`Width`, `Height`) returns two values without declaring a class for them. Tuples came with C# 7.0 and work on .NET Framework 4.7 and later.
- `||` stops at the first true part, so `width <= 0` is only evaluated when parsing worked.

## Exercise 3

### SettingsReader.Read

*Traced with StoreName = "Corner Shop", PageSize = "25", no Maintenance key*

![Line-by-line walkthrough of SettingsReader.Read](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public static ShopSettings Read(NameValueCollection appSettings,
    ConnectionStringSettingsCollection connectionStrings)
{
    var storeName = appSettings["Shop:StoreName"];
    if (string.IsNullOrWhiteSpace(storeName))
    {
        throw new ConfigurationErrorsException("appSettings key 'Shop:StoreName' is missing.");
    }

    var pageSize = 20;
    var pageSizeText = appSettings["Shop:PageSize"];
    if (pageSizeText != null)
    {
        if (!int.TryParse(pageSizeText, out pageSize) || pageSize < 1 || pageSize > 100)
        {
            throw new ConfigurationErrorsException(
                "appSettings key 'Shop:PageSize' must be a whole number from 1 to 100.");
        }
    }

    var maintenance = false;
    var maintenanceText = appSettings["Shop:Maintenance"];
    if (maintenanceText != null && !bool.TryParse(maintenanceText, out maintenance))
    {
        throw new ConfigurationErrorsException("appSettings key 'Shop:Maintenance' must be true or false.");
    }

    var connection = connectionStrings["Shop"];
    if (connection == null || string.IsNullOrWhiteSpace(connection.ConnectionString))
    {
        throw new ConfigurationErrorsException("Connection string 'Shop' is missing.");
    }

    return new ShopSettings(storeName, pageSize, maintenance, connection.ConnectionString);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | The indexer returns the text, or null when the key is not in the file. | `storeName = "Corner Shop"` |
| 5 | Required: missing or blank stops everything, and the message names the key. | `present: go on` |
| 10 | Optional: begin with the default. | `pageSize = 20` |
| 11 | Read the text. | `pageSizeText = "25"` |
| 12 | Only when the key exists is there something to check. | `key exists` |
| 14 | Convert AND check the range. Any failure is a configuration error. | `pageSize = 25, within 1..100` |
| 21 | The same pattern for the flag: default first. | `maintenance = false` |
| 23 | No such key in the file, so the default stays. | `maintenanceText = null` |
| 28 | Connection strings have their own section and their own collection. | `connection: found` |
| 34 | Everything is converted and valid. From here on the code works with real types. | `ShopSettings(Corner Shop, 25, false, ...)` |

**Why it is written this way**

- All parsing and checking happens once, at start-up, in one method. A wrong value stops the application immediately with a message that names the key, instead of failing in the middle of some request later.
- The method receives the two collections as parameters. Production passes `ConfigurationManager.AppSettings` and `ConfigurationManager.ConnectionStrings`; tests pass collections they built in two lines.
- Present-but-invalid is an error; absent uses the default. Treating a typo like `PageSize = "2O"` as "use the default" would hide the mistake.
- This is the hand-made version of what `IOptions<T>` with validation does in module 08. With the Microsoft.Extensions.Configuration packages, a Framework application can use that directly.

## Exercise 4

### LoadBothAsync

*Traced when the caller blocks on the request thread with .Result*

![Line-by-line walkthrough of LoadBothAsync](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public static async Task<string> LoadBothAsync(Func<Task<string>> first, Func<Task<string>> second)
{
    var a = await first().ConfigureAwait(false);
    var b = await second().ConfigureAwait(false);
    return a + " " + b;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Called on the request thread. The source starts its work and returns a task. | `thread: request thread` |
| 3 | Await WITHOUT capturing the context. The method returns its own unfinished task to the caller... | `caller now blocks in .Result` |
| 3 | ...and when the source is done, the rest continues on a pool thread. The blocked thread is not needed. | `a = "hello"`<br>`thread: pool thread` |
| 4 | The same for the second source. Still no need for the request thread. | `b = "world"`<br>`thread: pool thread` |
| 5 | The task completes. The blocked caller wakes up with the result. | `.Result = "hello world"` |

**Why it is written this way**

- Without `ConfigureAwait(false)`, each continuation is posted to the request's synchronization context, whose only thread is the one sitting in `.Result`. Neither can move: deadlock.
- Library code does not know who calls it. `ConfigureAwait(false)` on every `await` makes it safe for callers that block, and slightly faster for everyone else.
- It belongs on both awaits. If the first task happens to be complete already, no thread switch occurs there, and the second `await` would capture the context.
- In application code (a controller action, a button click handler) you usually keep the default, because the code after the `await` needs the context: `HttpContext.Current`, or the UI.
- ASP.NET Core has no synchronization context, so there `ConfigureAwait(false)` changes nothing. Libraries still use it because they may be called from WinForms, WPF or classic ASP.NET.

## Exercise 5

### ServiceProviderResolver

*The adapter between the web framework's interface and the container*

![Line-by-line walkthrough of ServiceProviderResolver](../media/sol5a.gif)

<sub>[Open as a video](../media/sol5a.mp4) to pause on any step.</sub>

```csharp
public sealed class ServiceProviderResolver : IDependencyResolver
{
    private readonly IServiceProvider _provider;

    public ServiceProviderResolver(IServiceProvider provider)
    {
        if (provider == null) throw new ArgumentNullException(nameof(provider));
        _provider = provider;
    }

    public object GetService(Type serviceType)
    {
        return _provider.GetService(serviceType);
    }

    public IEnumerable<object> GetServices(Type serviceType)
    {
        return _provider.GetServices(serviceType);
    }

    public IDependencyScope BeginScope()
    {
        return new Scope(_provider.CreateScope());
    }

    public void Dispose()
    {
        (_provider as IDisposable)?.Dispose();
    }
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The container, as the standard .NET interface. |  |
| 7 | Guard: an adapter without a container is a programming error. |  |
| 13 | GetService, not GetRequiredService: an unknown type gives null. Exactly what the framework expects. | `IClock -> SystemClock`<br>`INotRegistered -> null` |
| 18 | All registrations of a type. None registered gives an empty sequence, never null. | `INotRegistered -> empty` |
| 23 | The framework calls this once per request. A new container scope is wrapped and handed back. | `request 1 -> scope 1`<br>`request 2 -> scope 2` |
| 28 | At application shutdown: dispose the container, which disposes all its singletons. |  |

**Why it is written this way**

- The framework calls the resolver for dozens of its own types (formatters, binders, activators) and treats `null` as "use my default". An adapter that throws for unknown types breaks the application before the first request.
- This class is the whole integration. Every container has one like it: `AutofacWebApiDependencyResolver`, `UnityDependencyResolver`. Writing it once shows there is no magic in them.
- `IServiceProvider` has no `Dispose`, but the object built by `BuildServiceProvider` implements `IDisposable`. The `as ... ?.` form disposes it when it can be disposed.

### The per-request scope

*Traced over one request: resolve twice, then the request ends*

![Line-by-line walkthrough of The per-request scope](../media/sol5b.gif)

<sub>[Open as a video](../media/sol5b.mp4) to pause on any step.</sub>

```csharp
private sealed class Scope : IDependencyScope
{
    private readonly IServiceScope _scope;

    public Scope(IServiceScope scope)
    {
        _scope = scope;
    }

    public object GetService(Type serviceType)
    {
        return _scope.ServiceProvider.GetService(serviceType);
    }

    public IEnumerable<object> GetServices(Type serviceType)
    {
        return _scope.ServiceProvider.GetServices(serviceType);
    }

    public void Dispose()
    {
        _scope.Dispose();
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | A private nested class: only the resolver can create it. |  |
| 7 | It holds one container scope: the lifetime of one request. | `scope 1` |
| 12 | Resolve from the SCOPE's provider, not the root. Scoped services are created once per scope. | `IOrderRepository -> repository A` |
| 12 | Asked again within the same request: the same object comes back. | `IOrderRepository -> repository A again` |
| 22 | The request ends, the framework disposes the scope, the scope disposes what it created. | `repository A: disposed` |

**Why it is written this way**

- Resolving request services from the root provider would make them live as long as the application. With a database context that means one shared by all users: wrong data, and not thread-safe.
- The scope is where "one per request" physically lives. `AddScoped` only has a meaning because something creates and disposes scopes at the right moments.
- Disposal is the reason for the interface: connections and transactions opened during the request are released when it ends, even if the action threw.

### CompositionRoot.Build

*The one place where the application is wired together*

![Line-by-line walkthrough of CompositionRoot.Build](../media/sol5c.gif)

<sub>[Open as a video](../media/sol5c.mp4) to pause on any step.</sub>

```csharp
public static IDependencyResolver Build()
{
    var services = new ServiceCollection();
    services.AddSingleton<IClock, SystemClock>();
    services.AddScoped<IOrderRepository, InMemoryOrderRepository>();
    services.AddTransient<OrdersController>();

    var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    return new ServiceProviderResolver(provider);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | A list of registrations. Nothing is created yet. | `0 registrations` |
| 4 | One clock for the whole application. | `IClock -> SystemClock (singleton)` |
| 5 | One repository per request. | `IOrderRepository -> InMemoryOrderRepository (scoped)` |
| 6 | A new controller every time one is asked for. | `OrdersController (transient)` |
| 8 | Build the container, and make it an error to take a scoped service from the root. | `container built` |
| 9 | Wrapped in the adapter, ready to be given to the framework. | `IDependencyResolver` |

**Why it is written this way**

- In a real Framework web application this method is called once from `Global.asax` (`Application_Start`) or the OWIN `Startup` class, followed by `config.DependencyResolver = resolver;`.
- Controllers are registered too. Classic ASP.NET does not know how to construct a controller with parameters; with this registration the container does it.
- `ValidateScopes` turns the captive-dependency mistake into an immediate exception. ASP.NET Core switches it on in development automatically; here you ask for it.
- The rest of the code never sees the container. Classes state what they need in their constructor, exactly as in module 07.
