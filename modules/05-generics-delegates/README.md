# 05 · Generics, delegates and events

**Level:** intermediate · **Time:** 2 hours · **Prerequisites:** 01–03

<!-- real-world:start -->
## Real-world example

**The situation.** The tag reader has `ReadIntTag`, `ReadFloatTag` and `ReadBoolTag`: the same read,
convert, check and log code, three times. Last month's fix went into two of the three.

**What goes wrong.** Copy-paste drifts. And the alarm screen subscribes to `TagChanged` every time
it opens but never unsubscribes. After a shift of opening and closing it, every change is handled 30
times and memory climbs until the PC is restarted.

**The solved pattern.** **Write it once, and pass the part that differs.** Generics let one method
work for every type (`Read<T>`). Delegates pass behaviour in as a value (`Func<string, T> parse`).
Events are a subscription you must undo, like a callback you register with a driver. Exercise 1 is a
generic cache, 2 does maths on any number type, 3 passes functions around, 4 is an event bus you can
leave, and 5 parses any type with one method.

**Interview version:** "Implement an LRU cache." Exercise 1 does exactly that, because it is the
clearest way to learn generics.
**Job version:** you use the cache that ships with .NET (module 27), and you spend generics on one
tag reader that replaces three.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

**Generics** let you write code once and use it with many types. `List<T>` is the famous example:
`T` is a blank to be filled in. `List<int>` is a list of whole numbers, `List<string>` a list of
text, and the compiler checks each one separately. Think of a shipping container: one design,
and a label on the side says what this particular one holds.

**Constraints** (`where T : ...`) are the small print on the blank: "T can be anything, as long
as it is a number", or "as long as it can be compared". They are what allow you to call methods
on a `T` you know nothing else about.

**Delegates** are values that hold a function. Once a function is a value you can store it in a
variable, pass it to another method, or return it. The two you will use constantly:

- `Func<int, string>`: a function that takes an `int` and returns a `string`.
- `Action<string>`: a function that takes a `string` and returns nothing.

```mermaid
flowchart LR
    subgraph "Generic type: one blueprint"
      G["Cache&lt;TKey, TValue&gt;"]
    end
    G --> A["Cache&lt;string, int&gt;"]
    G --> B["Cache&lt;int, Customer&gt;"]
    G --> C["Cache&lt;Guid, byte[]&gt;"]
```

```mermaid
flowchart LR
    F["Func&lt;int, int&gt; double = x =&gt; x * 2"] --> P["pass it to a method"]
    F --> S["store it in a field or dictionary"]
    F --> R["return it from a method"]
    P --> Call["...which calls it later: double(21)"]
```

A **closure** is a function that remembers variables from the place where it was created, even
after that place has finished running. It is how `Memoize` in exercise 3 keeps its private cache.

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **generic** | written with a type placeholder (`T`) that is filled in when used |
| **type parameter** | the placeholder itself: the `T` in `List<T>` |
| **constraint** | a rule the placeholder must satisfy: `where T : notnull`, `where T : INumber<T>` |
| **delegate** | a type whose values are functions |
| **`Func<...>` / `Action<...>`** | the ready-made delegate types: `Func` returns a value, `Action` does not |
| **lambda** | a function written inline: `x => x + 1` |
| **higher-order function** | a function that takes or returns another function |
| **closure** | a lambda that captures and remembers outside variables |
| **event** | a notification that something happened, which other code can subscribe to |
| **subscribe / publish** | register interest in an event / announce that it happened |
| **static abstract member** | an interface can require a *static* method, so generic code can call `T.Parse(...)` |
| **O(1)** | "constant time": takes the same time whether there are 10 items or 10 million |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> Generics, delegates, events, `Func` and `Action`, and variance are identical. Static abstract
> interface members and generic math (`INumber<T>`) need the modern runtime and do not exist on
> Framework. Default interface methods do not either.
>
> More: [module 22, .NET Framework for modern .NET developers](../22-dotnet-framework/README.md).

## The short version, for experienced developers

Generics look the same as in TypeScript and behave very differently underneath: they are **real at
runtime**. That one fact is why `IRepository<Order>` can be resolved from a DI container, why
`List<int>` does not box, and why you can call static methods on `T`.

## TypeScript → C#

| TypeScript | C# |
| --- | --- |
| `function f<T>(x: T): T` | `T F<T>(T x)` |
| `<T extends HasId>` | `where T : IHasId` |
| `<T extends object>` | `where T : class` |
| no equivalent | `where T : struct`, `where T : new()`, `where T : notnull`, `where T : unmanaged` |
| `(a: number) => string` | `Func<int, string>` |
| `(a: number) => void` | `Action<int>` |
| `(a: number) => boolean` | `Func<int, bool>` or `Predicate<int>` |
| `EventEmitter` / `addEventListener` | `event EventHandler<T>` with `+=` / `-=` |
| `keyof`, mapped and conditional types | **nothing**. C# generics are far less expressive at the type level |
| erased at runtime | reified: `typeof(T)`, `default(T)`, `new T()`, `T.Parse(...)` all work |

