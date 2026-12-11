# Solutions explained · 06 · Exceptions, `Result` and resource management

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### Result<T>, part 1: success or failure

*Traced with  Result<int>.Ok(42)  and  Result<int>.Fail("boom")*

![Line-by-line walkthrough of Result<T>, part 1: success or failure](../media/sol1a.gif)

<sub>[Open as a video](../media/sol1a.mp4) to pause on any step.</sub>

```csharp
private readonly T? _value;
private readonly string? _error;

private Result(bool isSuccess, T? value, string? error) =>
    (IsSuccess, _value, _error) = (isSuccess, value, error);

public bool IsSuccess { get; }

public static Result<T> Ok(T value) => new(true, value, null);

public static Result<T> Fail(string error) => new(false, default, error);

public T Value
{
    get
    {
        return IsSuccess ? _value! : throw new InvalidOperationException($"No value: {_error}");
    }
}

public string Error
{
    get
    {
        return IsSuccess ? throw new InvalidOperationException("A successful result has no error.") : _error!;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1–2 | Two private fields: a value and an error. Only one of them is ever meaningful. | `_value, _error` |
| 4 | The constructor is PRIVATE. Nobody outside can build a Result in an inconsistent state. | `new Result(...) not allowed outside` |
| 8 | Ok(42): success, with a value and no error. | `IsSuccess = true`<br>`_value = 42`<br>`_error = null` |
| 10 | Fail("boom"): failure, with an error and no value. | `IsSuccess = false`<br>`_value = 0`<br>`_error = "boom"` |
| 12–18 | Reading Value of a failure is a bug in the caller, so it throws instead of handing out a meaningless default. | `Fail("boom").Value`<br>`throws: No value: boom` |
| 20–26 | And the mirror image: a success has no Error to read. | `Ok(42).Error`<br>`throws` |

**Why it is written this way**

- A `Result` makes failure part of the **return type**. The caller cannot overlook it, unlike an exception that is only mentioned in documentation.
- The private constructor plus two factory methods guarantee there are exactly two shapes: (value, no error) or (error, no value).
- Use a `Result` for failures you **expect** (invalid input, not found). Keep exceptions for the unexpected (bugs, the disk is gone).

### Result<T>, part 2: Map, Bind, Match

*Traced with  Ok(42)  and  Fail("boom")*

![Line-by-line walkthrough of Result<T>, part 2: Map, Bind, Match](../media/sol1b.gif)

<sub>[Open as a video](../media/sol1b.mp4) to pause on any step.</sub>

```csharp
public Result<TOut> Map<TOut>(Func<T, TOut> map)
{
    return IsSuccess ? Result<TOut>.Ok(map(_value!)) : Result<TOut>.Fail(_error!);
}

public Result<TOut> Bind<TOut>(Func<T, Result<TOut>> next)
{
    return IsSuccess ? next(_value!) : Result<TOut>.Fail(_error!);
}

