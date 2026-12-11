from lib import *


class S05E1a(Sol):
    title = "05 · Solution 1 · LruCache, part 1: the two structures and TryGet"
    goal = "Traced with capacity 2, holding a (older) and b (newer), then TryGet(a)"
    module, anchor, rows = "05", "class LruCache<TKey, TValue>", (0, 26)
    steps = [
        (3, "Structure 1: a dictionary for finding an entry by key instantly.", "_map = { a, b }"),
        (4, "Structure 2: a linked list that remembers the ORDER of use. Front = most recently used.", "_order = [b, a]\n(front ... back)"),
        (3, "The dictionary does not store values. It stores the list NODE, so we can jump straight into the list.", "_map[a] -> node of a"),
        (16, "TryGet(a): look the node up.", "key = a\nfound"),
        ((18, 19), "Reading counts as using: unhook the node and put it at the front. Both steps are instant.", "_order = [a, b]"),
        ((20, 21), "Hand the value out through the out parameter.", "value = a's value\nreturns true"),
        ((24, 25), "For a missing key: default value, and false.", "TryGet(z)\nreturns false"),
    ]
    why = [
        "Each structure covers the other's weakness: a dictionary finds quickly but has no order; a linked list has order but searches slowly. Together every operation takes constant time.",
        "A `LinkedList` can remove a node from the middle without shifting anything, as long as you already hold the node. That is why the dictionary stores nodes.",
        "`where TKey : notnull` is required because dictionary keys cannot be null.",
    ]


class S05E1b(Sol):
    title = "05 · Solution 1 · LruCache, part 2: Set"
    goal = "Traced with capacity 2, order [a, b], then Set(c)"
    module, anchor, rows = "05", "class LruCache<TKey, TValue>", (28, 42)
    steps = [
        (2, "Is the key already in the cache? Remove returns true and gives us its old node.", "key = c\nexisting?  no"),
        (4, "The existing entry would be unhooked from the list, to be re-added at the front with the new value.", "(not this time)"),
        (6, "New key, and the cache is full: someone has to go.", "_map.Count = 2\n_capacity = 2"),
        ((8, 10), "The back of the list is the least recently used. Remove it from BOTH structures.", "oldest = b\n_order = [a]\n_map = { a }"),
        (13, "Add the new entry at the front; AddFirst returns its node, which goes into the dictionary.", "_order = [c, a]\n_map = { a, c }"),
    ]
    why = [
        "`else if`: eviction only happens for a **new** key. Updating an existing key never pushes anything out.",
        "The list entry stores the key as well as the value, `(Key, Value)`. Without the key, we could not delete the evicted entry from the dictionary.",
        "The two structures must always describe the same set of entries. Every branch updates both.",
    ]


class S05E2a(Sol):
    title = "05 · Solution 2a · Sum"
    goal = "Traced with  Sum(new[] { 1.5m, 2.5m })"
    module, anchor = "05", "static T Sum<T>("
    steps = [
        (0, "'where T : INumber<T>' restricts T to number types. In return the compiler lets us do maths with T.", "T = decimal"),
        (2, "T.Zero is a STATIC member called on the type parameter: the zero of whatever number type T is.", "total = 0"),
        (3, "+= works because INumber<T> promises an addition operator.", "value = 1.5\ntotal = 1.5"),
        (3, "And again for the next value.", "value = 2.5\ntotal = 4.0"),
        (4, "The same compiled method works for int, double, decimal...", "returns 4.0"),
    ]
    why = [
        "Before generic math you needed one copy of this method per number type. `INumber<T>` lets you write it once.",
        "`T.Zero` is a *static abstract interface member*: the interface demands that every number type provides it.",
    ]


class S05E2b(Sol):
    title = "05 · Solution 2b · Average"
    goal = "Traced with  Average(new[] { 1, 2, 4 })"
    module, anchor = "05", "static T Average<T>("
    steps = [
        ((2, 3), "Two running values: the total in T, and a plain int counter.", "T = int\ntotal = 0\ncount = 0"),
        ((6, 7), "One pass over the values updates both.", "total = 7\ncount = 3"),
        (10, "An average of nothing does not exist. Throw, as LINQ's own Average does.", "count == 0?  no"),
        (11, "total is a T, count is an int: they cannot be divided directly. CreateChecked converts the int to T.", "T.CreateChecked(3) = 3\n7 / 3 = 2 (int division)"),
    ]
    why = [
        "`T.CreateChecked(count)` is the generic way to say \"this int, as a T\". It throws if the value does not fit, instead of silently wrapping around.",
        "For `int` the division is integer division, exactly as `7 / 3` would be in normal code. The generic method inherits the behaviour of the type.",
    ]


class S05E3a(Sol):
    title = "05 · Solution 3a · Compose"
    goal = "Traced with first = s => s.Length and second = n => n * 2"
    module, anchor = "05", "Compose<TA, TB, TC>("
    steps = [
        (0, "Three type parameters describe a chain: first turns A into B, second turns B into C.", "TA = string\nTB = int\nTC = int"),
        (2, "The method returns a NEW function. Nothing is calculated yet.", "composed = x => second(first(x))"),
        (2, "The new function remembers 'first' and 'second'. That is a closure.", "composed holds:\n  first, second"),
        (2, "Later, composed(\"hello\") runs first...", 'x = "hello"\nfirst(x) = 5'),
        (2, "...and feeds its output into second.", "second(5) = 10\nresult = 10"),
    ]
    why = [
        "The type parameters enforce that the pieces fit: the output type of `first` must be the input type of `second`, checked at compile time.",
        "Functions that build functions are how LINQ, middleware and pipelines are constructed.",
    ]


