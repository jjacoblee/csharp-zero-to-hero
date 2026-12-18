# 22 · .NET Framework for modern .NET developers

**Level:** intermediate · **Time:** 3–4 hours · **Prerequisites:** 01, 02, 04, 07, 08

> **Who this is for:** your job is on the classic, Windows-only **.NET Framework** (4.x), and the
> rest of this course was written for modern .NET. This module is the bridge: what is the same,
> what is different, and how the ideas from the other modules look in a Framework code base.
> Every affected module also has a short box called "On .NET Framework" that points back here.

<!-- real-world:start -->
## Real-world example

**The situation.** The plant code is .NET Framework 4.8 in Visual Studio, and every tutorial, answer
and library sample you find is written for .NET 10.

**What goes wrong.** You copy a record, a switch expression or `builder.Services`, and it does not
compile. Worse, you copy `.Result` from an old answer into an ASP.NET page, and the page hangs
forever: the classic deadlock on Framework's request thread.

**The solved pattern.** **Know the old spelling of each new idea, and the one rule that prevents the
deadlock.** Every modern feature has a C# 7.3 equivalent. Library code uses `ConfigureAwait(false)`.
Settings come from `ConfigurationManager`. Dependency injection works with a small composition root
of your own. Exercise 1 writes a record by hand, 2 uses the older patterns, 3 reads Framework
settings, 4 is the deadlock-free library call, and 5 is the composition root.

**Interview version:** "What is new in the latest C# version?"
**Job version:** ship correct code on the framework your plant actually runs, and know what changes
when it moves.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

There are two things called ".NET", and they are different products:

```mermaid
flowchart LR
    subgraph FX[".NET Framework  (2002 to today)"]
        direction TB
        F1["versions 1.0 ... 4.8.1<br/>4.8.1 is the last one"]
        F2["Windows only<br/>installed WITH Windows"]
        F3["ASP.NET MVC 5, Web API 2,<br/>WebForms, WCF, WinForms, WPF"]
    end
    subgraph CORE["modern .NET  (2016 to today)"]
        direction TB
        C1[".NET Core 1 ... 3.1,<br/>then .NET 5, 6, 8, 10"]
        C2["Windows, Linux, macOS<br/>shipped WITH your app"]
        C3["ASP.NET Core, minimal APIs,<br/>EF Core, containers"]
    end
    FX -- "same language family, same ideas,<br/>different libraries and tooling" --- CORE
```

- **.NET Framework** is the original. It is part of Windows. It still gets security fixes and it
  will run for many years, but it gets **no new features**. A huge amount of business software
  runs on it, especially in companies that have been building on Microsoft for a long time.
- **Modern .NET** (first called ".NET Core") is a rewrite: open source, cross-platform, much
  faster, with a new version every November. Everything new happens here.

The **C# language** is shared, but the Framework's compiler support stopped at **C# 7.3** (2018).
The base class library is about 90% the same: `string`, `List<T>`, LINQ, `Task`, `async`/`await`
all work the way modules 01 to 06 taught them. What differs is everything around the core:

```mermaid
flowchart TB
    subgraph same["Carries over unchanged"]
        direction LR
        S1["C# up to 7.3"] --- S2["collections, LINQ"] --- S3["async / await"] --- S4["generics, delegates"] --- S5["ADO.NET, Dapper"] --- S6["design principles"]
    end
    subgraph diff["Looks different on .NET Framework"]
        direction LR
        D1["web: MVC 5 / Web API 2<br/>on IIS and System.Web"] --- D2["config: web.config<br/>(XML)"] --- D3["DI: bring your<br/>own container"] --- D4["data: EF6"] --- D5["projects: big XML<br/>.csproj, packages.config"]
    end
    same --> diff
```

