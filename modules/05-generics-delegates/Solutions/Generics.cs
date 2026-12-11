using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;

namespace M05.Generics.Solutions;

// EXERCISE 1: A least-recently-used cache, the interview classic.
//   - Set(key, value) adds or replaces, and makes the key the most recently used
//   - TryGet(key, out value) returns true/false, and a hit makes the key the most recently used
//   - when adding would exceed `capacity`, the LEAST recently used key is evicted
//   - capacity < 1 -> ArgumentOutOfRangeException
//   Both operations should be O(1). Hint: Dictionary + LinkedList.
public class LruCache<TKey, TValue> where TKey : notnull
{
    private readonly int _capacity;
    private readonly Dictionary<TKey, LinkedListNode<(TKey Key, TValue Value)>> _map = [];
    private readonly LinkedList<(TKey Key, TValue Value)> _order = []; // front = most recent

    public LruCache(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        _capacity = capacity;
    }

    public int Count => _map.Count;

    public bool TryGet(TKey key, [MaybeNullWhen(false)] out TValue value)
    {
        if (_map.TryGetValue(key, out var node))
        {
            _order.Remove(node);
            _order.AddFirst(node);
            value = node.Value.Value;
            return true;
        }

        value = default;
        return false;
    }

    public void Set(TKey key, TValue value)
    {
        if (_map.Remove(key, out var existing))
        {
            _order.Remove(existing);
        }
        else if (_map.Count == _capacity)
        {
            var oldest = _order.Last!;
            _order.RemoveLast();
            _map.Remove(oldest.Value.Key);
        }

        _map[key] = _order.AddFirst((key, value));
    }
}

public static class Numeric
{
    // EXERCISE 2a: Sum any numeric type with generic math (int, long, double, decimal...).
    public static T Sum<T>(IEnumerable<T> values) where T : INumber<T>
    {
        var total = T.Zero;
        foreach (var value in values) total += value;
        return total;
    }

    // EXERCISE 2b: Average in the same numeric type (so ints divide like ints).
    //   Empty input -> InvalidOperationException. Hint: T.CreateChecked(count).
    public static T Average<T>(IEnumerable<T> values) where T : INumber<T>
    {
        var total = T.Zero;
        var count = 0;
        foreach (var value in values)
        {
            total += value;
            count++;
        }

        if (count == 0) throw new InvalidOperationException("Sequence contains no elements.");
        return total / T.CreateChecked(count);
    }
}

public static class Functional
{
    // EXERCISE 3a: Compose(f, g)(x) == g(f(x)).
    public static Func<TA, TC> Compose<TA, TB, TC>(Func<TA, TB> first, Func<TB, TC> second)
    {
        return x => second(first(x));
    }

    // EXERCISE 3b: Return a function that calls `function` at most once per distinct argument
    //   and serves repeats from a cache. (Single-threaded is fine here; module 16 makes it thread-safe.)
    public static Func<T, TResult> Memoize<T, TResult>(Func<T, TResult> function) where T : notnull
    {
        var cache = new Dictionary<T, TResult>();
        return arg =>
        {
            if (!cache.TryGetValue(arg, out var result))
            {
                result = function(arg);
                cache[arg] = result;
            }
            return result;
        };
    }
}

// EXERCISE 4: A tiny in-process event bus.
//   - Subscribe<TEvent>(handler) registers a handler for exactly that event type and returns an
//     IDisposable; disposing it unsubscribes (disposing twice is harmless)
//   - Publish(evt) calls every current handler for TEvent in subscription order
//   - a handler may unsubscribe (itself or others) while a publish is running without breaking it
public class EventBus
{
    private readonly Dictionary<Type, List<Delegate>> _handlers = [];

    public IDisposable Subscribe<TEvent>(Action<TEvent> handler)
    {
        if (!_handlers.TryGetValue(typeof(TEvent), out var list))
        {
            _handlers[typeof(TEvent)] = list = [];
        }

        list.Add(handler);
        return new Subscription(() => list.Remove(handler));
    }

    public void Publish<TEvent>(TEvent evt)
    {
        if (!_handlers.TryGetValue(typeof(TEvent), out var list)) return;

        foreach (var handler in list.ToArray()) // snapshot: handlers may unsubscribe while we iterate
        {
            ((Action<TEvent>)handler)(evt);
        }
    }

    private sealed class Subscription(Action unsubscribe) : IDisposable
    {
        private Action? _unsubscribe = unsubscribe;

        public void Dispose()
        {
            _unsubscribe?.Invoke();
            _unsubscribe = null;
        }
    }
}

public static class Parsing
{
    // EXERCISE 5: Parse every string that is a valid T and skip the rest, for ANY parsable type.
    //   ParseAll<int>(["1", "x", "3"]) == [1, 3]. Use the invariant culture.
    //   Hint: static abstract members, T.TryParse(text, provider, out value).
    public static List<T> ParseAll<T>(IEnumerable<string> inputs) where T : IParsable<T>
    {
        var results = new List<T>();
        foreach (var input in inputs)
        {
            if (T.TryParse(input, CultureInfo.InvariantCulture, out var value))
            {
                results.Add(value);
            }
        }
        return results;
    }
}
