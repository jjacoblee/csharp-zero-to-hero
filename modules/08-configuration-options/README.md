# 08 · Configuration and the options pattern

**Level:** intermediate · **Time:** 2 hours · **Prerequisites:** 07

<!-- real-world:start -->
## Real-world example

**The situation.** The same collector runs in three plants, each with different PLC addresses, poll
intervals and SQL servers. Today there are three copies of the code, each with a few values changed
by hand.

**What goes wrong.** The copies drift: a fix lands in one plant and not the others. A typo in a
setting ("5s" where 5000 was expected) is found only when that code path first runs, at 3 a.m.

**The solved pattern.** **One build, settings in layers, checked at startup.** Defaults ship with
the program; each plant adds a file or environment variables on top. Settings are read into typed
classes and validated when the service starts, so a bad value stops it with a clear message before
it touches a machine. This is how ASP.NET Core and every twelve-factor app is configured. Exercises
1 and 3 bind settings to classes, 2 reads feature flags, 4 validates, and 5 picks up a change
without a restart.

**Interview version:** "What is the difference between `IOptions`, `IOptionsSnapshot` and
`IOptionsMonitor`?"
**Job version:** one build for all three plants, and a typo in plant B's file stops the service at
startup instead of at 3 a.m.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

**Configuration** is everything about your program that changes between places it runs, without
changing the code: which database to talk to, how many times to retry, whether a feature is on.
On your laptop the database is a local file; in production it is a server. Same program,
different settings.

.NET reads settings from several **sources** and stacks them. Later sources override earlier ones:

```mermaid
flowchart LR
    A["appsettings.json<br/>(defaults, in the repo)"] --> B["appsettings.Production.json<br/>(per environment)"]
    B --> C["environment variables<br/>(set by the server)"]
    C --> D["command-line arguments"]
    D --> R["one merged view:<br/>IConfiguration"]
    style R stroke-width:3px
```

All of it ends up as one flat list of **text** keys and values, where a colon marks nesting:
`Smtp:Host = mail.acme.test`, `Smtp:Port = 587`.

Reading `configuration["Smtp:Port"]` everywhere would scatter magic strings through the code and
give you text where you wanted a number. The **options pattern** fixes that: you write a small
class with properties, .NET fills it from a section of the configuration (**binding**), checks it
(**validation**), and your services ask for the typed object.

```mermaid
flowchart LR
    S["section 'Smtp'<br/>Host, Port as text"] -- "Bind" --> O["SmtpOptions<br/>string Host, int Port"]
    O -- "Validate" --> V{"rules pass?"}
    V -- no --> X["app refuses to start<br/>with a clear message"]
    V -- yes --> I["injected as<br/>IOptions&lt;SmtpOptions&gt;"]
```

There are three ways to ask for options, and the difference is *when* the value is read:

| You inject | You get | Use it in |
| --- | --- | --- |
| `IOptions<T>` | the value read once, then never again | anything, when settings do not change at runtime |
| `IOptionsSnapshot<T>` | a fresh read per scope (per web request) | scoped services |
| `IOptionsMonitor<T>` | always the current value, plus change notifications | singletons that must notice changes |

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **configuration** | settings supplied from outside the code |
| **`IConfiguration`** | the merged, read-only view of all settings as text |
| **section** | a branch of the settings tree, e.g. everything under `Smtp` |
| **binding** | copying text settings onto the properties of a class, converting types |
| **options class** | a plain class whose properties are the settings for one feature |
| **validation** | checking the bound values against rules |
| **data annotations** | rule attributes on properties: `[Required]`, `[Range(1, 10)]` |
| **named options** | several instances of one options class, told apart by name |
| **environment variable** | a setting provided by the operating system or hosting platform |
| **secret** | a setting that must not be in the repository: passwords, API keys |
| **reload** | picking up a changed settings file while the app is running |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> There is no `appsettings.json` by default. Settings are in `web.config` / `App.config`
> (`<appSettings>`, `<connectionStrings>`) and are read as strings through `ConfigurationManager`,
> with one transformed file per environment. See [module 22](../22-dotnet-framework/README.md),
> exercise 3. The `Microsoft.Extensions.Configuration` and `Options` packages do run on Framework,
> and some teams adopt them to get exactly what this module teaches.

## The short version, for experienced developers

In Node you read `process.env.SMTP_HOST` (maybe through `zod` or `@nestjs/config`). .NET has a
layered configuration system built in, and a DI-friendly way to hand each class a small,
strongly-typed, **validated** slice of it.

## TypeScript → C#

