# 15 · Performance: spans, allocations and benchmarks

**Level:** expert · **Time:** 3 hours · **Prerequisites:** 01–05

<!-- real-world:start -->
## Real-world example

**The situation.** The telemetry parser handles 10,000 messages a second from 60 machines and keeps
one CPU core at 100%. The trend screen stutters every few seconds.

**What goes wrong.** Each message is split into strings, substrings and arrays, creating megabytes
of short-lived objects every second. The garbage collector pauses to clean them up, and the screen
stutters with it. Or someone "optimizes" by guessing and makes it slower.

**The solved pattern.** **Measure first, then stop allocating in the one hot path.** A benchmark
(BenchmarkDotNet) shows time and memory per call. `Span<T>` reads a slice of a string or buffer
without copying it, and small buffers come from the stack or a pool. This is how ASP.NET Core's own
request parser is written. Use it in the code that runs 10,000 times a second, not everywhere. All
five exercises do a common job (count, parse, format, clean, check) without creating garbage.

**Interview version:** "What is the Big-O of this algorithm?"
**Job version:** find the one method that allocates 400 MB a minute, fix it, and prove the fix with
a benchmark.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

Most code does not need to be fast. This module is for the small part that does: the code that
runs for every request, every row, every character. Two ideas explain almost all .NET performance
work.

### Idea 1: allocations are not free

Every `new`, every string you build, every array, takes memory from the **heap**. You never free
it yourself: the **garbage collector** (GC) periodically finds objects nobody uses and reclaims
them. That is convenient, but the GC has to do work, and while it works your program briefly
pauses. Code that creates millions of short-lived objects keeps the GC busy.

So the first rule of fast .NET code is: **allocate less**.

```mermaid
flowchart LR
    subgraph S["Stack"]
      direction TB
      s1["local numbers, structs, spans"]
      s2["free: disappears when the method returns"]
    end
    subgraph H["Heap"]
      direction TB
      h1["objects, strings, arrays"]
      h2["cleaned up later by the garbage collector"]
    end
    S -. "references point to" .-> H
```

### Idea 2: a span is a window, not a copy

`"hello world".Substring(6)` creates a **new string** `"world"`: memory is allocated and five
characters are copied. A `Span<T>` (or `ReadOnlySpan<T>`) is instead a *view* onto memory that
already exists: "start here, this many items". Slicing a span costs nothing.

```mermaid
flowchart TB
    M["memory: h e l l o ␣ w o r l d"]
    A["Substring(6)<br/>NEW string 'world' (allocates and copies)"]
    B["AsSpan(6)<br/>a window: start = 6, length = 5 (no allocation)"]
    M --> A
    M --> B
```

### The toolbox

| Tool | Use it when |
| --- | --- |
| `ReadOnlySpan<char>` | reading parts of a string without creating substrings |
| `Span<T>` parameter | letting the caller provide the memory you write into |
| `stackalloc` | you need a small temporary buffer (a few hundred bytes at most) |
| `ArrayPool<T>.Shared` | you need a big temporary buffer: rent it, use it, give it back |
| `string.Create` | building a string by writing its characters directly |
| `SearchValues<T>` | checking for a set of characters very fast |

