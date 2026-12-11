using Microsoft.Extensions.DependencyInjection;

namespace M07.DependencyInjection.Tests;

public class RegistrationsTests
{
    // Same strictness ASP.NET Core applies in Development.
    private static ServiceProvider Build(IServiceCollection services) =>
        services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

    [Fact]
    public void Ex1_Broadcast_reaches_every_notifier_in_registration_order()
    {
        using var provider = Build(new ServiceCollection().AddNotifications());
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<NotificationService>().Broadcast("deploy done");

        Assert.Equal(["email:deploy done", "sms:deploy done"], provider.GetRequiredService<MessageLog>().Entries);
    }

    [Fact]
    public void Ex1_NotificationService_is_scoped()
    {
        using var provider = Build(new ServiceCollection().AddNotifications());
        using var a = provider.CreateScope();
        using var b = provider.CreateScope();

        Assert.Same(a.ServiceProvider.GetRequiredService<NotificationService>(), a.ServiceProvider.GetRequiredService<NotificationService>());
        Assert.NotSame(a.ServiceProvider.GetRequiredService<NotificationService>(), b.ServiceProvider.GetRequiredService<NotificationService>());
    }

    [Fact]
    public void Ex2_Keyed_stores_and_the_backup_target()
    {
        using var provider = Build(new ServiceCollection().AddStorage());

        Assert.Equal("local-disk", provider.GetRequiredKeyedService<IBlobStore>("local").Name);
        Assert.Equal("cloud-bucket", provider.GetRequiredKeyedService<IBlobStore>("cloud").Name);
        Assert.Equal("cloud-bucket", provider.GetRequiredService<BackupService>().TargetName);
        Assert.NotSame(provider.GetRequiredService<BackupService>(), provider.GetRequiredService<BackupService>());
    }

    [Fact]
    public void Ex3_CachedPriceService_calls_the_inner_service_once_per_sku()
    {
        var slow = new SlowPriceService();
        var cached = new CachedPriceService(slow);

        Assert.Equal(4.5m, cached.GetPrice("abc"));
        Assert.Equal(4.5m, cached.GetPrice("abc"));
        Assert.Equal(3m, cached.GetPrice("xy"));
        Assert.Equal(2, slow.Calls);
    }

    [Fact]
    public void Ex3_AddPricing_decorates_the_slow_service()
    {
        using var provider = Build(new ServiceCollection().AddPricing());

        var prices = provider.GetRequiredService<IPriceService>();
        prices.GetPrice("abc");
        prices.GetPrice("abc");

        Assert.IsType<CachedPriceService>(prices);
        Assert.Same(prices, provider.GetRequiredService<IPriceService>());
        Assert.Equal(1, provider.GetRequiredService<SlowPriceService>().Calls);
    }

    [Fact]
    public void Ex4_Open_generic_repository()
    {
        using var provider = Build(new ServiceCollection().AddRepositories());

        provider.GetRequiredService<IRepository<string>>().Add("hello");
        provider.GetRequiredService<IRepository<int>>().Add(42);

        Assert.Equal(["hello"], provider.GetRequiredService<IRepository<string>>().All);
        Assert.Equal([42], provider.GetRequiredService<IRepository<int>>().All);
        Assert.IsType<InMemoryRepository<Guid>>(provider.GetRequiredService<IRepository<Guid>>());
    }

    [Fact]
    public void Ex5_Scheduler_builds_under_validation_and_uses_a_fresh_scope_per_run()
    {
        using var provider = Build(new ServiceCollection().AddScheduling()); // throws while the captive dependency exists
        var scheduler = provider.GetRequiredService<ReportScheduler>();
        var tracker = provider.GetRequiredService<UnitOfWorkTracker>();

        var first = scheduler.RunOnce();
        var second = scheduler.RunOnce();

        Assert.NotEqual(first, second);
        Assert.Equal([first, second], tracker.Created.Select(u => u.Id));
        Assert.All(tracker.Created, u => Assert.True(u.IsDisposed, "Each run must dispose its scope."));
        Assert.Same(scheduler, provider.GetRequiredService<ReportScheduler>());
    }

    private sealed class FakePrices : IPriceService
    {
        public decimal GetPrice(string sku) => 1m;
    }

    [Fact]
    public void Ex6_ReplaceWithFake_swaps_every_registration()
    {
        var services = new ServiceCollection().AddPricing();
        services.AddSingleton<IPriceService, SlowPriceService>(); // a second registration, to be thorough
        var fake = new FakePrices();

        services.ReplaceWithFake<IPriceService>(fake);
        using var provider = Build(services);

        Assert.Same(fake, provider.GetRequiredService<IPriceService>());
        Assert.Single(provider.GetServices<IPriceService>());
    }
}