**This module's code is the real thing.** It is compiled as C# 7.3. On Windows, every test and
example runs twice: once on .NET Framework 4.8 and once on .NET 10. That is also the single most
useful fact to take away: plain, careful C# runs on both.

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| .NET Framework | The original, Windows-only .NET. Version 4.8.1 is the last. Often called "full framework" or "netfx" |
| .NET (Core) | The modern, cross-platform .NET: .NET Core 1 to 3.1, then .NET 5 and later |
| .NET Standard | A list of APIs that both worlds have. A library built for ".NET Standard 2.0" runs on both |
| target framework | What a project is compiled for: `net48` is Framework 4.8, `net10.0` is .NET 10 |
| CLR | The Common Language Runtime: the engine that runs compiled C# on .NET Framework |
| IIS | Internet Information Services: the Windows web server that hosts Framework web apps |
| `System.Web` | The big library at the heart of classic ASP.NET. It exists only on .NET Framework |
| `web.config` / `App.config` | The XML configuration file of a Framework web app / of any other Framework program |
| `Global.asax` | The file with the start-up code of a classic ASP.NET application |
| GAC | Global Assembly Cache: one machine-wide folder of shared libraries. Gone in modern .NET |
| binding redirect | A line in the config file that says "when someone asks for version 1 of this library, give them version 2" |
| `packages.config` | The old way to list NuGet packages, in a separate XML file |
| SDK-style project | The short modern `.csproj` format. Framework projects can use it too, but old ones do not |
| synchronization context | An object that decides on which thread the code after an `await` continues |
| composition root | The one place where an application creates and wires together its objects |
| polyfill | A small piece of code that adds a missing newer feature to an older platform |
<!-- plain-words:end -->

## What you need

Nothing new on Windows. .NET Framework 4.8 is part of Windows 10 and 11, and the .NET SDK you
already have can build for it (this project pulls the needed reference files from NuGet).

```bash
make test M=22          # Windows: .\course test 22
```

On Windows the output lists the test program twice, for example
`M22.NetFramework.exe (net48|x64)` and `M22.NetFramework.dll (net10.0|x64)`. On macOS and Linux
only the .NET 10 run happens, because .NET Framework does not exist there.

For real Framework work you will use **Visual Studio** (the full IDE, not VS Code): classic
ASP.NET projects, their designers and IIS Express integration only work there. A Visual Studio
Enterprise subscription adds tools that matter on old code bases: IntelliTrace (step backwards
through a recorded run), Live Unit Testing, code coverage and architecture validation.

## The short version, for experienced developers

- `net48` (or `net481`) is the target. C# 7.3 is the supported language level. The BCL is close
  to .NET Standard 2.0 plus Windows-specific parts.
- No `Microsoft.AspNetCore.*`. Web is `System.Web` + IIS: MVC 5, Web API 2, WebForms, or OWIN
  (Katana) as a middleware-like pipeline. Services are often WCF.
- No host builder by default. Configuration is `web.config` + `ConfigurationManager`; DI is a
  container you add (Autofac, Unity, Ninject, Simple Injector, or
  `Microsoft.Extensions.DependencyInjection` behind an adapter).
- The `Microsoft.Extensions.*` packages (DI, Logging, Configuration, Options, Http) target
  .NET Framework 4.6.2 and .NET Standard 2.0, so most of modules 07, 08, 12 and 13 can be used
  on Framework by wiring them up yourself.
- Classic ASP.NET, WinForms and WPF have a `SynchronizationContext`. `.Result` / `.Wait()` on
  the request or UI thread deadlocks. Library code uses `ConfigureAwait(false)`.
- EF6, not EF Core. `System.Data.SqlClient` is built in; `Microsoft.Data.SqlClient` and Dapper
  work too.
- Deployment is IIS (Web Deploy, MSI, xcopy) or a Windows service. No Linux containers.

## Which C# can I write?

The compiler in Visual Studio understands the newest C#, but a Framework project defaults to
C# 7.3 and Microsoft supports only that combination. The reason: many newer features need help
from the runtime or from types that .NET Framework does not have.