**Measure first.** Guessing where time goes is wrong more often than right. The tool for
measuring small pieces of code is **BenchmarkDotNet**; `make bench` (Windows: `.\course bench`)
runs the benchmarks in this module and prints time and allocated bytes per call.

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **allocation** | reserving heap memory for a new object |
| **heap / stack** | long-lived shared memory / short-lived per-method memory |
| **garbage collector (GC)** | the runtime part that frees unused heap objects |
| **`Span<T>`** | a window onto a run of memory; cannot be stored in fields or used across `await` |
| **`ReadOnlySpan<T>`** | the same, but read-only. A `string` converts to `ReadOnlySpan<char>` for free |
| **slice** | a smaller window into the same memory: `span[2..5]` |
| **`stackalloc`** | reserve a small buffer on the stack |
| **`ArrayPool<T>`** | a shared stock of reusable arrays |
| **benchmark** | a careful measurement of speed and allocations |
| **hot path** | code that runs so often that its cost matters |
| **SIMD / vectorised** | CPU instructions that process many values at once |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> BenchmarkDotNet works on Framework and can compare both runtimes in one run. `Span<T>` and
> `Memory<T>` come from the `System.Memory` package and are slower there than on modern .NET;
> `ArrayPool<T>` comes from `System.Buffers`. `stackalloc` into a `Span`, `SearchValues`,
> `FrozenDictionary` and many allocation-free overloads are missing. The same code is typically
> several times faster on modern .NET, which is often the business case for migrating.
>
> More: [module 22, .NET Framework for modern .NET developers](../22-dotnet-framework/README.md).

## The short version, for experienced developers

In Node, performance work mostly means "do not block the event loop". In .NET you have real
control over memory: value types, stack allocation, pooled buffers and views over existing
memory. The runtime and ASP.NET Core got dramatically faster over the last five years largely by
**allocating less**, using exactly the tools in this module.

Two rules before anything else:

1. **Measure first.** Intuition about performance is wrong more often than right.
2. **Optimize hot paths only.** Clear code everywhere else. LINQ and strings are fine in 99% of a code base.

## Why allocations matter

Every `new` of a class, every `Substring`, every boxed int, every lambda that captures a variable
lands on the garbage-collected heap. Allocation itself is cheap (a pointer bump). The cost comes
later: the GC must find what is still alive, and gen-0 collections pause your threads. An endpoint
that allocates 1 MB per request at 2,000 requests per second produces 2 GB of garbage per second.
Lower allocation rate → fewer collections → better p99 latency.

## The toolbox

| Tool | What it is | Use it for |
| --- | --- | --- |
| `Span<T>` / `ReadOnlySpan<T>` | a (pointer, length) window over an array, string or stack memory | slicing and parsing without copying |
| `Memory<T>` | the same idea, but storable on the heap and usable across `await` | async I/O buffers |
| `stackalloc` | a buffer on the stack, gone when the method returns | small temporary buffers (≤ ~1 KB) |
| `ArrayPool<T>.Shared` | rent and return arrays | large temporary buffers |
| `string.Create`, `TryFormat`, interpolated-string handlers | write straight into the destination | building strings without intermediates |
| `struct` / `readonly record struct` | value types, stored inline | small data on hot paths, arrays of data |
| `SearchValues<T>` | precomputed vectorized search | "does it contain any of these?" |
| `FrozenDictionary` / `FrozenSet` | read-optimized immutable collections | lookup tables built at startup |
| `[LoggerMessage]`, `System.Text.Json` source generation | compile-time code instead of reflection | logging and JSON on hot paths, Native AOT |

`Span<T>` is a `ref struct`: it lives only on the stack. It cannot be a field of a class, be boxed,
be captured by a lambda, or survive an `await`. The compiler enforces this, which is what makes it
safe. When you need to hold on to memory across an `await`, use `Memory<T>`.

There is no TypeScript equivalent. The closest relative is a `Uint8Array` view over an
`ArrayBuffer` (`subarray` does not copy), but spans work over strings, arrays and stack memory
alike, with bounds checks.

## Measuring

**In tests:** `GC.GetAllocatedBytesForCurrentThread()` before and after is exact and deterministic.
`Support/Measure.cs` wraps it, and this module's tests use it to assert "this method allocates
nothing". Guarding a hot path with such a test stops regressions for free.

**Benchmarks:** BenchmarkDotNet handles warm-up, JIT tiers, statistics and reports allocations.

```bash
dotnet run -c Release --project modules/15-performance/Benchmarks -- --filter "*"
dotnet run -c Release --project modules/15-performance/Benchmarks -- --filter "*Csv*" --job short
```