| Node / NestJS | .NET |
| --- | --- |
| `.env` + `dotenv` | `appsettings.json`, `appsettings.Development.json`, user secrets |
| `process.env.SMTP__HOST` | env var `Smtp__Host` → key `Smtp:Host` (double underscore = `:`) |
| `NODE_ENV` | `ASPNETCORE_ENVIRONMENT` / `DOTNET_ENVIRONMENT` |
| `ConfigService.get('smtp.host')` | `IConfiguration["Smtp:Host"]` |
| `zod.parse(process.env)` at boot | `AddOptions<T>().Bind(...).ValidateDataAnnotations().ValidateOnStart()` |
| `ConfigModule.forFeature(registerAs('smtp', ...))` | `services.Configure<SmtpOptions>(config.GetSection("Smtp"))` |
| inject `ConfigType<typeof smtpConfig>` | inject `IOptions<SmtpOptions>` |

## How configuration is assembled

`WebApplication.CreateBuilder(args)` stacks providers; **later ones override earlier ones, key by key**:

1. `appsettings.json`
2. `appsettings.{Environment}.json`
3. User secrets (Development only: `dotnet user-secrets set "Smtp:Password" "..."`, stored outside the repo)
4. Environment variables
5. Command-line arguments (`--Smtp:Port=2525`)

Everything flattens to case-insensitive string keys with `:` separators. This is why the same
binary runs unchanged in every environment: containers and cloud platforms set env vars, which win.

Secrets never go in `appsettings.json`. Locally: user secrets. In production: environment
variables injected by the platform, or a vault provider (Azure Key Vault, AWS Secrets Manager).

## The options pattern

```csharp
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";
    [Required] public string? Host { get; set; }
    [Range(1, 65535)] public int Port { get; set; } = 25;
}

builder.Services.AddOptions<SmtpOptions>()
    .Bind(builder.Configuration.GetSection(SmtpOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();      // fail at boot, not on the first email at 3 a.m.

public sealed class Mailer(IOptions<SmtpOptions> options) { ... }
```

Why not inject `IConfiguration` everywhere? Magic strings, no validation, no defaults in one
place, and unit tests need a whole configuration object instead of `Options.Create(new SmtpOptions { ... })`.

## Which interface do I inject?

| Interface | Lifetime | Sees changes? | Use for |
| --- | --- | --- | --- |
| `IOptions<T>` | singleton | No, frozen at first read | The default. Settings that need a restart anyway |
| `IOptionsSnapshot<T>` | scoped | Yes, recomputed per request | Per-request consistency. Cannot be injected into singletons |
| `IOptionsMonitor<T>` | singleton | Yes, `CurrentValue` + `OnChange` | Singletons and background services that must react live |

Named options (`Configure<T>("Stripe", ...)`, `monitor.Get("Stripe")`) give several instances of one
settings type: multiple payment providers, tenants, HTTP clients.

## Run it

```bash
dotnet test --project modules/08-configuration-options --filter-namespace "*.Examples"
dotnet test --project modules/08-configuration-options --filter-namespace "*.Tests"
```

## Exercises, step by step

Open `Exercises/Settings.cs`. As in module 07, each exercise has a class to finish and an `AddXxx` registration method at the bottom.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `SmtpOptions` and `AddSmtp`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

The app sends email and needs a mail server host and port. Describe the rules on the options class, then wire it up so the settings are read from the `Smtp` section, checked, and checked **at startup**.

**New ideas you will use**

- `[Required]` and `[Range(min, max)]` are attributes from `System.ComponentModel.DataAnnotations` that describe rules on a property.
- `services.AddOptions<T>()` starts a chain: `.Bind(section)`, `.ValidateDataAnnotations()`, `.ValidateOnStart()`.

**A plan in plain words**

1. Put `[Required]` on `Host` and `[Range(1, 65535)]` on `Port`.
2. In `AddSmtp`, add options for `SmtpOptions`, bind the `"Smtp"` section, enable annotation validation and start-up validation.
3. Register `SmtpSender` as a singleton.

<details>
<summary>Hint 1</summary>

`services.AddOptions<SmtpOptions>().Bind(configuration.GetSection(SmtpOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();`

</details>

**Common mistakes**

- Leaving out `ValidateOnStart()`. Validation then runs the first time something reads the options, which may be hours after deployment.
- Attributes alone do nothing. Without `ValidateDataAnnotations()` nobody looks at them.

**Check it:** `make test M=08 EX=1` &nbsp;·&nbsp; Windows: `.\course test 08 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `FeatureFlags.Read`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

The `Features` section holds on/off switches whose names you do not know in advance. Read them all into a dictionary from flag name to `bool`.

**New ideas you will use**

- `configuration.GetSection("Features").GetChildren()` returns one item per key directly under the section. Each has a `Key` and a `Value` (text, possibly null).
- `bool.TryParse(text, out var value)` returns `false` (and sets `value` to `false`) for text that is not `true` or `false`.

**A plan in plain words**

1. Get the children of the section.
2. Turn them into a dictionary: the key is the child's key, the value is whether its text parses as `true`.

<details>
<summary>Hint 1</summary>

`.ToDictionary(child => child.Key, child => bool.TryParse(child.Value, out var on) && on)`

</details>

**Common mistakes**

- `bool.Parse` throws on `"maybe"`. A typo in a config file should not crash the app here; the spec says it counts as off.
- A missing section is not `null`. `GetSection` always returns a section; it just has no children, which gives the empty dictionary the tests expect.

**Check it:** `make test M=08 EX=2` &nbsp;·&nbsp; Windows: `.\course test 08 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · Named `PaymentOptions`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