| C# | Year | Feature | On .NET Framework |
| --- | --- | --- | --- |
| 5 | 2012 | `async` / `await` | yes |
| 6 | 2015 | `?.`, `$"..."`, `nameof`, `=>` members, auto-property initializers | yes |
| 7.0 – 7.3 | 2017–18 | tuples, `out var`, pattern matching with `is` and `switch`/`when`, local functions, `in` parameters | yes (7.3 is the default) |
| 8 | 2019 | nullable reference types, switch expressions, `using var`, `??=`, ranges, `await foreach`, default interface methods | not supported. Some compile if you force `LangVersion`; default interface methods and ranges cannot work |
| 9 | 2020 | records, `init`, `is not`, `new()` | not supported. Records and `init` need a polyfill type |
| 10 – 14 | 2021–25 | file-scoped namespaces, global usings, `required`, raw strings, primary constructors, collection expressions | not supported. Several are compiler-only and happen to work when forced |

Some teams set `<LangVersion>latest</LangVersion>` in a Framework project and add polyfill
packages (for example PolySharp) to get records and nullable annotations. It works more often than
not, but it is unsupported, so **ask what your team's rule is before you use a newer feature.**
This module stays strictly on 7.3 so that everything in it is safe everywhere.

## Modern .NET → .NET Framework, topic by topic

| Topic (module) | Modern .NET | .NET Framework |
| --- | --- | --- |
| Project file | short SDK-style `.csproj`, `PackageReference` | long XML `.csproj` listing every file, `packages.config`, `AssemblyInfo.cs` |
| Build and run | `dotnet build`, `dotnet run` | Visual Studio or `msbuild`; `nuget restore` |
| Start-up (07, 09) | `Program.cs` with `WebApplication.CreateBuilder` | `Global.asax` `Application_Start`, or an OWIN `Startup` class |
| DI (07) | built in | a container you add, plugged in through `DependencyResolver` (exercise 5) |
| Configuration (08) | `appsettings.json`, environment variables, `IOptions<T>` | `web.config` `<appSettings>` and `<connectionStrings>`, `ConfigurationManager` (exercise 3), config transforms per environment |
| Web (09) | minimal APIs, controllers, middleware | MVC 5 and Web API 2 controllers, filters, `HttpModule` / `HttpHandler`, OWIN middleware |
| Request data | `HttpContext` injected | `HttpContext.Current`, a static tied to the request thread |
| Data (10, 21) | EF Core, `Microsoft.Data.SqlClient` | EF6, `System.Data.SqlClient`; ADO.NET and Dapper are the same |
| Tests (11) | xUnit, `WebApplicationFactory` | xUnit, NUnit or MSTest; no in-memory test server for `System.Web` |
| Logging (12) | `ILogger<T>`, OpenTelemetry | log4net, NLog or Serilog; `ILogger<T>` if the team added it |
| HTTP calls (13) | `IHttpClientFactory`, resilience handlers | one shared static `HttpClient`, Polly; or `IHttpClientFactory` from the package |
| Background work (14) | `BackgroundService` | Windows services, Hangfire, Quartz.NET, scheduled tasks |
| Performance (15) | `Span<T>` everywhere, tiered JIT | `Span<T>` only through the `System.Memory` package, and slower |
| Security (19) | JWT bearer middleware, policies | OWIN security middleware, Forms or Windows authentication, `[Authorize]` |
| Deployment (20) | containers, Kestrel, health checks | IIS application pools, Web Deploy, Windows services |

## Three Framework ideas with no modern equivalent

**1. IIS and the application pool.** Your web app does not start itself. IIS loads it into a
worker process (`w3wp.exe`) on the first request and may recycle it at any time: on a schedule,
when idle, or when `web.config` changes. Anything kept in memory (caches, static fields,
in-process session state, background threads) disappears on a recycle.

```mermaid
sequenceDiagram
    participant B as Browser
    participant I as IIS
    participant W as worker process (w3wp.exe)
    participant A as your app
    B->>I: GET /orders
    I->>W: start it if it is not running
    W->>A: Application_Start (once)
    W->>A: modules: authentication, session, ...
    A->>A: route, create controller, run action
    A-->>B: response
    Note over I,W: later: idle timeout, schedule or a web.config edit<br/>recycles the worker. Everything in memory is gone
```

