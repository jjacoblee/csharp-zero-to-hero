using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace M08.Configuration.Solutions;

// ---------------------------------------------------------------------------------------------
// EXERCISE 1: Validated options.
//   a) Annotate SmtpOptions: Host is required; Port must be between 1 and 65535.
//   b) AddSmtp binds the "Smtp" section to SmtpOptions, turns on data-annotation validation and
//      validation at startup, and registers SmtpSender (singleton).
//   Hint: services.AddOptions<T>().Bind(...).ValidateDataAnnotations().ValidateOnStart()
// ---------------------------------------------------------------------------------------------
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    [Required]
    public string? Host { get; set; }

    [Range(1, 65535)]
    public int Port { get; set; } = 25;
}

public sealed class SmtpSender(IOptions<SmtpOptions> options)
{
    public string Endpoint => $"{options.Value.Host}:{options.Value.Port}";
}

public static class FeatureFlags
{
    // EXERCISE 2: Read every child of the "Features" section into a dictionary.
    //   { "Features": { "NewCheckout": "true", "DarkMode": "false" } } -> { NewCheckout: true, DarkMode: false }
    //   Values that are not valid booleans count as false. A missing section gives an empty dictionary.
    //   Hint: GetSection(...).GetChildren().
    public static Dictionary<string, bool> Read(IConfiguration configuration)
    {
        return configuration.GetSection("Features")
            .GetChildren()
            .ToDictionary(child => child.Key, child => bool.TryParse(child.Value, out var on) && on);
    }
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 3: Named options: one options TYPE, several named instances.
//   a) AddPaymentProviders configures PaymentOptions named "Stripe" from section "Payments:Stripe"
//      and named "Paypal" from "Payments:Paypal", and registers PaymentClientFactory (singleton).
//   b) PaymentClientFactory.Describe(name) returns "<name> -> <BaseUrl>" for that named instance.
//   Hint: services.Configure<T>(name, section) and IOptionsMonitor<T>.Get(name).
// ---------------------------------------------------------------------------------------------
public sealed class PaymentOptions
{
    public string BaseUrl { get; set; } = "";
    public string ApiKey { get; set; } = "";
}

public sealed class PaymentClientFactory(IOptionsMonitor<PaymentOptions> options)
{
    public string Describe(string name) => $"{name} -> {options.Get(name).BaseUrl}";
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 4: Cross-property validation with IValidateOptions<T>.
//   Rules (report ALL violated rules, not just the first):
//     - MaxAttempts must be between 1 and 10  -> "MaxAttempts must be between 1 and 10."
//     - MaxDelay must be >= BaseDelay         -> "MaxDelay must not be less than BaseDelay."
//   AddRetryOptions binds section "Retry" and registers the validator.
// ---------------------------------------------------------------------------------------------
public sealed class RetryOptions
{
    public int MaxAttempts { get; set; } = 3;
    public TimeSpan BaseDelay { get; set; } = TimeSpan.FromSeconds(1);
    public TimeSpan MaxDelay { get; set; } = TimeSpan.FromSeconds(30);
}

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

// ---------------------------------------------------------------------------------------------
// EXERCISE 5: Live reload. LiveGreeter is a SINGLETON that must pick up configuration changes
//   without a restart. As written it uses IOptions<T>, which is frozen after the first read. Fix it.
//   AddGreeting binds section "Greeting" and registers LiveGreeter (singleton).
// ---------------------------------------------------------------------------------------------
public sealed class GreetingOptions
{
    public string Text { get; set; } = "Hello";
}

public sealed class LiveGreeter(IOptionsMonitor<GreetingOptions> options)
{
    public string Greet(string name) => $"{options.CurrentValue.Text}, {name}!";
}

public static class ConfigurationServiceExtensions
{
    public static IServiceCollection AddSmtp(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SmtpOptions>()
            .Bind(configuration.GetSection(SmtpOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<SmtpSender>();
        return services;
    }

    public static IServiceCollection AddPaymentProviders(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<PaymentOptions>("Stripe", configuration.GetSection("Payments:Stripe"));
        services.Configure<PaymentOptions>("Paypal", configuration.GetSection("Payments:Paypal"));
        services.AddSingleton<PaymentClientFactory>();
        return services;
    }

    public static IServiceCollection AddRetryOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RetryOptions>(configuration.GetSection("Retry"));
        services.AddSingleton<IValidateOptions<RetryOptions>, RetryOptionsValidator>();
        return services;
    }

    public static IServiceCollection AddGreeting(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<GreetingOptions>(configuration.GetSection("Greeting"));
        services.AddSingleton<LiveGreeter>();
        return services;
    }
}
