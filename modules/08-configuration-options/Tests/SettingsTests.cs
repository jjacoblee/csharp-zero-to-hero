using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace M08.Configuration.Tests;

public class SettingsTests
{
    private static IConfigurationRoot Config(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    [Fact]
    public void Ex1_AddSmtp_binds_the_section()
    {
        var config = Config(new() { ["Smtp:Host"] = "mail.example", ["Smtp:Port"] = "587" });
        using var provider = new ServiceCollection().AddSmtp(config).BuildServiceProvider();

        Assert.Equal("mail.example:587", provider.GetRequiredService<SmtpSender>().Endpoint);
    }

    [Theory]
    [InlineData(null, "587")]            // host missing
    [InlineData("mail.example", "0")]    // port out of range
    [InlineData("mail.example", "70000")]
    public void Ex1_AddSmtp_rejects_invalid_settings(string? host, string port)
    {
        var config = Config(new() { ["Smtp:Host"] = host, ["Smtp:Port"] = port });
        using var provider = new ServiceCollection().AddSmtp(config).BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<SmtpOptions>>().Value);
    }

    [Fact]
    public void Ex1_AddSmtp_validates_at_startup_not_on_first_use()
    {
        var services = new ServiceCollection().AddSmtp(Config([]));
        using var provider = services.BuildServiceProvider();

        // ValidateOnStart registers a startup validator that the host runs before serving traffic.
        var validator = provider.GetService<IStartupValidator>();

        Assert.NotNull(validator);
        Assert.Throws<OptionsValidationException>(() => validator.Validate());
    }

    [Fact]
    public void Ex2_FeatureFlags_Read()
    {
        var config = Config(new()
        {
            ["Features:NewCheckout"] = "true",
            ["Features:DarkMode"] = "False",
            ["Features:Broken"] = "yes please",
            ["Other:Thing"] = "true",
        });

        var flags = FeatureFlags.Read(config);

        Assert.Equal(3, flags.Count);
        Assert.True(flags["NewCheckout"]);
        Assert.False(flags["DarkMode"]);
        Assert.False(flags["Broken"]);
        Assert.Empty(FeatureFlags.Read(Config([])));
    }

    [Fact]
    public void Ex3_Named_payment_options()
    {
        var config = Config(new()
        {
            ["Payments:Stripe:BaseUrl"] = "https://api.stripe.test",
            ["Payments:Paypal:BaseUrl"] = "https://api.paypal.test",
        });
        using var provider = new ServiceCollection().AddPaymentProviders(config).BuildServiceProvider();
        var factory = provider.GetRequiredService<PaymentClientFactory>();

        Assert.Equal("Stripe -> https://api.stripe.test", factory.Describe("Stripe"));
        Assert.Equal("Paypal -> https://api.paypal.test", factory.Describe("Paypal"));
        Assert.Equal("https://api.stripe.test", provider.GetRequiredService<IOptionsMonitor<PaymentOptions>>().Get("Stripe").BaseUrl);
    }

    [Fact]
    public void Ex4_Validator_reports_every_broken_rule()
    {
        var validator = new RetryOptionsValidator();

        var ok = validator.Validate(null, new RetryOptions());
        var bad = validator.Validate(null, new RetryOptions
        {
            MaxAttempts = 0,
            BaseDelay = TimeSpan.FromSeconds(10),
            MaxDelay = TimeSpan.FromSeconds(1),
        });

        Assert.True(ok.Succeeded);
        Assert.True(bad.Failed);
        Assert.Equal(
            ["MaxAttempts must be between 1 and 10.", "MaxDelay must not be less than BaseDelay."],
            bad.Failures);
    }

    [Fact]
    public void Ex4_AddRetryOptions_binds_and_validates()
    {
        var good = Config(new() { ["Retry:MaxAttempts"] = "5", ["Retry:BaseDelay"] = "00:00:02" });
        var bad = Config(new() { ["Retry:MaxAttempts"] = "50" });

        using var goodProvider = new ServiceCollection().AddRetryOptions(good).BuildServiceProvider();
        using var badProvider = new ServiceCollection().AddRetryOptions(bad).BuildServiceProvider();

        var options = goodProvider.GetRequiredService<IOptions<RetryOptions>>().Value;
        Assert.Equal((5, TimeSpan.FromSeconds(2)), (options.MaxAttempts, options.BaseDelay));
        Assert.Throws<OptionsValidationException>(() => badProvider.GetRequiredService<IOptions<RetryOptions>>().Value);
    }

    [Fact]
    public void Ex5_LiveGreeter_sees_configuration_reloads()
    {
        var config = Config(new() { ["Greeting:Text"] = "Hello" });
        using var provider = new ServiceCollection().AddGreeting(config).BuildServiceProvider();
        var greeter = provider.GetRequiredService<LiveGreeter>();

        Assert.Equal("Hello, Ada!", greeter.Greet("Ada"));

        config["Greeting:Text"] = "Howdy";
        config.Reload();

        Assert.Equal("Howdy, Ada!", greeter.Greet("Ada"));
        Assert.Same(greeter, provider.GetRequiredService<LiveGreeter>());
    }
}