**2. Binding redirects.** On Framework, every library has a strong version, and a library
compiled against `Newtonsoft.Json` 9 does not automatically accept version 13. A
`<bindingRedirect>` in `web.config` tells the runtime to use one version for everyone. The error
you will meet sooner or later, "Could not load file or assembly ... The located assembly's
manifest definition does not match the assembly reference", is almost always a missing or wrong
redirect.

**3. `HttpContext.Current`.** Classic ASP.NET keeps the current request in a static property that
only works on the request's own thread. It is `null` on a thread-pool thread and after an
`await ... ConfigureAwait(false)`. This is one reason old code is nervous about async.

## Run it

```bash
make examples M=22     # Windows: .\course examples 22    the tour in Examples/FrameworkTour.cs
make test M=22         # Windows: .\course test 22        your exercises
make solutions M=22    # Windows: .\course solutions 22   the reference solutions
```

Read `Examples/FrameworkTour.cs` first. It shows what C# 7.3 can and cannot do, how
`ConfigurationManager` behaves, and the classic deadlock with its two cures.

## Exercises, step by step

The files are in `Exercises/`. Everything here must be C# 7.3: if you use a newer feature by
habit, the compiler stops you with "Feature ... is not available in C# 7.3", which is exactly the
feedback you would get at work.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · A record by hand: `Money`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

In modern C# a small immutable value type is one line: `public record Money(decimal Amount, string Currency);`. Records came with C# 9. In a Framework code base you write out what the compiler would have generated, and you will read hundreds of classes like it. File: `Exercises/Money.cs`.

**New ideas you will use**

- A get-only property (`public decimal Amount { get; }`) can be set in the constructor and nowhere else. That is immutability in C# 7.3.
- By default two objects are equal only if they are the same object. **Value equality** means overriding `Equals` and `GetHashCode`, and usually `==` and `!=`.
- `IEquatable<Money>` adds a typed `Equals(Money other)` that collections prefer.
- Two equal objects must return the same hash code, or dictionaries and hash sets lose them.

**A plan in plain words**

1. Constructor: throw `ArgumentNullException` for a null currency, then set the two properties.
2. `WithAmount`: return a new `Money` with the new amount and the old currency.
3. `Equals(Money other)`: false for null, otherwise compare amount and currency.
4. `Equals(object obj)`: forward to the typed one with `obj as Money`.
5. `GetHashCode`: combine the hash codes of both values.
6. `==`: handle null on the left yourself, then use `Equals`. `!=` is the opposite of `==`.
7. `ToString`: format the amount with `"0.00"` and `CultureInfo.InvariantCulture`.

<details>
<summary>Hint 1</summary>

Inside `Equals` and `==`, test for null with `other is null`. Writing `other == null` there calls your own `==` operator, which calls `Equals`, which calls `==` ... until the stack overflows.

</details>

<details>
<summary>Hint 2</summary>

There is no `HashCode.Combine` on .NET Framework. The classic recipe:

```csharp
unchecked
{
    return (Amount.GetHashCode() * 397) ^ Currency.GetHashCode();
}
```

</details>

<details>
<summary>Hint 3</summary>

`Amount.ToString("0.00", CultureInfo.InvariantCulture) + " " + Currency`

</details>

**Common mistakes**

- Overriding `Equals` without `GetHashCode`. The compiler warns, and the dictionary test fails: equal keys land in different buckets.
- A public setter "because it is easier". Then the hash code of an object can change while it sits in a dictionary.
- `ToString()` without a culture. On a German Windows it prints `12,50`.
- Reaching for `record`, `init` or `is not null`. The compiler says they are not available in C# 7.3.