public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<string, TOut> onFailure)
{
    return IsSuccess ? onSuccess(_value!) : onFailure(_error!);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1–4 | Map: if successful, transform the value. If failed, pass the error along untouched. | `Ok(42).Map(x => x + 1) = Ok(43)`<br>`Fail(boom).Map(...)  = Fail(boom)` |
| 3 | On a failure the function is never called. The error just changes its type label. | `map not called for a failure` |
| 6–9 | Bind is for a next step that can ITSELF fail: the function returns a Result. | `Ok(42).Bind(Check)  = whatever Check returns`<br>`Fail(boom).Bind(..) = Fail(boom)` |
| 8 | With Map this would become a Result inside a Result. Bind keeps it flat. | `Result<Result<int>>  ->  Result<int>` |
| 11–14 | Match ends the chain: you must supply a function for BOTH cases, so neither can be forgotten. | `Ok(42).Match(v => $"ok {v}", e => e) = "ok 42"`<br>`Fail(boom).Match(...)           = "boom"` |

**Why it is written this way**

- With `Map` and `Bind` a sequence of steps reads as a straight line. The first failure skips all later steps automatically, without a single `if`.
- `Match` is the safe way out of a `Result`: the compiler forces you to say what happens on failure.
- The `!` after `_value` and `_error` tells the compiler what the class already guarantees: in the success branch the value is there.

## Exercise 2

### ParseAge

*Traced with the inputs  "abc",  "200"  and  "42"*

![Line-by-line walkthrough of ParseAge](../media/sol2.gif)

<sub>[Open as a video](../media/sol2.mp4) to pause on any step.</sub>

```csharp
public static Result<int> ParseAge(string? input)
{
    if (string.IsNullOrWhiteSpace(input)) return Result<int>.Fail("Age is required");
    if (!int.TryParse(input, out var age)) return Result<int>.Fail("Age must be a number");
    if (age is < 0 or > 150) return Result<int>.Fail("Age must be between 0 and 150");
    return Result<int>.Ok(age);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The return type announces it: this gives an int, or a reason why not. | `input = "abc"` |
| 3 | Check 1: is there anything at all? | `empty?  no` |
| 4 | Check 2: is it a number? "abc" is not. Return a failure with a message meant for the user. | `Fail("Age must be a number")` |
| 5 | "200" passes checks 1 and 2 but is outside the range. 'is < 0 or > 150' is a pattern. | `input = "200"`<br>`age = 200`<br>`Fail("Age must be between 0 and 150")` |
| 6 | "42" passes everything and is wrapped as a success. | `input = "42"`<br>`Ok(42)` |

**Why it is written this way**

- Each check returns immediately (a **guard clause**), so the code never nests and the happy path is the last line.
- Wrong input from a person is expected, so it is reported as a value, not thrown. The caller can show the message next to the form field.
- The order matters: the range check can only run after parsing has produced a number.

## Exercise 3

### TempFile

*Traced with  using var file = new TempFile();  ... end of block ... Dispose() again*

![Line-by-line walkthrough of TempFile](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public sealed class TempFile : IDisposable
{
    private readonly string _path;
    private bool _disposed;

    public TempFile()
    {
        _path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"m06-{Guid.NewGuid():N}.tmp");
        File.WriteAllBytes(_path, []);
    }

    public string Path
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _path;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        File.Delete(_path); // no-op when the file does not exist
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 6–10 | The constructor takes the resource: it invents a unique path and creates an empty file there. | `_path = /tmp/m06-3f2a....tmp`<br>`file exists`<br>`_disposed = false` |
| 12–19 | While the object is alive, Path returns the location. | `Path = /tmp/m06-3f2a....tmp` |
| 23 | End of the using block: Dispose runs. First question: did we do this already? | `_disposed = false: carry on` |
| 24 | Set the flag BEFORE the clean-up, so a failure half-way cannot lead to a second attempt. | `_disposed = true` |
| 25 | Give the resource back: delete the file. | `file deleted` |
| 23 | A second Dispose finds the flag set and returns at once. Dispose must be safe to repeat. | `_disposed = true: return` |
| 16 | Using the object after disposal is a bug, and it says so clearly. | `Path -> ObjectDisposedException` |

**Why it is written this way**

- The garbage collector frees memory, but it knows nothing about files, connections or locks. `IDisposable` is how an object says "I hold something that must be given back".
- `using` calls `Dispose` at the end of the block even when an exception is thrown, so the file never stays behind.
- `sealed` keeps the pattern simple. A class meant to be inherited needs the longer `Dispose(bool disposing)` pattern.

## Exercise 4

### CompositeDisposable

*Traced with three items added in the order A, B, C, where B throws on Dispose*

![Line-by-line walkthrough of CompositeDisposable](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public sealed class CompositeDisposable : IDisposable
{
    private readonly List<IDisposable> _items = [];
    private bool _disposed;

    public void Add(IDisposable disposable)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _items.Add(disposable);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        List<Exception>? errors = null;
        for (var i = _items.Count - 1; i >= 0; i--)
        {
            try
            {
                _items[i].Dispose();
            }
            catch (Exception ex)
            {
                (errors ??= []).Add(ex);
            }
        }

        _items.Clear();
        if (errors is not null) throw new AggregateException(errors);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 6–10 | Add collects disposables. Adding to an already disposed group is a bug. | `_items = [A, B, C]` |
| 14–15 | Dispose: the usual 'only once' guard. | `_disposed = true` |
| 18 | Loop BACKWARDS: the last thing created is cleaned up first. | `i = 2` |
| 22 | C is disposed. | `disposed: C` |
| 24–27 | B throws. Catch it and remember it, so that A still gets its turn. | `errors = [B's error]` |
| 22 | A is disposed, although B failed. | `disposed: C, A`<br>`errors = [B's error]` |
| 30–31 | Everything has been attempted. NOW report what went wrong, all of it in one exception. | `throws AggregateException` |

**Why it is written this way**

- Reverse order mirrors construction: later objects often depend on earlier ones (a transaction on a connection), so they must go first.
- If the first failure stopped the loop, the remaining items would leak. Cleanup code must try everything.
- `errors ??= []` creates the list only when the first error occurs. In the normal case nothing is allocated.

## Exercise 5

### OrFallback

*Traced with an operation that throws TransientException(IsRetryable: true)*

![Line-by-line walkthrough of OrFallback](../media/sol5a.gif)

<sub>[Open as a video](../media/sol5a.mp4) to pause on any step.</sub>

```csharp
public static T OrFallback<T>(Func<T> operation, T fallback)
{
    try
    {
        return operation();
    }
    catch (TransientException ex) when (ex.IsRetryable)
    {
        return fallback;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | Try the operation. If it works, its value is returned and that is all. | `operation() throws` |
| 7 | The catch names ONE exception type, and the 'when' filter adds a condition on its data. | `TransientException?  yes`<br>`IsRetryable?  yes` |
| 9 | Both true: swallow it and return the fallback value. | `returns fallback` |
| 7 | A TransientException that is NOT retryable fails the filter: it is not caught and travels on. | `IsRetryable = false`<br>`not caught` |
| 7 | Any other exception type, such as a NullReferenceException, was never a candidate. | `other type`<br>`not caught` |

**Why it is written this way**

- Catch the **narrowest** thing you know how to handle. `catch (Exception)` would also hide real bugs behind a harmless-looking fallback.
- The filter is evaluated *before* the stack is unwound. An exception that fails it behaves as if this `catch` did not exist.

### Save

*Traced with a write action that throws IOException("disk full")*

![Line-by-line walkthrough of Save](../media/sol5b.gif)

<sub>[Open as a video](../media/sol5b.mp4) to pause on any step.</sub>

```csharp
public static void Save(string name, Action write)
{
    try
    {
        write();
    }
    catch (IOException ex)
    {
        throw new StorageException($"Could not save '{name}'", ex);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | Run the caller's write action. | `write() throws IOException` |
| 7 | Catch the low-level, technical exception... | `ex = IOException("disk full")` |
| 9 | ...and throw one that speaks the language of this layer: what were we trying to do? | `StorageException(`<br>`  "Could not save 'report'")` |
| 9 | The original is passed as the second argument. It becomes InnerException: nothing is lost. | `InnerException =`<br>`  IOException("disk full")` |

**Why it is written this way**

- Callers of `Save` should not need to know that files are involved. They catch `StorageException`, and the code can later switch to a database without changing them.
- Always pass the original as the inner exception. A wrapped exception without its cause makes production problems nearly impossible to diagnose.
