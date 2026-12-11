namespace M06.Errors.Exercises;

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
            throw new NotImplementedException("TODO");
        }
    }

    public string Error
    {
        get
        {
            throw new NotImplementedException("TODO");
        }
    }

    public Result<TOut> Map<TOut>(Func<T, TOut> map)
    {
        throw new NotImplementedException("TODO");
    }

    public Result<TOut> Bind<TOut>(Func<T, Result<TOut>> next)
    {
        throw new NotImplementedException("TODO");
    }

    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<string, TOut> onFailure)
    {
        throw new NotImplementedException("TODO");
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
        throw new NotImplementedException("TODO");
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
        _path = ""; // TODO: create the file
    }

    public string Path
    {
        get
        {
            throw new NotImplementedException("TODO");
        }
    }

    public void Dispose()
    {
        throw new NotImplementedException("TODO");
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
        throw new NotImplementedException("TODO");
    }

    public void Dispose()
    {
        throw new NotImplementedException("TODO");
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
        throw new NotImplementedException("TODO");
    }

    // EXERCISE 5b: Translate low-level failures at a boundary. Run the action; if it throws an
    //   IOException (or a subclass), throw a StorageException with message
    //   "Could not save '<name>'" and the original as InnerException. Other exceptions escape as-is.
    public static void Save(string name, Action write)
    {
        throw new NotImplementedException("TODO");
    }
}