**Check it:** `make test M=22 EX=1` &nbsp;·&nbsp; Windows: `.\course test 22 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · Patterns and the Try pattern: `Cost` and `TryParseSize`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Two everyday Framework idioms. `Cost` decides by the type of an object, which newer C# does with a switch expression and 7.3 does with a switch statement. `TryParseSize` reports failure without an exception, the convention you know from `int.TryParse`. File: `Exercises/Shipping.cs`.

**New ideas you will use**

- `switch (item) { case Letter letter when letter.Grams <= 20: ... }`: a **type pattern** gives you a typed variable, and `when` adds a condition.
- Cases are tried from top to bottom, so the more specific case comes first.
- `case null:` matches null; `default:` matches whatever is left.
- An `out` parameter must be assigned on every path before the method returns.
- A tuple type as the `out` parameter, `out (int Width, int Height) size`, returns two values with names (C# 7.0).

**A plan in plain words**

1. `Cost`: write the `switch` with the cases in the order of the table in the exercise comment, each ending in `return` or `throw`.
2. `TryParseSize`: first set `size = (0, 0)`, so every early `return false` is already correct.
3. Return false for null. Split the text on `x` and `X`. Not exactly two parts: false.
4. Parse each part with `int.TryParse(part, out var number)`. Not a number, or not greater than 0: false.
5. Otherwise set `size = (width, height)` and return true.

<details>
<summary>Hint 1</summary>

`case Letter _: return 2.50m;` The `_` says "a Letter, and I do not need the variable".

</details>

<details>
<summary>Hint 2</summary>

`var parts = text.Split('x', 'X');`

</details>

<details>
<summary>Hint 3</summary>

`if (!int.TryParse(parts[0], out var width) || width <= 0) return false;`

</details>

**Common mistakes**

- Putting `case Parcel parcel:` above `case Parcel parcel when parcel.Fragile:`. The compiler reports that the second case can never be reached.
- Throwing `ArgumentException` for null too. `ArgumentNullException` is the precise one, and callers and tests tell them apart.
- A `Try...` method that throws on bad input. Its whole promise is: never throws for bad input, returns false.
- Leaving the `out` value half-set on failure. Callers do read it even when they should not.

**Check it:** `make test M=22 EX=2` &nbsp;·&nbsp; Windows: `.\course test 22 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · Configuration the Framework way: `SettingsReader.Read`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

There is no `appsettings.json` and no options binding on a classic Framework app. Settings live in the XML file `web.config` (or `App.config`, see the one in this folder) and arrive as strings through `ConfigurationManager`. A good code base converts and validates them in **one** place at start-up and hands the rest of the code a typed object. You write that place. File: `Exercises/Settings.cs`.

**New ideas you will use**

- `ConfigurationManager.AppSettings` is a `NameValueCollection`: `appSettings["key"]` returns the string, or `null` when the key does not exist.
- `ConfigurationManager.ConnectionStrings["Shop"]` returns a `ConnectionStringSettings` object (or null) with a `.ConnectionString` property.
- `ConfigurationErrorsException` is the standard exception for "the configuration is wrong".
- Your method takes the two collections as parameters instead of reading `ConfigurationManager` itself. That makes it testable with hand-made collections.

**A plan in plain words**

1. Read `Shop:StoreName`. Missing or blank: throw, with the key in the message.
2. Start `pageSize` at the default 20. If the key exists, parse it with `int.TryParse` and check the range 1 to 100. Bad: throw.
3. Start `maintenance` at false. If the key exists, parse it with `bool.TryParse`. Bad: throw.
4. Look up the connection string named `Shop`. Missing or blank: throw.
5. Return a new `ShopSettings` with the four values.

<details>
<summary>Hint 1</summary>

`var pageSizeText = appSettings["Shop:PageSize"]; if (pageSizeText != null) { ... }` A key that is present but empty must be an error, so test for `null`, not for "null or empty".

</details>

<details>
<summary>Hint 2</summary>

`throw new ConfigurationErrorsException("appSettings key 'Shop:PageSize' must be a whole number from 1 to 100.");`

</details>

<details>
<summary>Hint 3</summary>