class S05E3b(Sol):
    title = "05 · Solution 3b · Memoize"
    goal = "Traced with a slow square function, called with 4, then 4 again"
    module, anchor = "05", "Memoize<T, TResult>("
    steps = [
        (2, "The cache is created ONCE, when Memoize is called.", "cache = { }"),
        (3, "The returned function captures the cache. Every call of it shares that one dictionary.", "fast = arg => ..."),
        (5, "fast(4): is 4 in the cache? No.", "arg = 4\nfound?  no"),
        ((7, 8), "Call the slow function, and remember the answer.", "result = 16\ncache = { 4: 16 }"),
        (10, "Return it.", "returns 16"),
        (5, "fast(4) again: found. TryGetValue fills 'result' and the slow function is NOT called.", "arg = 4\nfound: 16\nslow calls so far: 1"),
    ]
    why = [
        "The cache lives in the closure: there is no class and no field, yet the state survives between calls.",
        "`TryGetValue` does the lookup once. `ContainsKey` followed by `cache[arg]` would search twice.",
        "This version is not safe for several threads at once. Module 16 builds the thread-safe variant.",
    ]


class S05E4a(Sol):
    title = "05 · Solution 4 · EventBus, part 1: Subscribe and Publish"
    goal = "Traced with one subscriber for OrderPlaced, then Publish(new OrderPlaced(7))"
    module, anchor, rows = "05", "class EventBus", (2, 23)
    steps = [
        (0, "One list of handlers per event TYPE. Delegate is the common base of every Action<T>.", "_handlers = { }"),
        ((4, 7), "Subscribe<OrderPlaced>(h): no list for this type yet, so create one.", "_handlers = {\n  OrderPlaced: [ ]\n}"),
        (9, "Add the handler to the list.", "OrderPlaced: [h]"),
        (10, "Return an object whose only job is to remove this handler again when disposed.", "returns a Subscription"),
        (15, "Publish(event): find the list for the event's type. Nobody listening? Simply return.", "TEvent = OrderPlaced\nlist = [h]"),
        (17, "Loop over a COPY of the list, so a handler may unsubscribe while we are looping.", "snapshot = [h]"),
        (19, "The list stores plain Delegates; cast back to Action<OrderPlaced> and call it.", "h(OrderPlaced(7))"),
    ]
    why = [
        "`typeof(TEvent)` as the dictionary key is what routes each event to the right handlers. Generics are real at run time, so the type is available.",
        "Changing a list while a `foreach` runs over it throws `InvalidOperationException`. The `ToArray()` snapshot avoids that.",
        "The cast `(Action<TEvent>)handler` cannot fail: only `Action<TEvent>` values were ever added under that key.",
    ]


class S05E4b(Sol):
    title = "05 · Solution 4 · EventBus, part 2: unsubscribing"
    goal = "Traced with  using var sub = bus.Subscribe<OrderPlaced>(h);"
    module, anchor, rows = "05", "class EventBus", (25, 34)
    steps = [
        (0, "A tiny private class. Its constructor receives an action: 'what to do when I am disposed'.", "unsubscribe = () => list.Remove(h)"),
        (2, "The action is kept in a field that can be null.", "_unsubscribe = (the action)"),
        (6, "Dispose: ?. means 'call it if it is not null'. The handler leaves the list.", "list = [ ]"),
        (7, "Then forget the action, so a second Dispose does nothing.", "_unsubscribe = null"),
        (6, "Dispose again: the field is null, ?. skips the call. Safe.", "nothing happens"),
    ]
    why = [
        "Returning an `IDisposable` lets the caller write `using var sub = bus.Subscribe(...)`, and unsubscribing happens automatically at the end of the block.",
        "`Dispose` must be safe to call more than once. That is a rule every `IDisposable` should follow.",
        "Forgetting to unsubscribe is the classic memory leak in event code: the bus keeps the handler, and the handler keeps its whole object, alive.",
    ]


class S05E5(Sol):
    title = "05 · Solution 5 · ParseAll"
    goal = 'Traced with  ParseAll<int>(["1", "x", "3"])'
    module, anchor = "05", "ParseAll<T>("
    steps = [
        (0, "'where T : IParsable<T>' says: T is a type that knows how to read itself from text.", "T = int"),
        (2, "The results are collected in a list of T.", "results = [ ]"),
        (5, "T.TryParse is a static method called on the type parameter. For T = int it is int.TryParse.", 'input = "1"\nvalue = 1'),
        (7, "Parsed: keep it.", "results = [1]"),
        (5, "\"x\" is not a number: TryParse returns false and the item is skipped. No exception.", 'input = "x"\nskipped'),
        ((5, 7), "\"3\" parses.", 'input = "3"\nresults = [1, 3]'),
        (10, "The same method parses dates, GUIDs, decimals: any type that implements IParsable<T>.", "returns [1, 3]"),
    ]
    why = [
        "One generic method replaces `ParseInts`, `ParseDates`, `ParseGuids`... The constraint is what gives the compiler permission to call `T.TryParse`.",
        "`CultureInfo.InvariantCulture` makes \"1.5\" mean the same on every machine. Otherwise a German system would expect \"1,5\".",
    ]
