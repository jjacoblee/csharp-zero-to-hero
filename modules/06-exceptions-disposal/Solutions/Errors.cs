namespace M06.Errors.Solutions;

// EXERCISE 1: The Result pattern: errors as values for failures that are EXPECTED
//   (validation, "not found", business rules). The scaffold is given; implement the members.
//   - Value throws InvalidOperationException on a failure; Error throws it on a success
//   - Map transforms the value of a success and passes a failure through untouched
//   - Bind chains another Result-returning step (it is `flatMap` / promise chaining)
//   - Match forces the caller to handle both cases
public sealed class Result<T>
{
    private readonly T? _value;
    private readonly string? _error;

    private Result(bool isSuccess, T? value, string? error) => (IsSuccess, _value, _error) = (isSuccess, value, error);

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
}

public static class Signup
{
    // EXERCISE 2: Validation without exceptions. Return:
    //   null / blank           -> Fail("Age is required")
    //   not a whole number     -> Fail("Age must be a number")
    //   outside 0..150         -> Fail("Age must be between 0 and 150")
    //   otherwise              -> Ok(age)
    public static Result<int> ParseAge(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return Result<int>.Fail("Age is required");
        if (!int.TryParse(input, out var age)) return Result<int>.Fail("Age must be a number");
        if (age is < 0 or > 150) return Result<int>.Fail("Age must be between 0 and 150");
        return Result<int>.Ok(age);
    }
}

// EXERCISE 3: Owning a resource. TempFile creates an empty file in the system temp folder and
//   deletes it on Dispose.
//   - Path returns the file path; after Dispose it throws ObjectDisposedException
//   - Dispose is idempotent (calling it twice is fine) and does not throw if the file is already gone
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

// EXERCISE 4: Dispose many things as one.
//   - Add(d) registers a disposable; after the composite is disposed, Add throws ObjectDisposedException
//   - Dispose disposes everything in REVERSE order of registration (like nested `using`s)
//   - one failing Dispose must not stop the others; afterwards throw ONE AggregateException
//     containing every failure (in the order they happened)
//   - a second Dispose does nothing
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

public sealed class TransientException(string message, bool isRetryable) : Exception(message)
{
    public bool IsRetryable { get; } = isRetryable;
}

public sealed class StorageException(string message, Exception inner) : Exception(message, inner);

public static class Safe
{
    // EXERCISE 5a: Return operation(), or `fallback` when it throws a TransientException whose
    //   IsRetryable is true. EVERYTHING else must escape untouched. Use an exception filter (`when`).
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

    // EXERCISE 5b: Translate low-level failures at a boundary. Run the action; if it throws an
    //   IOException (or a subclass), throw a StorageException with message
    //   "Could not save '<name>'" and the original as InnerException. Other exceptions escape as-is.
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
}
