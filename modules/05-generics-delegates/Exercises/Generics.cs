using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;

namespace M05.Generics.Exercises;

// EXERCISE 1: A least-recently-used cache, the interview classic.
//   - Set(key, value) adds or replaces, and makes the key the most recently used
//   - TryGet(key, out value) returns true/false, and a hit makes the key the most recently used
//   - when adding would exceed `capacity`, the LEAST recently used key is evicted
//   - capacity < 1 -> ArgumentOutOfRangeException
//   Both operations should be O(1). Hint: Dictionary + LinkedList.
public class LruCache<TKey, TValue> where TKey : notnull
{
    // TODO: choose your fields

    public LruCache(int capacity)
    {
        throw new NotImplementedException("TODO");
    }

    public int Count => throw new NotImplementedException("TODO");

    public bool TryGet(TKey key, [MaybeNullWhen(false)] out TValue value)
    {
        throw new NotImplementedException("TODO");
    }

    public void Set(TKey key, TValue value)
    {
        throw new NotImplementedException("TODO");
    }
}

public static class Numeric
{
    // EXERCISE 2a: Sum any numeric type with generic math (int, long, double, decimal...).
    public static T Sum<T>(IEnumerable<T> values) where T : INumber<T>
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 2b: Average in the same numeric type (so ints divide like ints).
    //   Empty input -> InvalidOperationException. Hint: T.CreateChecked(count).
    public static T Average<T>(IEnumerable<T> values) where T : INumber<T>
    {
        throw new NotImplementedException("TODO");
    }
}

public static class Functional
{
    // EXERCISE 3a: Compose(f, g)(x) == g(f(x)).
    public static Func<TA, TC> Compose<TA, TB, TC>(Func<TA, TB> first, Func<TB, TC> second)
    {
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 3b: Return a function that calls `function` at most once per distinct argument
    //   and serves repeats from a cache. (Single-threaded is fine here; module 16 makes it thread-safe.)
    public static Func<T, TResult> Memoize<T, TResult>(Func<T, TResult> function) where T : notnull
    {
        throw new NotImplementedException("TODO");
    }
}

// EXERCISE 4: A tiny in-process event bus.
//   - Subscribe<TEvent>(handler) registers a handler for exactly that event type and returns an
//     IDisposable; disposing it unsubscribes (disposing twice is harmless)
//   - Publish(evt) calls every current handler for TEvent in subscription order
//   - a handler may unsubscribe (itself or others) while a publish is running without breaking it
public class EventBus
{
    // TODO: choose your fields

    public IDisposable Subscribe<TEvent>(Action<TEvent> handler)
    {
        throw new NotImplementedException("TODO");
    }

    public void Publish<TEvent>(TEvent evt)
    {
        throw new NotImplementedException("TODO");
    }

    // TODO: you will probably want a small private IDisposable class here
}

public static class Parsing
{
    // EXERCISE 5: Parse every string that is a valid T and skip the rest, for ANY parsable type.
    //   ParseAll<int>(["1", "x", "3"]) == [1, 3]. Use the invariant culture.
    //   Hint: static abstract members, T.TryParse(text, provider, out value).
    public static List<T> ParseAll<T>(IEnumerable<string> inputs) where T : IParsable<T>
    {
        throw new NotImplementedException("TODO");
    }
}
