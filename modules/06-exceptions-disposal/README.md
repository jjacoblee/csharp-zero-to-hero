# 06 · Exceptions, `Result` and resource management

**Level:** intermediate · **Time:** 1.5 hours · **Prerequisites:** 01–05

<!-- real-world:start -->
## Real-world example

**The situation.** After the collector crashes, COM3 stays "in use" until someone reboots the PC.
The log is full of `catch (Exception) { }` around every call, so yesterday's real error is gone.

**What goes wrong.** The port is closed only on the happy path, so any exception leaves it open.
Catch-all blocks swallow real bugs. And exceptions are used for "this barcode is not valid", which
happens 200 times a shift and makes the log useless.

**The solved pattern.** **Release on every path, and separate expected failures from bugs.** `using`
closes a port, file or connection however the block ends. A failure you expect, like bad input, is a
normal return value (a `Result`). Exceptions are for bugs and broken environments, and they are
caught in one place at the top, logged with their details. Exercises 1 and 2 build `Result`, 3 and 4
clean up resources, and 5 falls back without hiding what went wrong.

**Interview version:** "What is the difference between `finally` and `Dispose`?"
**Job version:** a port that is free the moment the program stops, and a log where the one real
error is not buried under 200 expected ones.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

Things go wrong in two different ways, and good code treats them differently.

- **Unexpected failures.** The disk is full, the network dropped, there is a bug. The current
  work cannot sensibly continue. C# handles these with **exceptions**: an error object is
  *thrown*, and it travels up through the methods that called each other until some code
  *catches* it. If nobody does, the program (or the web request) stops.
- **Expected failures.** The user typed letters into the age box. That is not a crisis, it is
  Tuesday. For these, return an ordinary value that says "it failed, and here is why". That is
  the **Result pattern**.

```mermaid
flowchart TD
    Q{"Could a reasonable caller<br/>expect this to happen?"}
    Q -- "yes: bad input, not found,<br/>a business rule says no" --> R["Return a Result / use TryXxx<br/>the caller handles it right there"]
    Q -- "no: bug, broken infrastructure,<br/>impossible state" --> E["Throw an exception<br/>let it travel to a place that can deal with it"]
```

How an exception travels:

```mermaid
sequenceDiagram
    participant A as Controller
    participant B as Service
    participant C as Repository
    A->>B: Save(order)
    B->>C: Write(order)
    C--xB: throws IOException
    Note over B: no matching catch here: keeps going up
    B--xA: (still travelling)
    Note over A: catch: log it, return a 500 error
```

The second half of the module is about **resources**: things the operating system lends you and
wants back, such as files, network connections and database transactions. The pattern is called
**dispose**. A type that owns a resource implements `IDisposable`, and `using` guarantees the
clean-up runs when you are done, even if an exception was thrown.

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **exception** | an object describing an error; throwing one stops normal flow |
| **`throw`** | raise an exception |
| **`try` / `catch`** | "try this; if a matching exception is thrown, run this instead" |
| **`finally`** | code that runs whether or not an exception happened |
| **exception filter (`when`)** | an extra condition on a `catch`; if false, the catch is skipped |
| **stack trace** | the list of method calls that led to the error. Your best debugging clue |
| **inner exception** | the original error, kept inside a new, more meaningful one |
| **Result** | a return value that is either a success with a value or a failure with a reason |
| **guard clause** | a check at the top of a method that rejects bad input early |
| **resource** | something limited that must be given back: file handle, connection, lock |
| **`IDisposable` / `Dispose()`** | the standard "give it back now" method |
| **`using`** | calls `Dispose()` for you at the end of the block |
| **idempotent** | doing it twice has the same effect as doing it once |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> Exceptions, `try`/`finally`, `using` statements and `IDisposable` are identical. The `using var x
> = ...;` declaration form is C# 8, so on Framework you write `using (var x = ...) { }` with a
> block. `IAsyncDisposable` and `await using` are not available without a package, so asynchronous
> clean-up is done by an explicit `CloseAsync`-style method. `ArgumentNullException.ThrowIfNull`
> does not exist: write the `if` yourself.
>
> More: [module 22, .NET Framework for modern .NET developers](../22-dotnet-framework/README.md).

## The short version, for experienced developers

Two topics that TypeScript mostly lets you ignore and .NET does not: a **typed exception
hierarchy** with real semantics, and **deterministic cleanup** of things the garbage collector does
not manage.

## TypeScript → C#

| TypeScript | C# |
| --- | --- |
| `throw new Error("x")` | `throw new InvalidOperationException("x")`: pick a meaningful type |
| `catch (e) { if (e instanceof X) ... }` | `catch (X e)` clauses, most specific first |
| `new Error("x", { cause })` | `new MyException("x", innerException)` |
| rethrow: `throw e` | `throw;` (**not** `throw e;`, which resets the stack trace) |
| `finally` | `finally` |
| `try { } finally { r.close() }` / `using` (TS 5.2) | `using var r = ...;` → `IDisposable.Dispose()` |
| `await using` | `await using var r = ...;` → `IAsyncDisposable` |
| rejected promise | faulted `Task`; `await` rethrows |
| `type Result = { ok: true, value } \| { ok: false, error }` | a `Result<T>` type (exercise 1) |

