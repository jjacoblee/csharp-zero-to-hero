from lib import *


class S06E1a(Sol):
    title = "06 · Solution 1 · Result<T>, part 1: success or failure"
    goal = "Traced with  Result<int>.Ok(42)  and  Result<int>.Fail(\"boom\")"
    module, anchor, rows = "06", "sealed class Result<T>", (2, 27)
    steps = [
        ((0, 1), "Two private fields: a value and an error. Only one of them is ever meaningful.", "_value, _error"),
        (3, "The constructor is PRIVATE. Nobody outside can build a Result in an inconsistent state.", "new Result(...) not allowed outside"),
        (7, "Ok(42): success, with a value and no error.", "IsSuccess = true\n_value = 42\n_error = null"),
        (9, "Fail(\"boom\"): failure, with an error and no value.", 'IsSuccess = false\n_value = 0\n_error = "boom"'),
        ((11, 17), "Reading Value of a failure is a bug in the caller, so it throws instead of handing out a meaningless default.", 'Fail("boom").Value\nthrows: No value: boom'),
        ((19, 25), "And the mirror image: a success has no Error to read.", "Ok(42).Error\nthrows"),
    ]
    why = [
        "A `Result` makes failure part of the **return type**. The caller cannot overlook it, unlike an exception that is only mentioned in documentation.",
        "The private constructor plus two factory methods guarantee there are exactly two shapes: (value, no error) or (error, no value).",
        "Use a `Result` for failures you **expect** (invalid input, not found). Keep exceptions for the unexpected (bugs, the disk is gone).",
    ]


class S06E1b(Sol):
    title = "06 · Solution 1 · Result<T>, part 2: Map, Bind, Match"
    goal = "Traced with  Ok(42)  and  Fail(\"boom\")"
    module, anchor, rows = "06", "sealed class Result<T>", (29, 42)
    steps = [
        ((0, 3), "Map: if successful, transform the value. If failed, pass the error along untouched.", "Ok(42).Map(x => x + 1) = Ok(43)\nFail(boom).Map(...)  = Fail(boom)"),
        (2, "On a failure the function is never called. The error just changes its type label.", "map not called for a failure"),
        ((5, 8), "Bind is for a next step that can ITSELF fail: the function returns a Result.", "Ok(42).Bind(Check)  = whatever Check returns\nFail(boom).Bind(..) = Fail(boom)"),
        (7, "With Map this would become a Result inside a Result. Bind keeps it flat.", "Result<Result<int>>  ->  Result<int>"),
        ((10, 13), "Match ends the chain: you must supply a function for BOTH cases, so neither can be forgotten.", 'Ok(42).Match(v => $"ok {v}", e => e) = "ok 42"\nFail(boom).Match(...)           = "boom"'),
    ]
    why = [
        "With `Map` and `Bind` a sequence of steps reads as a straight line. The first failure skips all later steps automatically, without a single `if`.",
        "`Match` is the safe way out of a `Result`: the compiler forces you to say what happens on failure.",
        "The `!` after `_value` and `_error` tells the compiler what the class already guarantees: in the success branch the value is there.",
    ]


class S06E2(Sol):
    title = "06 · Solution 2 · ParseAge"
    goal = 'Traced with the inputs  "abc",  "200"  and  "42"'
    module, anchor = "06", "ParseAge("
    steps = [
        (0, "The return type announces it: this gives an int, or a reason why not.", 'input = "abc"'),
        (2, "Check 1: is there anything at all?", "empty?  no"),
        (3, "Check 2: is it a number? \"abc\" is not. Return a failure with a message meant for the user.", 'Fail("Age must be a number")'),
        (4, "\"200\" passes checks 1 and 2 but is outside the range. 'is < 0 or > 150' is a pattern.", 'input = "200"\nage = 200\nFail("Age must be between 0 and 150")'),
        (5, "\"42\" passes everything and is wrapped as a success.", 'input = "42"\nOk(42)'),
    ]
    why = [
        "Each check returns immediately (a **guard clause**), so the code never nests and the happy path is the last line.",
        "Wrong input from a person is expected, so it is reported as a value, not thrown. The caller can show the message next to the form field.",
        "The order matters: the range check can only run after parsing has produced a number.",
    ]


