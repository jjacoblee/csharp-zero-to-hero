using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace M07.DependencyInjection.Exercises;

// ---------------------------------------------------------------------------------------------
// EXERCISE 1: Many implementations of one interface.
//   a) NotificationService.Broadcast sends the message through EVERY registered INotifier.
//   b) AddNotifications registers: MessageLog (singleton), EmailNotifier then SmsNotifier as
//      INotifier (singletons, in that order) and NotificationService (scoped).
// ---------------------------------------------------------------------------------------------
public sealed class MessageLog
{
    public List<string> Entries { get; } = [];
}

public interface INotifier
{
    void Send(string message);
}

public sealed class EmailNotifier(MessageLog log) : INotifier
{
    public void Send(string message) => log.Entries.Add($"email:{message}");
}

public sealed class SmsNotifier(MessageLog log) : INotifier
{
    public void Send(string message) => log.Entries.Add($"sms:{message}");
}

public sealed class NotificationService // TODO: what should the constructor ask for?
{
    public void Broadcast(string message) => throw new NotImplementedException("TODO");
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 2: Keyed services.
//   a) AddStorage registers LocalBlobStore under the key "local" and CloudBlobStore under "cloud"
//      (singletons), plus BackupService (transient).
//   b) BackupService must receive the "cloud" store. Hint: [FromKeyedServices("...")].
// ---------------------------------------------------------------------------------------------
public interface IBlobStore
{
    string Name { get; }
}

public sealed class LocalBlobStore : IBlobStore
{
    public string Name => "local-disk";
}

public sealed class CloudBlobStore : IBlobStore
{
    public string Name => "cloud-bucket";
}

public sealed class BackupService(IBlobStore target) // TODO: ask for the "cloud" one
{
    public string TargetName => target.Name;
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 3: The decorator pattern, by hand.
//   a) CachedPriceService wraps another IPriceService and calls it at most once per SKU.
//   b) AddPricing makes IPriceService resolve to a CachedPriceService that wraps the
//      SlowPriceService. Both singletons. SlowPriceService must also be resolvable as itself.
//      Hint: a factory registration, sp => new CachedPriceService(sp.GetRequiredService<...>()).
// ---------------------------------------------------------------------------------------------
public interface IPriceService
{
    decimal GetPrice(string sku);
}

public sealed class SlowPriceService : IPriceService
{
    public int Calls { get; private set; }

    public decimal GetPrice(string sku)
    {
        Calls++;
        return sku.Length * 1.5m;
    }
}

public sealed class CachedPriceService(IPriceService inner) : IPriceService
{
    // TODO: somewhere to remember prices

    public decimal GetPrice(string sku)
    {
        throw new NotImplementedException("TODO");
    }
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 4: Open generics. AddRepositories makes IRepository<T> resolve to InMemoryRepository<T>
//   for ANY T, as a singleton (one repository per T).
// ---------------------------------------------------------------------------------------------
public interface IRepository<T>
{
    void Add(T item);
    IReadOnlyList<T> All { get; }
}

public sealed class InMemoryRepository<T> : IRepository<T>
{
    private readonly List<T> _items = [];
    public void Add(T item) => _items.Add(item);
    public IReadOnlyList<T> All => _items;
}

// ---------------------------------------------------------------------------------------------
// EXERCISE 5: Fix a captive dependency.
//   ReportScheduler is a singleton (think: a background job) that needs a fresh IUnitOfWork per run.
//   As written it takes the scoped IUnitOfWork in its constructor, so the container refuses to
//   build with validation on (and without validation it would silently reuse one unit of work forever).
//   a) Change ReportScheduler so each RunOnce() creates a scope, resolves IUnitOfWork from it,
//      returns its Id, and disposes the scope. Hint: inject IServiceScopeFactory.
//   b) AddScheduling registers UnitOfWorkTracker (singleton), IUnitOfWork -> UnitOfWork (scoped)
//      and ReportScheduler (singleton).
// ---------------------------------------------------------------------------------------------
public sealed class UnitOfWorkTracker
{
    public List<UnitOfWork> Created { get; } = [];
}

public interface IUnitOfWork
{
    Guid Id { get; }
}

public sealed class UnitOfWork : IUnitOfWork, IDisposable
{
    public UnitOfWork(UnitOfWorkTracker tracker) => tracker.Created.Add(this);

    public Guid Id { get; } = Guid.NewGuid();
    public bool IsDisposed { get; private set; }
    public void Dispose() => IsDisposed = true;
}

public sealed class ReportScheduler(IUnitOfWork unitOfWork) // TODO: captive dependency!
{
    public Guid RunOnce() => unitOfWork.Id;
}

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddNotifications(this IServiceCollection services)
    {
        throw new NotImplementedException("TODO");
    }

    public static IServiceCollection AddStorage(this IServiceCollection services)
    {
        throw new NotImplementedException("TODO");
    }

    public static IServiceCollection AddPricing(this IServiceCollection services)
    {
        throw new NotImplementedException("TODO");
    }

    public static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        throw new NotImplementedException("TODO");
    }

    public static IServiceCollection AddScheduling(this IServiceCollection services)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 6: The helper every integration-test suite ends up writing. Remove ALL existing
    //   registrations of TService and register `fake` as the singleton instance instead.
    public static IServiceCollection ReplaceWithFake<TService>(this IServiceCollection services, TService fake)
        where TService : class
    {
        throw new NotImplementedException("TODO");
    }
}