What you lose: structural tricks (`Pick`, `Partial`, `keyof`). What you gain: runtime identity,
performance, and source generators (module 17) for the metaprogramming you would otherwise miss.

## Variance in one paragraph

`IEnumerable<out T>`: a producer. A sequence of strings *is* a sequence of objects (covariant).
`Action<in T>` / `IComparer<in T>`: a consumer. Something that handles any object can handle a
string (contravariant). `List<T>`: both reads and writes, so it is invariant, unlike TS arrays,
which are unsoundly covariant. Rule of thumb: accept `IEnumerable<T>` / `IReadOnlyList<T>` in
parameters and variance just works.

## Static abstract members and generic math

Interfaces can require static members, so generic code can say `T.Zero`, `a + b` or `T.Parse(s)`:

```csharp
static T Sum<T>(IEnumerable<T> xs) where T : INumber<T>
{
    var total = T.Zero;
    foreach (var x in xs) total += x;
    return total;
}
```

Useful interfaces: `INumber<T>`, `IParsable<T>`, `ISpanParsable<T>`, `IComparable<T>`, `IEquatable<T>`.

## Delegates, lambdas, closures

A delegate is a typed function reference. You will almost always use the built-in `Func<...>` and
`Action<...>`. Lambdas close over **variables**, as in JS, with one wrinkle: a `for` loop has one
variable for all iterations, `foreach` has a fresh one each time. Mark a lambda `static` to make
accidental captures a compile error on hot paths.

## Events

`event` is the observer pattern in the language. The publisher holds a reference to every
subscriber, so a long-lived publisher keeps short-lived subscribers alive until they `-=`. That is
the classic .NET memory leak. Returning an `IDisposable` subscription (exercise 4) is the modern fix.

## Run it

```bash
dotnet test --project modules/05-generics-delegates --filter-namespace "*.Examples"
dotnet test --project modules/05-generics-delegates --filter-namespace "*.Tests"
```

## Exercises, step by step

Open `Exercises/Generics.cs`.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `LruCache<TKey, TValue>`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

A cache remembers answers so you do not have to work them out again. This one has room for only `capacity` entries. When it is full and a new entry arrives, it throws out the entry that was **used longest ago** (LRU = least recently used). Both reading and writing count as "using".

**New ideas you will use**

- `Dictionary<TKey, ...>` finds an entry by key instantly, but has no idea of order.
- `LinkedList<T>` keeps an order and can move or remove a node instantly **if you already hold the node**.
- Combine them: the dictionary maps each key to its node in the list. The front of the list is the most recently used.

**A plan in plain words**

1. Constructor: reject a capacity below 1 and store it.
2. `TryGet`: look up the node. If found, move it to the front and return its value with `true`. If not, return `false`.
3. `Set`: if the key exists, remove its old node. Otherwise, if the cache is full, remove the last node of the list and its key from the dictionary. Then add the new entry at the front and store its node in the dictionary.

<details>
<summary>Hint 1</summary>

Fields: `Dictionary<TKey, LinkedListNode<(TKey Key, TValue Value)>> _map` and `LinkedList<(TKey Key, TValue Value)> _order`. The node stores the key too, so that when you evict the last node you know which dictionary key to remove.

</details>

<details>
<summary>Hint 2</summary>

Moving to the front: `_order.Remove(node); _order.AddFirst(node);`

</details>

<details>
<summary>Hint 3</summary>

`_map[key] = _order.AddFirst((key, value));` because `AddFirst` returns the new node.

</details>

**Common mistakes**

- Evicting when **updating** an existing key in a full cache. Replacing a value does not need more room.
- Forgetting that a successful `TryGet` changes the order. The tests read a key and then check which one gets evicted.

**Check it:** `make test M=05 EX=1` &nbsp;·&nbsp; Windows: `.\course test 05 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `Numeric.Sum` and `Average`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Write `Sum` and `Average` once, so they work for `int`, `long`, `double`, `decimal` and every other number type.

**New ideas you will use**

- `where T : INumber<T>` says "T is a number type", which allows `+`, `/` and `T.Zero` on values of type `T`.
- `T.Zero` is "zero in whatever type T is".
- `T.CreateChecked(count)` converts another number (here an `int` count) into type `T`.

**A plan in plain words**

1. `Sum`: start at `T.Zero`, add each value, return the total.
2. `Average`: also count the items. If there were none, throw `InvalidOperationException`. Otherwise divide the total by the count converted to `T`.

<details>
<summary>Hint 1</summary>

`var total = T.Zero; foreach (var value in values) total += value;`

</details>

<details>
<summary>Hint 2</summary>

`return total / T.CreateChecked(count);`

</details>

**Common mistakes**

- Averaging ints gives an int: the average of 1 and 2 is 1, because integer division drops the remainder. That is the intended behaviour here; the tests say so.
- Returning 0 for an empty sequence. There is no meaningful average of nothing, and LINQ's own `Average` throws too.

**Check it:** `make test M=05 EX=2` &nbsp;·&nbsp; Windows: `.\course test 05 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · `Functional.Compose` and `Memoize`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Two small functions that build functions. `Compose(f, g)` returns a function that runs `f` and feeds its result into `g`. `Memoize(f)` returns a version of `f` that remembers every answer, so the real `f` runs at most once per distinct input.