The app talks to two payment providers. Both need a base URL and an API key, so they share one options class, but each has its own values. Register both under names, and write a factory method that looks one up by name.

**New ideas you will use**

- `services.Configure<T>(name, section)` binds a section to a **named** instance of `T`.
- `IOptionsMonitor<T>.Get(name)` returns the instance with that name.

**A plan in plain words**

1. In `AddPaymentProviders`, configure `"Stripe"` from `Payments:Stripe` and `"Paypal"` from `Payments:Paypal`.
2. Register `PaymentClientFactory` as a singleton.
3. `Describe(name)` returns `"<name> -> <BaseUrl>"` using `options.Get(name)`.

<details>
<summary>Hint 1</summary>

`services.Configure<PaymentOptions>("Stripe", configuration.GetSection("Payments:Stripe"));`

</details>

**Common mistakes**

- Names are case-sensitive. `Get("stripe")` quietly returns a fresh default instance with an empty `BaseUrl`.

**Check it:** `make test M=08 EX=3` &nbsp;·&nbsp; Windows: `.\course test 08 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · `RetryOptionsValidator`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Some rules involve more than one property: the maximum delay must not be shorter than the base delay. Attributes cannot say that, so write a validator class. It must report **every** broken rule, not only the first.

**New ideas you will use**

- `IValidateOptions<T>` has one method, `Validate(name, options)`, returning `ValidateOptionsResult.Success` or `ValidateOptionsResult.Fail(messages)`.
- Registering the validator in the container is what switches it on.

**A plan in plain words**

1. Make a list for failure messages.
2. Check each rule; add its message (from the exercise comment) when it is broken.
3. Return `Success` if the list is empty, otherwise `Fail(list)`.
4. `AddRetryOptions`: bind section `"Retry"` and register the validator as `IValidateOptions<RetryOptions>`.

<details>
<summary>Hint 1</summary>

`if (options.MaxAttempts is < 1 or > 10) failures.Add("MaxAttempts must be between 1 and 10.");`

</details>

<details>
<summary>Hint 2</summary>

`services.AddSingleton<IValidateOptions<RetryOptions>, RetryOptionsValidator>();`

</details>

**Common mistakes**

- Returning at the first failure. The person fixing the config then needs one deployment per mistake.

**Check it:** `make test M=08 EX=4` &nbsp;·&nbsp; Windows: `.\course test 08 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · `LiveGreeter`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

`LiveGreeter` is a singleton that builds a greeting from a configured text. When the configuration changes while the app runs, the greeting should change too. As given it injects `IOptions<T>`, which reads once and never again. Fix it.

**New ideas you will use**

- `IOptionsMonitor<T>.CurrentValue` always returns the latest bound values.

**A plan in plain words**

1. Change the constructor parameter to `IOptionsMonitor<GreetingOptions>`.
2. Read `options.CurrentValue.Text` inside `Greet`, every time it is called.
3. `AddGreeting`: bind section `"Greeting"`, register `LiveGreeter` as a singleton.

<details>
<summary>Hint 1</summary>

`public string Greet(string name) => $"{options.CurrentValue.Text}, {name}!";`

</details>

**Common mistakes**

- Copying `CurrentValue` into a field in the constructor. You have rebuilt the frozen behaviour by hand.
- Reaching for `IOptionsSnapshot<T>`. It is scoped, and injecting a scoped service into a singleton is the captive dependency from module 07.

**Check it:** `make test M=08 EX=5` &nbsp;·&nbsp; Windows: `.\course test 08 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- Always `ValidateOnStart()`. A misconfigured deployment should fail its health check, not its
  first customer.
- Options classes need a parameterless constructor and settable properties for the binder.
  `init` works; positional records do not bind well.
- Binding is forgiving: a typo in a key is silently ignored. Validation is what catches it.
- Arrays merge by index across providers (`Tags:0`, `Tags:1`), which surprises everyone once.
- Do not read configuration in constructors of static/singleton helpers at type-load time;
  go through DI so tests can supply their own.
- For compile-time-safe, reflection-free binding (trimming, Native AOT) enable the configuration
  binding source generator: `<EnableConfigurationBindingGenerator>true</EnableConfigurationBindingGenerator>`.
