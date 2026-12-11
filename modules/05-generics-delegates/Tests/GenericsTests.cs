namespace M05.Generics.Tests;

public class GenericsTests
{
    [Fact]
    public void Ex1_LruCache_stores_and_reads()
    {
        var cache = new LruCache<string, int>(2);
        cache.Set("a", 1);
        cache.Set("b", 2);

        Assert.True(cache.TryGet("a", out var a));
        Assert.Equal(1, a);
        Assert.False(cache.TryGet("zzz", out _));
        Assert.Equal(2, cache.Count);
    }

    [Fact]
    public void Ex1_LruCache_evicts_the_least_recently_used()
    {
        var cache = new LruCache<string, int>(2);
        cache.Set("a", 1);
        cache.Set("b", 2);
        cache.TryGet("a", out _);   // "a" is now fresher than "b"
        cache.Set("c", 3);          // evicts "b"

        Assert.True(cache.TryGet("a", out _));
        Assert.False(cache.TryGet("b", out _));
        Assert.True(cache.TryGet("c", out _));
        Assert.Equal(2, cache.Count);
    }

    [Fact]
    public void Ex1_LruCache_replacing_a_key_refreshes_it_without_growing()
    {
        var cache = new LruCache<string, int>(2);
        cache.Set("a", 1);
        cache.Set("b", 2);
        cache.Set("a", 10);         // replace: "b" is now the oldest
        cache.Set("c", 3);

        Assert.True(cache.TryGet("a", out var a));
        Assert.Equal(10, a);
        Assert.False(cache.TryGet("b", out _));
    }

    [Fact]
    public void Ex1_LruCache_validates_capacity() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new LruCache<int, int>(0));

    [Fact]
    public void Ex2_Sum_and_Average_work_for_any_number_type()
    {
        Assert.Equal(6, Numeric.Sum([1, 2, 3]));
        Assert.Equal(6.5m, Numeric.Sum([1.5m, 5m]));
        Assert.Equal(0L, Numeric.Sum(Array.Empty<long>()));

        Assert.Equal(2.5, Numeric.Average([2.0, 3.0]));
        Assert.Equal(2, Numeric.Average([2, 3]));   // int in, int out
        Assert.Throws<InvalidOperationException>(() => Numeric.Average(Array.Empty<double>()));
    }

    [Fact]
    public void Ex3_Compose()
    {
        var lengthIsEven = Functional.Compose<string, int, bool>(s => s.Length, n => n % 2 == 0);

        Assert.True(lengthIsEven("abcd"));
        Assert.False(lengthIsEven("abc"));
    }

    [Fact]
    public void Ex3_Memoize_calls_through_once_per_argument()
    {
        var calls = 0;
        var square = Functional.Memoize<int, int>(n => { calls++; return n * n; });

        Assert.Equal(16, square(4));
        Assert.Equal(16, square(4));
        Assert.Equal(25, square(5));
        Assert.Equal(2, calls);
    }

    private record UserRegistered(string Name);
    private record OrderPlaced(int Id);

    [Fact]
    public void Ex4_EventBus_delivers_by_event_type_in_order()
    {
        var bus = new EventBus();
        var log = new List<string>();
        bus.Subscribe<UserRegistered>(e => log.Add($"first:{e.Name}"));
        bus.Subscribe<UserRegistered>(e => log.Add($"second:{e.Name}"));
        bus.Subscribe<OrderPlaced>(e => log.Add($"order:{e.Id}"));

        bus.Publish(new UserRegistered("ada"));
        bus.Publish(new OrderPlaced(7));
        bus.Publish("nobody listens to strings");

        Assert.Equal(["first:ada", "second:ada", "order:7"], log);
    }

    [Fact]
    public void Ex4_EventBus_unsubscribes_on_dispose()
    {
        var bus = new EventBus();
        var count = 0;
        var subscription = bus.Subscribe<OrderPlaced>(_ => count++);

        bus.Publish(new OrderPlaced(1));
        subscription.Dispose();
        subscription.Dispose();
        bus.Publish(new OrderPlaced(2));

        Assert.Equal(1, count);
    }

    [Fact]
    public void Ex4_EventBus_survives_unsubscribing_during_publish()
    {
        var bus = new EventBus();
        var count = 0;
        IDisposable? self = null;
        self = bus.Subscribe<OrderPlaced>(_ => { count++; self!.Dispose(); });
        bus.Subscribe<OrderPlaced>(_ => count += 10);

        bus.Publish(new OrderPlaced(1));
        bus.Publish(new OrderPlaced(2));

        Assert.Equal(21, count);
    }

    [Fact]
    public void Ex5_ParseAll()
    {
        Assert.Equal([1, 3], Parsing.ParseAll<int>(["1", "x", "3", ""]));
        Assert.Equal([1.5m], Parsing.ParseAll<decimal>(["1.5", "one"]));
        Assert.Equal([new DateOnly(2026, 12, 10)], Parsing.ParseAll<DateOnly>(["2026-12-10", "tomorrow"]));
    }
}