`var connection = connectionStrings["Shop"]; if (connection == null || string.IsNullOrWhiteSpace(connection.ConnectionString)) throw ...`

</details>

**Common mistakes**

- `int.Parse(ConfigurationManager.AppSettings["PageSize"])` scattered through the code. A typo in the key gives a `NullReferenceException` or `FormatException` somewhere deep in a request, hours after deployment.
- An error message without the key. The person who has to fix production at night needs to know which line of the XML is wrong.
- Silently falling back to the default when the value is present but invalid. A wrong setting should stop the start-up, not hide.
- Reading `ConfigurationManager` statically inside business classes. They become impossible to test without a config file.

**Check it:** `make test M=22 EX=3` &nbsp;·&nbsp; Windows: `.\course test 22 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · Library code that cannot deadlock: `LoadBothAsync`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

The most famous bug of the Framework era. Classic ASP.NET, WinForms and WPF continue an `await` on the original thread. Old code often calls an async method and blocks on it with `.Result`. The blocked thread waits for the method; the method waits for the blocked thread. Nothing ever moves again. You write the library side so that it cannot happen. File: `Exercises/Library.cs`.

**New ideas you will use**

- After an `await`, the rest of the method is scheduled through the current **synchronization context**, if there is one. In classic ASP.NET that means "back on the request thread".
- `await task.ConfigureAwait(false)` says: I do not need the original thread; continue on any free thread.
- It applies to that one `await`. Every `await` in the method needs it.
- ASP.NET Core has no synchronization context, which is why module 04 never needed this.

**A plan in plain words**

1. Call `first()` and await its task with `ConfigureAwait(false)`.
2. Then call `second()` and await it the same way. One after the other, not both at once.
3. Return the two strings joined by a space.

<details>
<summary>Hint 1</summary>

`var a = await first().ConfigureAwait(false);`

</details>

<details>
<summary>Hint 2</summary>

If only the first `await` has it, the test usually still passes, because after the first one you are already off the request thread. "Usually" is the problem: if `first()` happens to be finished already, no thread switch occurs and the second `await` captures the context. Put it on both.

</details>

**Common mistakes**

- Starting both tasks first and awaiting them afterwards. That runs them in parallel; the test checks they run in sequence.
- Thinking `ConfigureAwait(false)` makes blocking fine. The caller still wastes a thread. The real cure in application code is to be async all the way and never call `.Result` or `.Wait()`.
- Using `ConfigureAwait(false)` in code that needs the context afterwards, such as a WinForms event handler that updates a label, or classic ASP.NET code that reads `HttpContext.Current`.
- Wrapping it in `Task.Run(...).Result` to "fix" the deadlock. It works and costs two threads per request.

**Check it:** `make test M=22 EX=4` &nbsp;·&nbsp; Windows: `.\course test 22 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · Dependency injection without a built-in container: `ServiceProviderResolver` and `CompositionRoot`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Module 07 used the container that ASP.NET Core brings along. Classic ASP.NET has none. It has a hook instead: you give the framework an object that implements `IDependencyResolver`, and the framework asks it for every controller. Each container (Autofac, Unity, Ninject...) ships such an adapter. Here you write one for `Microsoft.Extensions.DependencyInjection`, which lets a Framework application use everything module 07 taught. Files: `Exercises/Resolver.cs`, and the interfaces in `Support/WebApiShapes.cs`.

**New ideas you will use**

- `IServiceProvider.GetService(type)` returns `null` for an unknown type. `GetRequiredService` throws. The resolver contract wants null.
- `provider.GetServices(type)` returns all registrations of a type, or an empty sequence.
- `provider.CreateScope()` starts a scope. Scoped services live until that scope is disposed. The web framework calls `BeginScope()` once per request.
- A **composition root** is the single method that registers everything and builds the container.
- `BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true })` makes it an error to resolve a scoped service outside a scope.

**A plan in plain words**