**New ideas you will use**

- A method can **return a lambda**. The caller gets a function to call later.
- The lambda can use variables from the method that created it. That is a closure. Here the captured variable is the cache dictionary.

**A plan in plain words**

1. `Compose`: return a lambda that takes `x` and returns `second(first(x))`.
2. `Memoize`: create a dictionary. Return a lambda that looks the argument up; on a miss it calls the function and stores the result; either way it returns the stored result.

<details>
<summary>Hint 1</summary>

`return x => second(first(x));`

</details>

<details>
<summary>Hint 2</summary>

`var cache = new Dictionary<T, TResult>(); return arg => { if (!cache.TryGetValue(arg, out var result)) { result = function(arg); cache[arg] = result; } return result; };`

</details>

**Common mistakes**

- Creating the dictionary **inside** the returned lambda. Then every call gets a fresh, empty cache and nothing is ever remembered.

**Check it:** `make test M=05 EX=3` &nbsp;·&nbsp; Windows: `.\course test 05 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · `EventBus`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

A noticeboard inside your program. Code that is interested in an event type calls `Subscribe<OrderPlaced>(handler)`. Code that has news calls `Publish(new OrderPlaced(...))`, and every handler for that type runs. `Subscribe` returns an object that removes the handler when disposed.

**New ideas you will use**

- `typeof(TEvent)` gives the type as a value, usable as a dictionary key.
- `Action<TEvent>` is "a function that takes a TEvent". All delegates can be stored as the base type `Delegate` and cast back.
- `IDisposable` has one method, `Dispose()`. Returning one is the standard way to say "call this to undo what you just did".

**A plan in plain words**

1. Keep a `Dictionary<Type, List<Delegate>>`.
2. `Subscribe`: find or create the list for `typeof(TEvent)`, add the handler, and return a disposable that removes it.
3. `Publish`: find the list (nothing to do if there is none), and call each handler in order.

<details>
<summary>Hint 1</summary>

Write a small private class `Subscription : IDisposable` that holds an `Action` to run on dispose, and sets it to `null` afterwards so a second `Dispose()` does nothing.

</details>

<details>
<summary>Hint 2</summary>

Loop over a **copy**: `foreach (var handler in list.ToArray()) ((Action<TEvent>)handler)(evt);`

</details>

**Common mistakes**

- Looping over the live list. If a handler unsubscribes during the loop, .NET throws "Collection was modified". The copy avoids it.

**Check it:** `make test M=05 EX=4` &nbsp;·&nbsp; Windows: `.\course test 05 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · `Parsing.ParseAll<T>`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Given a list of strings, return the ones that can be read as a `T`, converted to `T`, and silently skip the rest. `ParseAll<int>(["1", "x", "3"])` gives `[1, 3]`. It must work for `int`, `double`, `Guid`, `DateOnly`: anything that can parse itself.

**New ideas you will use**

- `IParsable<T>` is an interface with a **static** method `T.TryParse(text, provider, out value)`. Number and date types in .NET all implement it.
- `CultureInfo.InvariantCulture` means "do not use this computer's regional settings" (in some countries `1,5` is one and a half).

**A plan in plain words**

1. Make an empty `List<T>`.
2. For each input, call `T.TryParse` with the invariant culture. If it returns `true`, add the value.
3. Return the list.

<details>
<summary>Hint 1</summary>

`if (T.TryParse(input, CultureInfo.InvariantCulture, out var value)) results.Add(value);`

</details>

**Common mistakes**

- Passing `null` as the provider uses the machine's culture, and the tests then pass on your laptop and fail on a server set to German or French.

**Check it:** `make test M=05 EX=5` &nbsp;·&nbsp; Windows: `.\course test 05 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- Each value-type instantiation (`List<int>`, `List<long>`) gets its own JIT-compiled code: fast,
  no boxing. Reference types share one copy.
- Constrain to the weakest interface you need. `where T : class` just to allow `null` is usually
  better expressed as `T?`.
- Don't expose `List<T>` or `Dictionary<K, V>` from a public API; you can never change it later.
- A `Func<Task>` that someone invokes without awaiting is a fire-and-forget bug in disguise.
