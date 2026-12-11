using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using TaskTracker.Api.Features.Tasks;

namespace M11.Testing.Tests;

public class TrialServiceTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 5, 1, 8, 0, 0, TimeSpan.Zero));

    [Fact]
    public void Ex1_StartTrial_uses_the_injected_clock()
    {
        var trial = new TrialService(_clock).StartTrial();

        Assert.Equal(_clock.GetUtcNow(), trial.StartedAt);
        Assert.Equal(_clock.GetUtcNow().AddDays(14), trial.ExpiresAt);
    }

    [Fact]
    public void Ex1_IsExpired_flips_exactly_at_the_deadline()
    {
        var service = new TrialService(_clock);
        var trial = service.StartTrial();

        _clock.Advance(TimeSpan.FromDays(14) - TimeSpan.FromSeconds(1));
        Assert.False(service.IsExpired(trial));

        _clock.Advance(TimeSpan.FromSeconds(1));
        Assert.True(service.IsExpired(trial));
    }

    [Theory]
    [InlineData(0, 14)]
    [InlineData(0.8, 14)]    // 13.2 days left rounds up
    [InlineData(1, 13)]
    [InlineData(13.5, 1)]
    [InlineData(14, 0)]
    [InlineData(30, 0)]
    public void Ex1_DaysLeft_rounds_up_and_never_goes_negative(double daysElapsed, int expected)
    {
        var service = new TrialService(_clock);
        var trial = service.StartTrial();

        _clock.Advance(TimeSpan.FromDays(daysElapsed));

        Assert.Equal(expected, service.DaysLeft(trial));
    }
}

public class WelcomeServiceTests
{
    [Fact]
    public async Task Ex2_Fake_records_emails()
    {
        var fake = new FakeEmailSender();

        await fake.SendAsync("a@b.c", "s", "b");

        Assert.Equal([new SentEmail("a@b.c", "s", "b")], fake.Sent);
    }

    [Fact]
    public async Task Ex2_Fake_can_be_told_to_fail()
    {
        var fake = new FakeEmailSender { FailWith = new EmailDeliveryException("mailbox full") };

        await Assert.ThrowsAsync<EmailDeliveryException>(() => fake.SendAsync("a@b.c", "s", "b"));
        Assert.Empty(fake.Sent);
    }

    [Fact]
    public async Task Ex2_Welcome_sends_one_email()
    {
        var fake = new FakeEmailSender();

        var sent = await new WelcomeService(fake).WelcomeAsync("ada@example.com", "Ada");

        Assert.True(sent);
        Assert.Equal([new SentEmail("ada@example.com", "Welcome, Ada!", "Thanks for joining.")], fake.Sent);
    }

    [Fact]
    public async Task Ex2_Welcome_rejects_bad_addresses_before_sending()
    {
        var fake = new FakeEmailSender();

        await Assert.ThrowsAsync<ArgumentException>(() => new WelcomeService(fake).WelcomeAsync("not-an-email", "Ada"));
        Assert.Empty(fake.Sent);
    }

    [Fact]
    public async Task Ex2_Welcome_reports_delivery_failures_as_false()
    {
        var fake = new FakeEmailSender { FailWith = new EmailDeliveryException("bounced") };

        Assert.False(await new WelcomeService(fake).WelcomeAsync("ada@example.com", "Ada"));
    }

    [Fact]
    public async Task Ex2_Welcome_does_not_hide_bugs()
    {
        var fake = new FakeEmailSender { FailWith = new NullReferenceException("a real bug") };

        await Assert.ThrowsAsync<NullReferenceException>(() => new WelcomeService(fake).WelcomeAsync("ada@example.com", "Ada"));
    }
}

public class ShippingSpecTests
{
    private static bool Passes(IShippingCalculator calculator, ShippingCase c)
    {
        try
        {
            var actual = calculator.Cost(c.OrderTotal, c.WeightKg, c.Express);
            return c.Expected == actual;
        }
        catch (ArgumentOutOfRangeException)
        {
            return c.Expected is null;
        }
    }

    [Fact]
    public void Ex3_Every_case_is_true_for_the_correct_calculator()
    {
        Assert.NotEmpty(ShippingSpec.Cases);
        Assert.All(ShippingSpec.Cases, c => Assert.True(Passes(new ShippingCalculator(), c), $"Wrong expectation in {c}"));
    }

    public static TheoryData<string> Mutants => [.. MutantCalculators.All.Keys];

