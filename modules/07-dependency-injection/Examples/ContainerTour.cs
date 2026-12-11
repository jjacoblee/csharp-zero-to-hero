using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace M07.DependencyInjection.Examples;

public class ContainerTour
{
    private sealed class Stamp { public Guid Id { get; } = Guid.NewGuid(); }
    private interface IClock { string Name { get; } }
    private sealed class UtcClock : IClock { public string Name => "utc"; }
    private sealed class LocalClock : IClock { public string Name => "local"; }

    [Fact]
    public void Lifetimes_recap()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Stamp>();           // one for the whole container
        services.AddScoped<List<Stamp>>();        // one per scope (per HTTP request in ASP.NET Core)
        services.AddTransient<UtcClock>();        // a new one every time it is resolved
        using var provider = services.BuildServiceProvider();

        using var scope1 = provider.CreateScope();
        using var scope2 = provider.CreateScope();

        Assert.Same(scope1.ServiceProvider.GetRequiredService<Stamp>(), scope2.ServiceProvider.GetRequiredService<Stamp>());
        Assert.Same(scope1.ServiceProvider.GetRequiredService<List<Stamp>>(), scope1.ServiceProvider.GetRequiredService<List<Stamp>>());
        Assert.NotSame(scope1.ServiceProvider.GetRequiredService<List<Stamp>>(), scope2.ServiceProvider.GetRequiredService<List<Stamp>>());
        Assert.NotSame(scope1.ServiceProvider.GetRequiredService<UtcClock>(), scope1.ServiceProvider.GetRequiredService<UtcClock>());
    }

    private sealed class ScopedDb;
    private sealed class CaptiveSingleton(ScopedDb db) { public ScopedDb Db => db; }

    [Fact]
    public void Validation_catches_the_captive_dependency_at_startup()
    {
        var services = new ServiceCollection();
        services.AddScoped<ScopedDb>();
        services.AddSingleton<CaptiveSingleton>();   // a singleton holding a scoped service forever

        // ASP.NET Core turns both options on in the Development environment. Turn them on in your tests too.
        var options = new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true };

        var ex = Assert.Throws<AggregateException>(() => services.BuildServiceProvider(options));
        Assert.Contains("Cannot consume scoped service", ex.InnerException!.Message);
    }

    [Fact]
    public void Scoped_services_cannot_be_resolved_from_the_root()
    {
        var services = new ServiceCollection().AddScoped<ScopedDb>();
        using var provider = services.BuildServiceProvider(validateScopes: true);

        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<ScopedDb>());

        using var scope = provider.CreateScope();
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ScopedDb>());
    }

    [Fact]
    public void Registering_twice_last_one_wins_but_all_are_kept()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IClock, UtcClock>();
        services.AddSingleton<IClock, LocalClock>();
        services.TryAddSingleton<IClock, UtcClock>();   // TryAdd: only if nothing is registered. Ignored here.
        using var provider = services.BuildServiceProvider();

        Assert.Equal("local", provider.GetRequiredService<IClock>().Name);                        // last wins
        Assert.Equal(["utc", "local"], provider.GetServices<IClock>().Select(c => c.Name));       // all, in order
        Assert.Equal(["utc", "local"], provider.GetRequiredService<IEnumerable<IClock>>().Select(c => c.Name));
    }

    [Fact]
    public void Keyed_services_pick_an_implementation_by_name()
    {
        var services = new ServiceCollection();
        services.AddKeyedSingleton<IClock, UtcClock>("utc");
        services.AddKeyedSingleton<IClock, LocalClock>("local");
        using var provider = services.BuildServiceProvider();

        Assert.Equal("utc", provider.GetRequiredKeyedService<IClock>("utc").Name);
        Assert.Null(provider.GetService<IClock>());   // keyed registrations are invisible to unkeyed lookups
    }

    private sealed class Greeter(IClock clock, string greeting)
    {
        public string Greet() => $"{greeting} ({clock.Name})";
    }

    [Fact]
    public void Factories_and_ActivatorUtilities_mix_container_and_manual_arguments()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IClock, UtcClock>();
        services.AddSingleton(sp => new Greeter(sp.GetRequiredService<IClock>(), "hello"));   // factory lambda
        using var provider = services.BuildServiceProvider();

        Assert.Equal("hello (utc)", provider.GetRequiredService<Greeter>().Greet());

        // Not registered at all: the container fills what it knows (IClock), you supply the rest.
        var adHoc = ActivatorUtilities.CreateInstance<Greeter>(provider, "hi");
        Assert.Equal("hi (utc)", adHoc.Greet());
    }

    private interface IValidator<T> { bool IsValid(T value); }
    private sealed class NotDefaultValidator<T> : IValidator<T> { public bool IsValid(T value) => !Equals(value, default(T)); }

    [Fact]
    public void Open_generics_register_a_whole_family_at_once()
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(IValidator<>), typeof(NotDefaultValidator<>));
        using var provider = services.BuildServiceProvider();

        // Possible only because generics exist at runtime. This is how ILogger<T> and IOptions<T> work.
        Assert.True(provider.GetRequiredService<IValidator<int>>().IsValid(5));
        Assert.False(provider.GetRequiredService<IValidator<string>>().IsValid(null!));
    }

    private sealed class Connection(List<string> log) : IDisposable
    {
        public void Dispose() => log.Add("connection disposed");
    }

    [Fact]
    public void The_container_disposes_what_it_creates()
    {
        var log = new List<string>();
        var services = new ServiceCollection();
        services.AddSingleton(log);
        services.AddScoped<Connection>();
        using var provider = services.BuildServiceProvider();

        using (var scope = provider.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<Connection>();
            Assert.Empty(log);
        }

        Assert.Equal(["connection disposed"], log);   // you never call Dispose on an injected service
    }

    [Fact]
    public void A_service_collection_is_just_a_list_you_can_edit()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IClock, UtcClock>();

        // The basis of swapping real services for fakes in integration tests (module 11).
        services.RemoveAll<IClock>();
        services.AddSingleton<IClock, LocalClock>();

        var descriptor = Assert.Single(services);
        Assert.Equal(typeof(LocalClock), descriptor.ImplementationType);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }
}
