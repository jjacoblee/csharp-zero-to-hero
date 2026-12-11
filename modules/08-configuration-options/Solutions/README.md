# Solutions explained · 08 · Configuration and the options pattern

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### SmtpOptions: a typed settings class

*Traced with the configuration  "Smtp": { "Host": "mail.test", "Port": 2525 }*

![Line-by-line walkthrough of SmtpOptions: a typed settings class](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    [Required]
    public string? Host { get; set; }

    [Range(1, 65535)]
    public int Port { get; set; } = 25;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The name of the configuration section lives next to the class that mirrors it. No magic strings elsewhere. | `SectionName = "Smtp"` |
| 6 | A plain property. Binding fills it from the key Smtp:Host. | `Host = "mail.test"` |
| 5 | The attribute is a rule: this value must be present. It is checked by the validation step. | `Host missing?  -> validation error` |
| 9 | A default value in code applies when the configuration says nothing. | `Port = 2525   (25 if not configured)` |
| 8 | Another rule: a port number outside 1..65535 is rejected. | `Port = 70000  -> validation error` |

**Why it is written this way**

- An options class turns loose text settings into typed, named properties. The rest of the code never parses strings or remembers key names.
- Rules written as attributes sit beside the property they protect, and they produce readable error messages for free.

### AddSmtp: bind, validate, fail early

*What each line of the registration adds*

![Line-by-line walkthrough of AddSmtp: bind, validate, fail early](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
public static IServiceCollection AddSmtp(this IServiceCollection services,
    IConfiguration configuration)
{
    services.AddOptions<SmtpOptions>()
        .Bind(configuration.GetSection(SmtpOptions.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();
    services.AddSingleton<SmtpSender>();
    return services;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Start describing how SmtpOptions gets its values. | `SmtpOptions: (empty)` |
| 5 | Bind copies matching keys of the "Smtp" section onto the properties, converting text to int. | `Host = "mail.test"`<br>`Port = 2525` |
| 6 | Switch on the [Required] and [Range] rules. | `rules: on` |
| 7 | Run the rules when the application STARTS, not when the options are first used. | `bad config = app does not start` |
| 8 | SmtpSender takes IOptions<SmtpOptions> in its constructor and reads .Value. | `Endpoint = "mail.test:2525"` |

**Why it is written this way**

- Without `ValidateOnStart` a missing host is only discovered when the first email is sent, perhaps at night, days after deployment. With it, the deployment itself fails, immediately and visibly.
- `IOptions<T>` is the simplest of the three options interfaces: the values are read once and never change.

## Exercise 2

### FeatureFlags.Read

*Traced with  "Features": { "NewCheckout": "true", "Beta": "maybe" }*

![Line-by-line walkthrough of FeatureFlags.Read](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public static Dictionary<string, bool> Read(IConfiguration configuration)
{
    return configuration.GetSection("Features")
        .GetChildren()
        .ToDictionary(child => child.Key, child => bool.TryParse(child.Value, out var on) && on);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Configuration is a tree of text values. GetSection moves to one branch of it. | `section = Features` |
| 4 | GetChildren lists the entries directly under that branch, whatever they are called. | `children:`<br>`  NewCheckout = "true"`<br>`  Beta = "maybe"` |
| 5 | The key of each child becomes the dictionary key. | `keys: NewCheckout, Beta` |
| 5 | The value is text. TryParse turns "true" into true... | `NewCheckout: true` |
| 5 | ...and for anything unreadable, TryParse returns false, so the flag is simply off. | `Beta: false`<br>`result = { NewCheckout: true, Beta: false }` |

**Why it is written this way**

- The code does not know the flag names in advance. New flags can be added in configuration alone.
- `TryParse(...) && on` makes garbage safe: an unreadable value turns a feature **off**, never on by accident.
- A missing `Features` section yields no children and therefore an empty dictionary. No null checks needed.

## Exercise 3

### AddPaymentProviders

*Two differently configured copies of the same options class*

![Line-by-line walkthrough of AddPaymentProviders](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public static IServiceCollection AddPaymentProviders(this IServiceCollection services,
    IConfiguration configuration)
{
    services.Configure<PaymentOptions>("Stripe", configuration.GetSection("Payments:Stripe"));
    services.Configure<PaymentOptions>("Paypal", configuration.GetSection("Payments:Paypal"));
    services.AddSingleton<PaymentClientFactory>();
    return services;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Configure<T>(name, section) creates a NAMED set of options, filled from its own section. | `PaymentOptions "Stripe"`<br>`  BaseUrl = https://api.stripe.test` |
| 5 | A second named set, same class, different section. | `PaymentOptions "Stripe"`<br>`PaymentOptions "Paypal"`<br>`  BaseUrl = https://api.paypal.test` |
| 6 | The factory takes IOptionsMonitor<PaymentOptions>, which can look options up by name. | `options.Get(name)` |
| 6 | Describe("Stripe") calls options.Get("Stripe") and reads its BaseUrl. | `"Stripe -> https://api.stripe.test"` |

**Why it is written this way**

- Named options avoid `StripeOptions` and `PaypalOptions` classes that would be identical except for their name.
- `IOptions<T>` only knows the unnamed default. `IOptionsMonitor<T>` (or `IOptionsSnapshot<T>`) has `Get(name)`.

## Exercise 4

### RetryOptionsValidator

*Traced with MaxAttempts = 20, BaseDelay = 10 s, MaxDelay = 5 s*

![Line-by-line walkthrough of RetryOptionsValidator](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public sealed class RetryOptionsValidator : IValidateOptions<RetryOptions>
{
    public ValidateOptionsResult Validate(string? name, RetryOptions options)
    {
        var failures = new List<string>();
        if (options.MaxAttempts is < 1 or > 10) failures.Add("MaxAttempts must be between 1 and 10.");
        if (options.MaxDelay < options.BaseDelay) failures.Add("MaxDelay must not be less than BaseDelay.");

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | A validator class is for rules that attributes cannot express, such as comparing two properties. | `options = (20, 10 s, 5 s)` |
| 5 | Collect ALL problems instead of stopping at the first. | `failures = [ ]` |
| 6 | Rule 1: a sensible range. | `failures = ["MaxAttempts must be between 1 and 10."]` |
| 7 | Rule 2 compares two settings with each other: the reason this class exists. | `failures = [ ..., "MaxDelay must not be less than BaseDelay." ]` |
| 9 | No failures: Success. Otherwise Fail with the whole list. | `Fail(2 messages)` |

**Why it is written this way**

- Reporting every problem at once saves the person fixing the configuration from a fix-restart-fix loop.
- The validator is registered as `IValidateOptions<RetryOptions>`; the options system finds and runs every registered validator automatically.
- Validation runs when the options are first read, and the failure surfaces as an `OptionsValidationException` listing the messages.

## Exercise 5

### LiveGreeter

*Traced with Greeting:Text = "Hello", changed to "Hi" while the app runs*

![Line-by-line walkthrough of LiveGreeter](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public sealed class LiveGreeter(IOptionsMonitor<GreetingOptions> options)
{
    public string Greet(string name) => $"{options.CurrentValue.Text}, {name}!";
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The class is a singleton, yet it must notice configuration changes. So it takes the MONITOR, not a fixed copy. | `configured Text = "Hello"` |
| 3 | CurrentValue is read at the moment of each call. | `Greet("Ada") = "Hello, Ada!"` |
| 3 | Someone edits the configuration file. The monitor reloads the options in the background. | `configured Text = "Hi"` |
| 3 | The next call reads CurrentValue again and sees the new text. No restart. | `Greet("Ada") = "Hi, Ada!"` |

**Why it is written this way**

- `IOptions<T>` in a singleton would keep the first value forever. `IOptionsSnapshot<T>` is scoped and cannot be injected into a singleton at all. `IOptionsMonitor<T>` is the one built for this case.
- Do **not** copy `options.CurrentValue` into a field in the constructor: that would freeze it again. Read it where you use it.