    [Theory]
    [MemberData(nameof(Mutants))]
    public void Ex3_Your_cases_catch_the_mutant(string name)
    {
        var mutant = MutantCalculators.All[name];

        Assert.True(
            ShippingSpec.Cases.Any(c => !Passes(mutant, c)),
            $"Mutant '{name}' survived: every one of your cases passes against a broken calculator.");
    }
}

/// <summary>Deliberately broken calculators. Peek only after you have tried.</summary>
public static class MutantCalculators
{
    public static readonly Dictionary<string, IShippingCalculator> All = new()
    {
        ["A"] = new Mutant((total, kg, express) =>
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(kg);
            var standard = 4.99m + (decimal)Math.Ceiling(Math.Max(0, kg - 2)) * 1.50m;
            if (express) return standard * 2;
            return total > 50m ? 0m : standard;                     // > instead of >=
        }),
        ["B"] = new Mutant((total, kg, express) =>
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(kg);
            var standard = 4.99m + (decimal)Math.Ceiling(Math.Max(0, kg - 2)) * 1.50m;
            if (total >= 50m) return 0m;                            // express became free too
            return express ? standard * 2 : standard;
        }),
        ["C"] = new Mutant((total, kg, express) =>
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(kg);
            var standard = 4.99m + (decimal)Math.Floor(Math.Max(0, kg - 2)) * 1.50m;   // floor instead of ceiling
            if (express) return standard * 2;
            return total >= 50m ? 0m : standard;
        }),
        ["D"] = new Mutant((total, kg, express) =>
        {
            var standard = 4.99m + (decimal)Math.Ceiling(Math.Max(0, kg - 2)) * 1.50m; // forgot to validate weight
            if (express) return standard * 2;
            return total >= 50m ? 0m : standard;
        }),
        ["E"] = new Mutant((total, kg, express) =>
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(kg);
            var extra = kg >= 2 ? (decimal)Math.Ceiling(kg - 2) + (kg == 2 ? 1 : 0) : 0;   // exactly 2 kg is charged as extra
            var standard = 4.99m + extra * 1.50m;
            if (express) return standard * 2;
            return total >= 50m ? 0m : standard;
        }),
    };

    private sealed class Mutant(Func<decimal, double, bool, decimal> cost) : IShippingCalculator
    {
        public decimal Cost(decimal orderTotal, double weightKg, bool express) => cost(orderTotal, weightKg, express);
    }
}

public sealed class TaskTrackerIntegrationTests : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly TaskTrackerFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public void Ex4_Factory_swaps_environment_database_and_clock()
    {
        var services = _factory.Services;   // boots the app

        Assert.Equal("Testing", services.GetRequiredService<IWebHostEnvironment>().EnvironmentName);
        Assert.Equal(_factory.ConnectionString, services.GetRequiredService<IConfiguration>().GetConnectionString("Tasks"));
        Assert.Same(_factory.Clock, services.GetRequiredService<TimeProvider>());
    }

    [Fact]
    public async Task Ex4_The_real_pipeline_answers_over_http()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/tasks", new CreateTaskRequest("integration"), Json);
        var created = await response.Content.ReadFromJsonAsync<TaskResponse>(Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(_factory.Clock.GetUtcNow().UtcDateTime, created!.CreatedAt);   // proof the fake clock is in use
    }

    [Fact]
    public async Task Ex4_Time_travel_makes_a_task_overdue()
    {
        var client = _factory.CreateClient();
        var due = _factory.Clock.GetUtcNow().UtcDateTime.AddMinutes(30);
        await client.PostAsJsonAsync("/tasks", new CreateTaskRequest("soon", DueAt: due), Json);

        var before = await client.GetFromJsonAsync<PagedResponse<TaskResponse>>("/tasks?status=overdue", Json);
        _factory.Clock.Advance(TimeSpan.FromHours(1));
        var after = await client.GetFromJsonAsync<PagedResponse<TaskResponse>>("/tasks?status=overdue", Json);

        Assert.Equal(0, before!.Total);
        Assert.Equal(1, after!.Total);
    }

    [Fact]
    public async Task Ex4_Each_factory_is_isolated()
    {
        await _factory.CreateClient().PostAsJsonAsync("/tasks", new CreateTaskRequest("mine"), Json);
        using var other = new TaskTrackerFactory();

        var list = await other.CreateClient().GetFromJsonAsync<PagedResponse<TaskResponse>>("/tasks", Json);

        Assert.Equal(0, list!.Total);
    }
}