Read the `Mean`, `Ratio` and `Allocated` columns. Never benchmark a Debug build, and never with
`Stopwatch` around a single call.

**In production:** `dotnet-counters` (GC heap size, allocation rate, gen-0/1/2 counts, thread pool),
`dotnet-trace` + PerfView or speedscope (CPU flame graphs), `dotnet-gcdump` / `dotnet-dump` (what is
on the heap, what is keeping it alive).

## Run it

```bash
dotnet test --project modules/15-performance --filter-namespace "*.Examples"
dotnet test --project modules/15-performance --filter-namespace "*.Tests"
```

The examples print real byte counts to the test output so you can see each cost.

## Exercises, step by step

Open `Exercises/SpanOps.cs`. The tests check two things: the right answer, and the number of bytes allocated. A solution that is correct but allocates will fail the allocation test.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `CountWords`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Count the words in a text. A word is a run of characters that are not whitespace. Do it without creating any object.

**New ideas you will use**

- You can `foreach` over a `ReadOnlySpan<char>` like over a string.
- You do not need to know where words end. Count the moments where a word **begins**: a non-whitespace character that comes after whitespace (or at the very start).

**A plan in plain words**

1. Keep `count = 0` and `inWord = false`.
2. For each character: if it is whitespace, set `inWord = false`.
3. Otherwise, if `inWord` is false, set it to true and add 1 to `count`.

<details>
<summary>Hint 1</summary>

`char.IsWhiteSpace(c)` covers spaces, tabs and line breaks.

</details>

**Common mistakes**

- `text.ToString().Split(' ')`: one new string for the copy, one array, and one string per word.
- Counting spaces and adding 1: wrong for double spaces, leading spaces and empty text.

**Check it:** `make test M=15 EX=1` &nbsp;·&nbsp; Windows: `.\course test 15 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `TryParseCsvInts`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Read whole numbers separated by commas, such as `1, 22,333`, into a buffer that the caller gives you. Report how many you stored. Return `false` if something is not a number or the buffer is too small.

**New ideas you will use**

- The `Try...` pattern: return `bool` for success and give results through `out` parameters. No exceptions for expected failures.
- `line.Split(',')` on a span does not create strings. It yields **ranges** (start and end positions); `line[range]` is the slice.
- `int.TryParse` accepts a `ReadOnlySpan<char>` directly.

**A plan in plain words**

1. Set `written = 0`. If the line is empty or whitespace, return `true`.
2. For each range: if the buffer is already full, or the trimmed slice does not parse, return `false`.
3. Otherwise store the value and move on.
4. After the loop, set `written` to the count and return `true`.

<details>
<summary>Hint 1</summary>

Keep the count in a local variable and assign `written` only at the end, so that it is still 0 when you return `false`.

</details>

**Common mistakes**

- Writing past the end of `destination`. Check `count == destination.Length` **before** storing.

**Check it:** `make test M=15 EX=2` &nbsp;·&nbsp; Windows: `.\course test 15 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · `ToHex`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

Turn bytes into text where each byte becomes two hexadecimal characters: the bytes 0, 255, 26 become `00ff1a`. Allocate only the resulting string.

**New ideas you will use**

- Hexadecimal is base 16, with digits `0-9` then `a-f`. One byte is 8 bits: the upper 4 bits give the first digit, the lower 4 bits the second.
- `b >> 4` shifts the upper half down (a number 0 to 15). `b & 0xF` keeps only the lower half (also 0 to 15).
- `string.Create(length, state, (chars, state) => ...)` allocates the string and lets your function fill its characters.

**A plan in plain words**

1. Length is `bytes.Length * 2`. Pass `bytes` as the state.
2. In the callback, for each byte `i`: `chars[i * 2] = Digits[b >> 4]` and `chars[i * 2 + 1] = Digits[b & 0xF]`, where `Digits` is `"0123456789abcdef"`.

<details>
<summary>Hint 1</summary>

