using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using TaskTracker.Api;

namespace M11.Testing.Solutions;

// ---------------------------------------------------------------------------------------------
// EXERCISE 1: Make time a dependency.
//   TrialService is untestable as written: it reads the real clock, so a test would have to wait
//   14 days. Use the injected TimeProvider instead (clock.GetUtcNow()).
//   - StartTrial(): a trial starting now and expiring exactly 14 days later
//   - IsExpired(trial): true once now >= ExpiresAt
//   - DaysLeft(trial): whole days remaining, rounded UP, never negative (13.2 days -> 14, expired -> 0)
// ---------------------------------------------------------------------------------------------
public record Trial(DateTimeOffset StartedAt, DateTimeOffset ExpiresAt);

public sealed class TrialService(TimeProvider clock)
{
    public static readonly TimeSpan Length = TimeSpan.FromDays(14);

    public Trial StartTrial()
    {
        var now = clock.GetUtcNow();
        return new Trial(now, now + Length);
    }

    public bool IsExpired(Trial trial)
    {
        return clock.GetUtcNow() >= trial.ExpiresAt;
    }

    public int DaysLeft(Trial trial)
    {
        var remaining = trial.ExpiresAt - clock.GetUtcNow();
        return remaining <= TimeSpan.Zero ? 0 : (int)Math.Ceiling(remaining.TotalDays);
    }
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 2: Write a fake by hand, then the service it lets you test.
//   a) FakeEmailSender: records every email in Sent. If FailWith is set, SendAsync throws it
//      instead (and records nothing).
//   b) WelcomeService.WelcomeAsync(email, name):
//      - email without an '@' -> ArgumentException (nothing is sent)
//      - sends to `email` with subject "Welcome, <name>!" and body "Thanks for joining." -> true
//      - if the sender throws EmailDeliveryException -> return false (do not let it escape);
//        any other exception is a bug and must escape
// ---------------------------------------------------------------------------------------------
public sealed class EmailDeliveryException(string message) : Exception(message);

public record SentEmail(string To, string Subject, string Body);

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default);
}

public sealed class FakeEmailSender : IEmailSender
{
    public List<SentEmail> Sent { get; } = [];

    public Exception? FailWith { get; set; }

    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        if (FailWith is not null) return Task.FromException(FailWith);

        Sent.Add(new SentEmail(to, subject, body));
        return Task.CompletedTask;
    }
}

public sealed class WelcomeService(IEmailSender emails)
{
    public async Task<bool> WelcomeAsync(string email, string name, CancellationToken ct = default)
    {
        if (!email.Contains('@')) throw new ArgumentException("Not an email address.", nameof(email));

        try
        {
            await emails.SendAsync(email, $"Welcome, {name}!", "Thanks for joining.", ct);
            return true;
        }
        catch (EmailDeliveryException)
        {
            return false;
        }
    }
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 3: Design test cases that actually catch bugs.
//   ShippingCalculator below is CORRECT and implements this spec:
//     - weight must be > 0, otherwise ArgumentOutOfRangeException
//     - standard shipping costs 4.99 for the first 2 kg, plus 1.50 for every STARTED extra kg
//       (2.0 kg -> 4.99,  2.1 kg -> 6.49,  3.0 kg -> 6.49,  3.5 kg -> 7.99)
//     - standard shipping is FREE when the order total is 50.00 or more
//     - express shipping costs double the standard price and is never free
//   The test suite has five subtly broken calculators ("mutants"). Fill in ShippingSpec.Cases so that
//     - every case passes against the correct calculator, and
//     - every mutant fails at least one case.
//   Expected = null means "must throw ArgumentOutOfRangeException".
//   You are not told what the bugs are. Think: where are the boundaries? which rules interact?
// ---------------------------------------------------------------------------------------------
public interface IShippingCalculator
{
    decimal Cost(decimal orderTotal, double weightKg, bool express);
}

public sealed class ShippingCalculator : IShippingCalculator
{
    public decimal Cost(decimal orderTotal, double weightKg, bool express)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(weightKg);

        var extraKg = (decimal)Math.Ceiling(Math.Max(0, weightKg - 2));
        var standard = 4.99m + extraKg * 1.50m;

        if (express) return standard * 2;
        return orderTotal >= 50m ? 0m : standard;
    }
}

public record ShippingCase(decimal OrderTotal, double WeightKg, bool Express, decimal? Expected);

public static class ShippingSpec
{
    public static IReadOnlyList<ShippingCase> Cases =>
    [
        new(10m, 1, false, 4.99m),      // the plain case
        new(10m, 2, false, 4.99m),      // weight boundary: exactly 2 kg is still base price
        new(10m, 2.1, false, 6.49m),    // just over: one started kg
        new(10m, 3.5, false, 7.99m),    // partial kilos round UP
        new(49.99m, 1, false, 4.99m),   // just under the free threshold
        new(50m, 1, false, 0m),         // threshold boundary: exactly 50 is free
        new(50m, 1, true, 9.98m),       // express is never free
        new(10m, 3, true, 12.98m),      // express doubles the weight surcharge too
        new(10m, 0, false, null),       // invalid weight
        new(10m, -1, true, null),
    ];
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 4: Integration-test the capstone API with WebApplicationFactory.
//   The factory boots the real TaskTracker.Api in memory. Override ConfigureWebHost so that:
//     - the environment is "Testing"
//     - the configuration value "ConnectionStrings:Tasks" is ConnectionString (a private
//       in-memory SQLite database, kept alive by this factory)        hint: builder.UseSetting
//     - the app's TimeProvider is replaced by Clock                    hint: builder.ConfigureTestServices,
//                                                                            services.RemoveAll<TimeProvider>()
// ---------------------------------------------------------------------------------------------
public sealed class TaskTrackerFactory : WebApplicationFactory<ApiMarker>
{
    private readonly SqliteConnection _keepAlive;

    public TaskTrackerFactory()
    {
        ConnectionString = $"Data Source=file:m11-{Guid.NewGuid():N}?mode=memory&cache=shared";
        _keepAlive = new SqliteConnection(ConnectionString);
        _keepAlive.Open();
    }

    public string ConnectionString { get; }

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Tasks", ConnectionString);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _keepAlive.Dispose();
    }
}