## Which exception do I throw?

| Situation | Type |
| --- | --- |
| Caller passed a bad argument | `ArgumentException`, `ArgumentNullException`, `ArgumentOutOfRangeException` |
| Object is in the wrong state for this call | `InvalidOperationException` |
| Used after disposal | `ObjectDisposedException` |
| Not written yet / not supported by design | `NotImplementedException` / `NotSupportedException` |
| Cancelled | `OperationCanceledException` |
| Your domain rule was violated | your own exception type, or better a `Result` |

Never throw or catch bare `Exception` in normal code, never catch `NullReferenceException` (fix the
bug), and never swallow `OperationCanceledException`.

The one-line guards cover most validation:

```csharp
ArgumentNullException.ThrowIfNull(order);
ArgumentException.ThrowIfNullOrWhiteSpace(name);
ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
ObjectDisposedException.ThrowIf(_disposed, this);
```

## Exceptions vs results

Exceptions are for the **unexpected**: bugs, broken infrastructure, violated preconditions. They are
slow (microseconds, stack capture) and invisible in signatures. For outcomes that are a normal part
of the flow, such as validation failures, "not found" or a declined payment, return a value: the
`TryXxx(out result)` pattern, a nullable, or a `Result<T>`. In an API this maps cleanly: results
become 4xx responses, exceptions become a 500 from one global handler (module 09).

## `IDisposable`: cleanup you can count on

The GC frees memory, eventually. It knows nothing about file handles, sockets, database
connections, locks or timers. Anything holding one implements `IDisposable`, and whoever *creates*
it must dispose it, normally with `using`:

```csharp
using var connection = new SqlConnection(cs);   // disposed at end of scope, even on exception
await using var tx = await connection.BeginTransactionAsync(ct);
```

Ownership rules:

- You `new` it → you dispose it.
- The DI container created it → the container disposes it (at scope end for scoped, at shutdown
  for singletons). Do **not** dispose injected services.
- You were handed it as a parameter → not yours.
- Your class owns a disposable field → your class implements `IDisposable` and forwards.

`Dispose` must be safe to call twice. Finalizers (`~MyType()`) are almost never needed in modern
code; `SafeHandle` covers the unmanaged cases.

## Run it

```bash
dotnet test --project modules/06-exceptions-disposal --filter-namespace "*.Examples"
dotnet test --project modules/06-exceptions-disposal --filter-namespace "*.Tests"
```

## Exercises, step by step

Open `Exercises/Errors.cs`.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `Result<T>`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Build a small type that represents the outcome of an operation that can fail in an expected way. A `Result<int>` is either `Ok(42)` or `Fail("some reason")`. The fields, constructor and the two factory methods are given. You write the five members that read and transform it.

**New ideas you will use**

- A **conditional expression**: `condition ? a : b` gives `a` when the condition is true, otherwise `b`.
- `throw` can be used as an expression: `IsSuccess ? _value! : throw new ...`.
- `Func<T, TOut>` is a function from `T` to `TOut`, passed in as a parameter.

**A plan in plain words**

1. `Value`: return the value if this is a success, otherwise throw `InvalidOperationException`.
2. `Error`: the mirror image. Return the error if this is a failure, otherwise throw.
3. `Map(f)`: on success return `Ok(f(value))`. On failure return a `Fail` with the same error (of the new type).
4. `Bind(next)`: on success return whatever `next(value)` returns (it is already a Result). On failure pass the error along.
5. `Match(onSuccess, onFailure)`: call the matching function and return what it returns.

<details>
<summary>Hint 1</summary>

`return IsSuccess ? Result<TOut>.Ok(map(_value!)) : Result<TOut>.Fail(_error!);`

</details>

<details>
<summary>Hint 2</summary>

The only difference between `Map` and `Bind`: `Map`'s function returns a plain value that you wrap in `Ok`. `Bind`'s function already returns a `Result`, so you return it as it is.

</details>

**Common mistakes**

- Calling the function on a failure. On the failure path there is no value to give it.

**Check it:** `make test M=06 EX=1` &nbsp;·&nbsp; Windows: `.\course test 06 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `Signup.ParseAge`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Validate an age typed into a form. There are three ways it can be wrong and each has its own message (listed in the exercise comment). Wrong input returns a failed `Result`. Nothing is thrown.

**New ideas you will use**

- **Guard clauses**: check one thing, return early if it is wrong, and continue. The "happy path" ends up at the bottom, unindented.
- A **range pattern**: `age is < 0 or > 150`.

**A plan in plain words**

1. Blank or null → fail with "Age is required".
2. Not a whole number → fail with "Age must be a number".
3. Out of range → fail with "Age must be between 0 and 150".
4. Otherwise → `Ok(age)`.

<details>
<summary>Hint 1</summary>

`if (!int.TryParse(input, out var age)) return Result<int>.Fail("Age must be a number");`

</details>

**Common mistakes**

- The messages are compared exactly by the tests. Copy them from the comment.

**Check it:** `make test M=06 EX=2` &nbsp;·&nbsp; Windows: `.\course test 06 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · `TempFile`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