Mark the lambda `static` so it cannot capture variables by accident (a capture would allocate).

</details>

**Common mistakes**

- `sb.Append(b.ToString("x2"))` in a loop: a small string per byte plus the builder's buffers.

**Check it:** `make test M=15 EX=3` &nbsp;·&nbsp; Windows: `.\course test 15 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · `NormalizeWhitespace`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Clean up a text: remove whitespace at both ends, and replace every run of spaces, tabs and line breaks inside it with a single space. `"  hello \t\n  world  "` becomes `"hello world"`.

**New ideas you will use**

- You need a working buffer as long as the input. For short inputs take it from the stack with `stackalloc` (free). For long inputs, rent an array from `ArrayPool<char>.Shared` and return it in a `finally`.
- Do not write a space when you see whitespace. Just remember "a space is pending", and write it right before the next real character. That handles trailing whitespace automatically, because the pending space is then never written.

**A plan in plain words**

1. Choose the buffer: `input.Length <= 256 ? stackalloc char[256] : (rented = ArrayPool<char>.Shared.Rent(input.Length))`.
2. Loop over the input. Whitespace: set `pendingSpace = length > 0` (so leading whitespace is ignored).
3. Other characters: if a space is pending, write `' '` first; then write the character.
4. Return `new string(buffer[..length])`. In `finally`, return the rented array if there is one.

<details>
<summary>Hint 1</summary>

Declare `char[]? rented = null;` before the buffer so the `finally` block can see it.

</details>

**Common mistakes**

- `stackalloc` with a size that depends on user input. A huge input overflows the stack and kills the process; that is why large inputs go to the pool.
- Forgetting to return the rented array. Nothing crashes, but the pool empties and every later `Rent` allocates.

**Check it:** `make test M=15 EX=4` &nbsp;·&nbsp; Windows: `.\course test 15 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · `IsValidSlug`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

A slug is the readable part of a URL, like `my-first-post`. Decide whether a text is a valid slug: not empty, only lower-case letters, digits and `-`, and no `-` at the start or end.

**New ideas you will use**

- `SearchValues.Create("...")` prepares a set of characters for very fast searching. Create it once, in a `static readonly` field.
- `span.ContainsAnyExcept(values)` answers "is there any character that is NOT in the set?".

**A plan in plain words**

1. Create the `SearchValues<char>` field with `abcdefghijklmnopqrstuvwxyz0123456789-`.
2. Return: not empty, **and** first character is not `-`, **and** last character is not `-`, **and** not `ContainsAnyExcept`.

<details>
<summary>Hint 1</summary>

`slug[^1]` is the last character. `&&` stops at the first false condition, so checking `IsEmpty` first protects the index accesses.

</details>

**Common mistakes**

- A regular expression. It works, but it is slower and the exercise forbids it.
- Creating the `SearchValues` inside the method: you pay the setup cost on every call.

**Check it:** `make test M=15 EX=5` &nbsp;·&nbsp; Windows: `.\course test 15 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- The big wins are usually not micro: an N+1 query, a missing index, sync-over-async, a chatty
  API. Check those before reaching for `Span<T>`.
- Async state machines allocate when they actually suspend. `ValueTask` helps only when the
  method usually completes synchronously.
- Closures allocate; `static` lambdas cannot capture. LINQ allocates iterators; fine until measured otherwise.
- Objects of 85,000 bytes or more go to the Large Object Heap, which is collected only with gen 2.
  Big temporary arrays are prime `ArrayPool` candidates.
- Forgetting to return a rented array is a leak of pooling benefit, returning it twice is a
  data-corruption bug. Always `try/finally`.
- Server GC vs workstation GC, `DOTNET_gcServer`, container memory limits and `GCHeapHardLimit`
  matter in Kubernetes (module 20).
- Native AOT (`<PublishAot>true</PublishAot>`) trades reflection for startup time and memory:
  worth knowing for serverless and CLI tools.
