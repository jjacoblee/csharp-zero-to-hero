using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace M08.Configuration.Examples;

public class ConfigurationTour
{
    private static IConfigurationRoot Config(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    [Fact]
    public void Configuration_is_a_flat_case_insensitive_key_value_store()
    {
        // appsettings.json { "Smtp": { "Host": "mail", "Port": 587 } } flattens to exactly this:
        var config = Config(new() { ["Smtp:Host"] = "mail", ["Smtp:Port"] = "587", ["Tags:0"] = "a", ["Tags:1"] = "b" });

        Assert.Equal("mail", config["smtp:HOST"]);                       // keys ignore case
        Assert.Equal(587, config.GetValue<int>("Smtp:Port"));            // values are strings until you ask
        Assert.Equal(30, config.GetValue("Smtp:Timeout", 30));           // default when missing
        Assert.Null(config["Nope"]);                                     // missing = null, never throws
        Assert.Equal("mail", config.GetSection("Smtp")["Host"]);         // a section is a prefix
        Assert.Equal(["a", "b"], config.GetSection("Tags").Get<string[]>()!); // arrays are indexed keys
    }

    [Fact]
    public void Later_providers_override_earlier_ones_key_by_key()
    {
        // The default ASP.NET Core order: appsettings.json < appsettings.{Environment}.json
        //   < user secrets (Development) < environment variables < command line.
        var appsettings = new Dictionary<string, string?> { ["Smtp:Host"] = "localhost", ["Smtp:Port"] = "25" };
        var environment = new Dictionary<string, string?> { ["Smtp:Host"] = "smtp.prod.example" }; // env var Smtp__Host

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(appsettings)
            .AddInMemoryCollection(environment)   // added later = higher priority
            .Build();

        Assert.Equal("smtp.prod.example", config["Smtp:Host"]);  // overridden
        Assert.Equal("25", config["Smtp:Port"]);                 // untouched: merge is per key, not per section
    }

    private sealed class SmtpSettings
    {
        public string Host { get; set; } = "";
        public int Port { get; set; } = 25;
        public bool UseTls { get; set; }
    }

    [Fact]
    public void Bind_a_section_to_a_typed_object()
    {
        var config = Config(new() { ["Smtp:Host"] = "mail", ["Smtp:UseTls"] = "true", ["Smtp:Typo"] = "ignored" });

        var settings = config.GetSection("Smtp").Get<SmtpSettings>()!;

        Assert.Equal(("mail", 25, true), (settings.Host, settings.Port, settings.UseTls)); // missing keys keep defaults
    }

    private sealed class Mailer(IOptions<SmtpSettings> options)
    {
        public string Target => $"{options.Value.Host}:{options.Value.Port}";
    }

    [Fact]
    public void The_options_pattern_injects_typed_settings()
    {
        var config = Config(new() { ["Smtp:Host"] = "mail", ["Smtp:Port"] = "587" });
        var services = new ServiceCollection();
        services.Configure<SmtpSettings>(config.GetSection("Smtp"));
        services.PostConfigure<SmtpSettings>(o => o.Host = o.Host.ToUpperInvariant()); // code runs after binding
        services.AddSingleton<Mailer>();
        using var provider = services.BuildServiceProvider();

        // The class depends on its own small settings type, not on IConfiguration and magic strings.
        Assert.Equal("MAIL:587", provider.GetRequiredService<Mailer>().Target);
    }

    [Fact]
    public void IOptions_vs_IOptionsSnapshot_vs_IOptionsMonitor()
    {
        var config = Config(new() { ["Smtp:Host"] = "before" });
        var services = new ServiceCollection();
        services.Configure<SmtpSettings>(config.GetSection("Smtp"));
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<SmtpSettings>>();          // singleton, frozen at first read
        var monitor = provider.GetRequiredService<IOptionsMonitor<SmtpSettings>>();   // singleton, always current
        _ = options.Value;

        config["Smtp:Host"] = "after";
        config.Reload();   // what a file watcher does when appsettings.json changes on disk

        using var scope = provider.CreateScope();
        var snapshot = scope.ServiceProvider.GetRequiredService<IOptionsSnapshot<SmtpSettings>>(); // scoped, per request

        Assert.Equal("before", options.Value.Host);
        Assert.Equal("after", monitor.CurrentValue.Host);
        Assert.Equal("after", snapshot.Value.Host);
    }

    [Fact]
    public void In_unit_tests_you_do_not_need_any_of_this()
    {
        var mailer = new Mailer(Options.Create(new SmtpSettings { Host = "test", Port = 1 }));

        Assert.Equal("test:1", mailer.Target);
    }
}