A class that creates an empty temporary file when constructed and deletes it when disposed. It is the smallest realistic example of owning a resource.

**New ideas you will use**

- `IDisposable` means the class has a `Dispose()` method that releases what it holds.
- `Path.GetTempPath()` is the system's temp folder; `Guid.NewGuid()` gives a unique name.
- `ObjectDisposedException.ThrowIf(_disposed, this);` is the standard "you are using me after I was disposed" check.

**A plan in plain words**

1. Constructor: build a unique path in the temp folder and create an empty file there.
2. `Path` property: throw if disposed, otherwise return the path.
3. `Dispose`: if already disposed, return. Otherwise set the flag and delete the file.

<details>
<summary>Hint 1</summary>

Inside this class the name `Path` means your property, so write the framework class in full: `System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"m06-{Guid.NewGuid():N}.tmp")`.

</details>

<details>
<summary>Hint 2</summary>

`File.WriteAllBytes(_path, []);` creates an empty file. `File.Delete(path)` does nothing if the file is already gone, which is exactly what you want.

</details>

**Common mistakes**

- Setting `_disposed = true` after deleting. If the delete throws, a retry would try again on a half-released object. Set the flag first.

**Check it:** `make test M=06 EX=3` &nbsp;·&nbsp; Windows: `.\course test 06 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · `CompositeDisposable`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

A bag of disposables that is itself disposable. Disposing the bag disposes everything in it, in the **reverse** of the order they were added, the way nested `using` blocks unwind. If one of them throws, the others must still be disposed, and afterwards you report all failures together.

**New ideas you will use**

- A `for` loop counting down: `for (var i = items.Count - 1; i >= 0; i--)`.
- `try`/`catch` **inside** the loop, so that one failure does not end the loop.
- `AggregateException` wraps a list of exceptions into one.

**A plan in plain words**

1. `Add`: throw `ObjectDisposedException` if already disposed, otherwise add to the list.
2. `Dispose`: return if already disposed; set the flag.
3. Walk the list backwards. Dispose each item inside `try`; on `catch`, add the exception to an errors list.
4. After the loop, if there were errors, throw one `AggregateException` containing them.

<details>
<summary>Hint 1</summary>

`List<Exception>? errors = null;` and in the catch `(errors ??= []).Add(ex);` creates the list only when the first error happens.

</details>

**Common mistakes**

- Throwing from inside the loop. Everything not yet disposed would leak.
- Going forwards. A transaction must be closed before the connection it lives on.

**Check it:** `make test M=06 EX=4` &nbsp;·&nbsp; Windows: `.\course test 06 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · `Safe.OrFallback` and `Safe.Save`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Two small exercises in catching precisely. `OrFallback` returns a default value for exactly one kind of failure (a `TransientException` marked retryable) and lets everything else through. `Save` converts a low-level `IOException` into a `StorageException` that names what was being saved and keeps the original inside.

**New ideas you will use**

- `catch (SomeException ex) when (ex.SomeProperty)` catches only when the filter is true.
- Catching a base type also catches its subclasses: `catch (IOException)` covers `FileNotFoundException` too.
- Passing the original exception as the second constructor argument stores it as `InnerException`.

**A plan in plain words**

1. `OrFallback`: `try` return `operation()`. Catch `TransientException` only `when` it is retryable, and return the fallback.
2. `Save`: `try` run `write()`. Catch `IOException` and throw a new `StorageException` with the required message and the caught exception.

<details>
<summary>Hint 1</summary>

`catch (TransientException ex) when (ex.IsRetryable) { return fallback; }`

</details>

<details>
<summary>Hint 2</summary>

`catch (IOException ex) { throw new StorageException($"Could not save '{name}'", ex); }`

</details>

**Common mistakes**

- `catch (Exception)` in either method. Swallowing errors you do not understand hides bugs; the tests throw other exceptions to make sure they escape.
- Throwing the new exception without the inner one. Whoever debugs it later loses the real cause.

**Check it:** `make test M=06 EX=5` &nbsp;·&nbsp; Windows: `.\course test 06 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- Catch where you can **add value** (retry, translate, add context, compensate). Otherwise let it
  bubble to the global handler, which logs it once with the full stack.
- `catch (Exception) { log; throw; }` at every layer produces five log entries per failure.
- Exception filters (`when`) run before unwinding, so a crash dump still shows the original stack.
- A missing `using` on `HttpResponseMessage`, `Stream` or `DbConnection` is a slow leak that only
  shows under load. Enable analyzer CA2000 for a hint.
- `async` + `using`: the resource stays alive across awaits, which is what you want, as long as
  every task that uses it is awaited inside the block.
