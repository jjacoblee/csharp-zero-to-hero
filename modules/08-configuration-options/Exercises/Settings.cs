using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace M08.Configuration.Exercises;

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

    // TODO: validation attribute
    public string? Host { get; set; }

    // TODO: validation attribute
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
        throw new NotImplementedException("TODO");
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

public sealed class PaymentClientFactory // TODO: inject what you need
{
    public string Describe(string name) => throw new NotImplementedException("TODO");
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
        throw new NotImplementedException("TODO");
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

public sealed class LiveGreeter(IOptions<GreetingOptions> options) // TODO: never sees a reload
{
    public string Greet(string name) => $"{options.Value.Text}, {name}!";
}

public static class ConfigurationServiceExtensions
{
    public static IServiceCollection AddSmtp(this IServiceCollection services, IConfiguration configuration)
    {
        throw new NotImplementedException("TODO");
    }

    public static IServiceCollection AddPaymentProviders(this IServiceCollection services, IConfiguration configuration)
    {
        throw new NotImplementedException("TODO");
    }

    public static IServiceCollection AddRetryOptions(this IServiceCollection services, IConfiguration configuration)
    {
        throw new NotImplementedException("TODO");
    }

    public static IServiceCollection AddGreeting(this IServiceCollection services, IConfiguration configuration)
    {
        throw new NotImplementedException("TODO");
    }
}
