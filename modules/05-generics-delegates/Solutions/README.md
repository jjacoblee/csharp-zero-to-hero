# Solutions explained · 05 · Generics, delegates and events

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### LruCache, part 1: the two structures and TryGet

*Traced with capacity 2, holding a (older) and b (newer), then TryGet(a)*

![Line-by-line walkthrough of LruCache, part 1: the two structures and TryGet](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Structure 1: a dictionary for finding an entry by key instantly. | `_map = { a, b }` |
| 5 | Structure 2: a linked list that remembers the ORDER of use. Front = most recently used. | `_order = [b, a]`<br>`(front ... back)` |
| 4 | The dictionary does not store values. It stores the list NODE, so we can jump straight into the list. | `_map[a] -> node of a` |
| 17 | TryGet(a): look the node up. | `key = a`<br>`found` |
| 19–20 | Reading counts as using: unhook the node and put it at the front. Both steps are instant. | `_order = [a, b]` |
| 21–22 | Hand the value out through the out parameter. | `value = a's value`<br>`returns true` |
| 25–26 | For a missing key: default value, and false. | `TryGet(z)`<br>`returns false` |

**Why it is written this way**

- Each structure covers the other's weakness: a dictionary finds quickly but has no order; a linked list has order but searches slowly. Together every operation takes constant time.
- A `LinkedList` can remove a node from the middle without shifting anything, as long as you already hold the node. That is why the dictionary stores nodes.
- `where TKey : notnull` is required because dictionary keys cannot be null.

### LruCache, part 2: Set

*Traced with capacity 2, order [a, b], then Set(c)*

![Line-by-line walkthrough of LruCache, part 2: Set](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Is the key already in the cache? Remove returns true and gives us its old node. | `key = c`<br>`existing?  no` |
| 5 | The existing entry would be unhooked from the list, to be re-added at the front with the new value. | `(not this time)` |
| 7 | New key, and the cache is full: someone has to go. | `_map.Count = 2`<br>`_capacity = 2` |
| 9–11 | The back of the list is the least recently used. Remove it from BOTH structures. | `oldest = b`<br>`_order = [a]`<br>`_map = { a }` |
| 14 | Add the new entry at the front; AddFirst returns its node, which goes into the dictionary. | `_order = [c, a]`<br>`_map = { a, c }` |

**Why it is written this way**

- `else if`: eviction only happens for a **new** key. Updating an existing key never pushes anything out.
- The list entry stores the key as well as the value, `(Key, Value)`. Without the key, we could not delete the evicted entry from the dictionary.
- The two structures must always describe the same set of entries. Every branch updates both.

## Exercise 2

### Sum

*Traced with  Sum(new[] { 1.5m, 2.5m })*

![Line-by-line walkthrough of Sum](../media/sol2a.gif)

<sub>[Open as a video](../media/sol2a.mp4) to pause on any step.</sub>

```csharp
public static T Sum<T>(IEnumerable<T> values) where T : INumber<T>
{
    var total = T.Zero;
    foreach (var value in values) total += value;
    return total;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | 'where T : INumber<T>' restricts T to number types. In return the compiler lets us do maths with T. | `T = decimal` |
| 3 | T.Zero is a STATIC member called on the type parameter: the zero of whatever number type T is. | `total = 0` |
| 4 | += works because INumber<T> promises an addition operator. | `value = 1.5`<br>`total = 1.5` |
| 4 | And again for the next value. | `value = 2.5`<br>`total = 4.0` |
| 5 | The same compiled method works for int, double, decimal... | `returns 4.0` |

**Why it is written this way**

- Before generic math you needed one copy of this method per number type. `INumber<T>` lets you write it once.
- `T.Zero` is a *static abstract interface member*: the interface demands that every number type provides it.

### Average

*Traced with  Average(new[] { 1, 2, 4 })*

![Line-by-line walkthrough of Average](../media/sol2b.gif)

<sub>[Open as a video](../media/sol2b.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3–4 | Two running values: the total in T, and a plain int counter. | `T = int`<br>`total = 0`<br>`count = 0` |
| 7–8 | One pass over the values updates both. | `total = 7`<br>`count = 3` |
| 11 | An average of nothing does not exist. Throw, as LINQ's own Average does. | `count == 0?  no` |
| 12 | total is a T, count is an int: they cannot be divided directly. CreateChecked converts the int to T. | `T.CreateChecked(3) = 3`<br>`7 / 3 = 2 (int division)` |

**Why it is written this way**

- `T.CreateChecked(count)` is the generic way to say "this int, as a T". It throws if the value does not fit, instead of silently wrapping around.
- For `int` the division is integer division, exactly as `7 / 3` would be in normal code. The generic method inherits the behaviour of the type.

## Exercise 3

### Compose

*Traced with first = s => s.Length and second = n => n * 2*

![Line-by-line walkthrough of Compose](../media/sol3a.gif)

<sub>[Open as a video](../media/sol3a.mp4) to pause on any step.</sub>

```csharp
public static Func<TA, TC> Compose<TA, TB, TC>(Func<TA, TB> first, Func<TB, TC> second)
{
    return x => second(first(x));
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | Three type parameters describe a chain: first turns A into B, second turns B into C. | `TA = string`<br>`TB = int`<br>`TC = int` |
| 3 | The method returns a NEW function. Nothing is calculated yet. | `composed = x => second(first(x))` |
| 3 | The new function remembers 'first' and 'second'. That is a closure. | `composed holds:`<br>`  first, second` |
| 3 | Later, composed("hello") runs first... | `x = "hello"`<br>`first(x) = 5` |
| 3 | ...and feeds its output into second. | `second(5) = 10`<br>`result = 10` |

**Why it is written this way**

- The type parameters enforce that the pieces fit: the output type of `first` must be the input type of `second`, checked at compile time.
- Functions that build functions are how LINQ, middleware and pipelines are constructed.

### Memoize

*Traced with a slow square function, called with 4, then 4 again*

![Line-by-line walkthrough of Memoize](../media/sol3b.gif)

<sub>[Open as a video](../media/sol3b.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The cache is created ONCE, when Memoize is called. | `cache = { }` |
| 4 | The returned function captures the cache. Every call of it shares that one dictionary. | `fast = arg => ...` |
| 6 | fast(4): is 4 in the cache? No. | `arg = 4`<br>`found?  no` |
| 8–9 | Call the slow function, and remember the answer. | `result = 16`<br>`cache = { 4: 16 }` |
| 11 | Return it. | `returns 16` |
| 6 | fast(4) again: found. TryGetValue fills 'result' and the slow function is NOT called. | `arg = 4`<br>`found: 16`<br>`slow calls so far: 1` |

**Why it is written this way**

- The cache lives in the closure: there is no class and no field, yet the state survives between calls.
- `TryGetValue` does the lookup once. `ContainsKey` followed by `cache[arg]` would search twice.
- This version is not safe for several threads at once. Module 16 builds the thread-safe variant.

## Exercise 4

### EventBus, part 1: Subscribe and Publish

*Traced with one subscriber for OrderPlaced, then Publish(new OrderPlaced(7))*

![Line-by-line walkthrough of EventBus, part 1: Subscribe and Publish](../media/sol4a.gif)

<sub>[Open as a video](../media/sol4a.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | One list of handlers per event TYPE. Delegate is the common base of every Action<T>. | `_handlers = { }` |
| 5–8 | Subscribe<OrderPlaced>(h): no list for this type yet, so create one. | `_handlers = {`<br>`  OrderPlaced: [ ]`<br>`}` |
| 10 | Add the handler to the list. | `OrderPlaced: [h]` |
| 11 | Return an object whose only job is to remove this handler again when disposed. | `returns a Subscription` |
| 16 | Publish(event): find the list for the event's type. Nobody listening? Simply return. | `TEvent = OrderPlaced`<br>`list = [h]` |
| 18 | Loop over a COPY of the list, so a handler may unsubscribe while we are looping. | `snapshot = [h]` |
| 20 | The list stores plain Delegates; cast back to Action<OrderPlaced> and call it. | `h(OrderPlaced(7))` |

**Why it is written this way**

- `typeof(TEvent)` as the dictionary key is what routes each event to the right handlers. Generics are real at run time, so the type is available.
- Changing a list while a `foreach` runs over it throws `InvalidOperationException`. The `ToArray()` snapshot avoids that.
- The cast `(Action<TEvent>)handler` cannot fail: only `Action<TEvent>` values were ever added under that key.

### EventBus, part 2: unsubscribing

*Traced with  using var sub = bus.Subscribe<OrderPlaced>(h);*

![Line-by-line walkthrough of EventBus, part 2: unsubscribing](../media/sol4b.gif)

<sub>[Open as a video](../media/sol4b.mp4) to pause on any step.</sub>

```csharp
private sealed class Subscription(Action unsubscribe) : IDisposable
{
    private Action? _unsubscribe = unsubscribe;

    public void Dispose()
    {
        _unsubscribe?.Invoke();
        _unsubscribe = null;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | A tiny private class. Its constructor receives an action: 'what to do when I am disposed'. | `unsubscribe = () => list.Remove(h)` |
| 3 | The action is kept in a field that can be null. | `_unsubscribe = (the action)` |
| 7 | Dispose: ?. means 'call it if it is not null'. The handler leaves the list. | `list = [ ]` |
| 8 | Then forget the action, so a second Dispose does nothing. | `_unsubscribe = null` |
| 7 | Dispose again: the field is null, ?. skips the call. Safe. | `nothing happens` |

**Why it is written this way**

- Returning an `IDisposable` lets the caller write `using var sub = bus.Subscribe(...)`, and unsubscribing happens automatically at the end of the block.
- `Dispose` must be safe to call more than once. That is a rule every `IDisposable` should follow.
- Forgetting to unsubscribe is the classic memory leak in event code: the bus keeps the handler, and the handler keeps its whole object, alive.

## Exercise 5

### ParseAll

*Traced with  ParseAll<int>(["1", "x", "3"])*

![Line-by-line walkthrough of ParseAll](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | 'where T : IParsable<T>' says: T is a type that knows how to read itself from text. | `T = int` |
| 3 | The results are collected in a list of T. | `results = [ ]` |
| 6 | T.TryParse is a static method called on the type parameter. For T = int it is int.TryParse. | `input = "1"`<br>`value = 1` |
| 8 | Parsed: keep it. | `results = [1]` |
| 6 | "x" is not a number: TryParse returns false and the item is skipped. No exception. | `input = "x"`<br>`skipped` |
| 6–8 | "3" parses. | `input = "3"`<br>`results = [1, 3]` |
| 11 | The same method parses dates, GUIDs, decimals: any type that implements IParsable<T>. | `returns [1, 3]` |

**Why it is written this way**

- One generic method replaces `ParseInts`, `ParseDates`, `ParseGuids`... The constraint is what gives the compiler permission to call `T.TryParse`.
- `CultureInfo.InvariantCulture` makes "1.5" mean the same on every machine. Otherwise a German system would expect "1,5".