class S06E3(Sol):
    title = "06 · Solution 3 · TempFile"
    goal = "Traced with  using var file = new TempFile();  ... end of block ... Dispose() again"
    module, anchor = "06", "sealed class TempFile"
    steps = [
        ((5, 9), "The constructor takes the resource: it invents a unique path and creates an empty file there.", "_path = /tmp/m06-3f2a....tmp\nfile exists\n_disposed = false"),
        ((11, 18), "While the object is alive, Path returns the location.", "Path = /tmp/m06-3f2a....tmp"),
        (22, "End of the using block: Dispose runs. First question: did we do this already?", "_disposed = false: carry on"),
        (23, "Set the flag BEFORE the clean-up, so a failure half-way cannot lead to a second attempt.", "_disposed = true"),
        (24, "Give the resource back: delete the file.", "file deleted"),
        (22, "A second Dispose finds the flag set and returns at once. Dispose must be safe to repeat.", "_disposed = true: return"),
        (15, "Using the object after disposal is a bug, and it says so clearly.", "Path -> ObjectDisposedException"),
    ]
    why = [
        "The garbage collector frees memory, but it knows nothing about files, connections or locks. `IDisposable` is how an object says \"I hold something that must be given back\".",
        "`using` calls `Dispose` at the end of the block even when an exception is thrown, so the file never stays behind.",
        "`sealed` keeps the pattern simple. A class meant to be inherited needs the longer `Dispose(bool disposing)` pattern.",
    ]


class S06E4(Sol):
    title = "06 · Solution 4 · CompositeDisposable"
    goal = "Traced with three items added in the order A, B, C, where B throws on Dispose"
    module, anchor = "06", "sealed class CompositeDisposable"
    steps = [
        ((5, 9), "Add collects disposables. Adding to an already disposed group is a bug.", "_items = [A, B, C]"),
        ((13, 14), "Dispose: the usual 'only once' guard.", "_disposed = true"),
        (17, "Loop BACKWARDS: the last thing created is cleaned up first.", "i = 2"),
        (21, "C is disposed.", "disposed: C"),
        ((23, 26), "B throws. Catch it and remember it, so that A still gets its turn.", "errors = [B's error]"),
        (21, "A is disposed, although B failed.", "disposed: C, A\nerrors = [B's error]"),
        ((29, 30), "Everything has been attempted. NOW report what went wrong, all of it in one exception.", "throws AggregateException"),
    ]
    why = [
        "Reverse order mirrors construction: later objects often depend on earlier ones (a transaction on a connection), so they must go first.",
        "If the first failure stopped the loop, the remaining items would leak. Cleanup code must try everything.",
        "`errors ??= []` creates the list only when the first error occurs. In the normal case nothing is allocated.",
    ]


class S06E5a(Sol):
    title = "06 · Solution 5a · OrFallback"
    goal = "Traced with an operation that throws TransientException(IsRetryable: true)"
    module, anchor = "06", "OrFallback<T>("
    steps = [
        (4, "Try the operation. If it works, its value is returned and that is all.", "operation() throws"),
        (6, "The catch names ONE exception type, and the 'when' filter adds a condition on its data.", "TransientException?  yes\nIsRetryable?  yes"),
        (8, "Both true: swallow it and return the fallback value.", "returns fallback"),
        (6, "A TransientException that is NOT retryable fails the filter: it is not caught and travels on.", "IsRetryable = false\nnot caught"),
        (6, "Any other exception type, such as a NullReferenceException, was never a candidate.", "other type\nnot caught"),
    ]
    why = [
        "Catch the **narrowest** thing you know how to handle. `catch (Exception)` would also hide real bugs behind a harmless-looking fallback.",
        "The filter is evaluated *before* the stack is unwound. An exception that fails it behaves as if this `catch` did not exist.",
    ]


class S06E5b(Sol):
    title = "06 · Solution 5b · Save"
    goal = "Traced with a write action that throws IOException(\"disk full\")"
    module, anchor = "06", "static void Save("
    steps = [
        (4, "Run the caller's write action.", "write() throws IOException"),
        (6, "Catch the low-level, technical exception...", 'ex = IOException("disk full")'),
        (8, "...and throw one that speaks the language of this layer: what were we trying to do?", 'StorageException(\n  "Could not save \'report\'")'),
        (8, "The original is passed as the second argument. It becomes InnerException: nothing is lost.", "InnerException =\n  IOException(\"disk full\")"),
    ]
    why = [
        "Callers of `Save` should not need to know that files are involved. They catch `StorageException`, and the code can later switch to a database without changing them.",
        "Always pass the original as the inner exception. A wrapped exception without its cause makes production problems nearly impossible to diagnose.",
    ]