1. Resolver constructor: refuse null, keep the provider in a field.
2. `GetService` and `GetServices`: forward to the provider.
3. `BeginScope`: create a scope and wrap it in a small private class that implements `IDependencyScope` over `scope.ServiceProvider`.
4. That class disposes the scope in its `Dispose`. The resolver's own `Dispose` disposes the provider, if it is disposable.
5. `CompositionRoot.Build`: a `ServiceCollection` with the three registrations (singleton, scoped, transient), built with scope validation, wrapped in your resolver.

<details>
<summary>Hint 1</summary>

`public IDependencyScope BeginScope() { return new Scope(_provider.CreateScope()); }`

</details>

<details>
<summary>Hint 2</summary>

The private class:

```csharp
private sealed class Scope : IDependencyScope
{
    private readonly IServiceScope _scope;
    public Scope(IServiceScope scope) { _scope = scope; }
    public object GetService(Type serviceType) { return _scope.ServiceProvider.GetService(serviceType); }
    // GetServices and Dispose in the same way
}
```

</details>

<details>
<summary>Hint 3</summary>

`(_provider as IDisposable)?.Dispose();` The `IServiceProvider` interface has no `Dispose`, but the object that `BuildServiceProvider` returns is disposable.

</details>

**Common mistakes**

- Using `GetRequiredService`. The framework asks the resolver for many of its own internal types and expects null for "use your default". An exception there breaks the whole application at start-up.
- Answering scope requests from the root provider. Every "per request" service then lives for the whole application: the captive dependency of module 07, and with EF it means one `DbContext` shared by all users.
- Forgetting to dispose the scope. Database connections leak, one per request.
- Calling the container from business code (`resolver.GetService(...)` inside a class). That is the service locator anti-pattern. Only the framework calls the resolver; your classes get their dependencies through the constructor.

**Check it:** `make test M=22 EX=5` &nbsp;·&nbsp; Windows: `.\course test 22 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- **.NET Framework is supported, not dead, and not the future.** It gets security fixes for as
  long as the Windows version it ships with is supported. Nobody should rewrite a working system
  for fashion, and nobody should start a new system on it.
- **Write Framework code so that it can move.** Keep business logic in class libraries that
  target `netstandard2.0`, free of `System.Web` and `HttpContext.Current`. Those libraries run on
  both runtimes today and are the part of a migration that costs nothing later.
- **The usual migration path is incremental**: put a modern ASP.NET Core application in front
  of the old one as a reverse proxy (YARP) and move endpoint by endpoint, sharing the
  `netstandard2.0` libraries. Microsoft's upgrade tooling helps with project files; `System.Web`,
  WCF server code and WebForms are the hard parts.
- **Sync over async is the number one production incident** on classic ASP.NET: `.Result`,
  `.Wait()` and `GetAwaiter().GetResult()` on the request thread. Be async from the controller
  action down, and use `ConfigureAwait(false)` in every library.
- **`async void` is only for event handlers.** Anywhere else an exception in it takes down the
  whole worker process, and on Framework that means every user of the site.
- **`HttpClient`**: one shared instance per target, never `new HttpClient()` per call (socket
  exhaustion). On Framework also check `ServicePointManager.DefaultConnectionLimit` (the default
  is 2 connections per host outside ASP.NET) and that TLS 1.2 or newer is enabled.
- **Secrets do not belong in `web.config` in source control.** Use config transforms with
  values injected by the deployment pipeline, the `configSource` attribute pointing to a file
  outside the repository, or the Configuration Builders package to pull from environment
  variables or a vault.
- **Know the application pool settings**: identity (which Windows account runs the code),
  recycling, idle timeout, 32 or 64 bit. "It works on my machine" on Framework is very often a
  difference in one of these.
- **Session state and in-memory caches** tie users to one server and vanish on a recycle. Prefer
  a distributed cache or the database for anything that must survive.
- **Prefer SDK-style project files and `PackageReference`** for class libraries even on
  Framework. They work, they are a tenth of the size, and they end most merge conflicts in
  `.csproj` files. Classic ASP.NET web projects are the exception that must stay in the old format.
