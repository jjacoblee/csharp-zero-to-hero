using System.Runtime.CompilerServices;

namespace M06.Errors.Examples;

public class ExceptionsTour
{
    [Fact]
    public void Catch_by_type_most_specific_first()
    {
        static string Run(Action action)
        {
            try { action(); return "ok"; }
            catch (FileNotFoundException) { return "missing file"; } // derived first
            catch (IOException) { return "io problem"; }             // then base
            catch (Exception ex) when (ex is not OutOfMemoryException) { return "something else"; }
        }

        // TS: catch (e) { if (e instanceof X) ... }. Here the runtime dispatches on the type for you.
        Assert.Equal("missing file", Run(() => throw new FileNotFoundException()));
        Assert.Equal("io problem", Run(() => throw new EndOfStreamException()));
        Assert.Equal("something else", Run(() => throw new InvalidOperationException()));
    }

    private sealed class HttpError(int status) : Exception($"HTTP {status}") { public int Status => status; }

    [Fact]
    public void Exception_filters_decide_before_the_stack_unwinds()
    {
        static string Call(int status)
        {
            try { throw new HttpError(status); }
            catch (HttpError e) when (e.Status == 404) { return "not found"; }
            catch (HttpError e) when (e.Status >= 500) { return "server error"; }
        }

        Assert.Equal("not found", Call(404));
        Assert.Equal("server error", Call(503));
        Assert.Throws<HttpError>(() => Call(400)); // no filter matched: it was never caught
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void DeepFailure() => throw new InvalidOperationException("boom");

    [Fact]
    public void Throw_keeps_the_stack_trace_throw_ex_destroys_it()
    {
        static Exception Capture(Action action) { try { action(); } catch (Exception e) { return e; } throw new UnreachableException(); }

        var rethrown = Capture(() => { try { DeepFailure(); } catch { throw; } });
#pragma warning disable CA2200 // deliberately wrong
        var reset = Capture(() => { try { DeepFailure(); } catch (Exception e) { throw e; } });
#pragma warning restore CA2200

        Assert.Contains(nameof(DeepFailure), rethrown.StackTrace);
        Assert.DoesNotContain(nameof(DeepFailure), reset.StackTrace); // the origin is gone. Never `throw ex;`
    }

    [Fact]
    public void Wrap_with_an_inner_exception_to_add_context()
    {
        try
        {
            try { DeepFailure(); }
            catch (Exception ex) { throw new ApplicationException("Could not load order 42", ex); }
        }
        catch (ApplicationException outer)
        {
            Assert.Equal("boom", outer.InnerException!.Message); // `cause` in JS
        }
    }

    [Fact]
    public void Guard_helpers_replace_if_null_throw()
    {
        static void Register(string name, int age)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentOutOfRangeException.ThrowIfNegative(age);
        }

        var ex = Assert.Throws<ArgumentException>(() => Register(" ", 3));
        Assert.Equal("name", ex.ParamName);   // captured automatically via [CallerArgumentExpression]
        Assert.Throws<ArgumentOutOfRangeException>(() => Register("ada", -1));
    }

    private sealed class UnreachableException : Exception;
}

public class DisposalTour
{
    private sealed class Resource(string name, List<string> log) : IDisposable, IAsyncDisposable
    {
        public void Dispose() => log.Add($"dispose {name}");

        public ValueTask DisposeAsync()
        {
            log.Add($"dispose-async {name}");
            return ValueTask.CompletedTask;
        }
    }

    [Fact]
    public void Using_is_try_finally_with_Dispose()
    {
        // JS has GC only (and now `using` in TS 5.2, modelled on this). .NET has GC for MEMORY and
        // IDisposable for everything else: files, sockets, DB connections, locks, timers.
        var log = new List<string>();

        void Work()
        {
            using var a = new Resource("a", log);   // disposed when the scope ends...
            using var b = new Resource("b", log);
            log.Add("work");
        }                                           // ...in reverse order, even if an exception is thrown

        Work();
        Assert.Equal(["work", "dispose b", "dispose a"], log);
    }

    [Fact]
    public async Task Await_using_is_the_async_version()
    {
        var log = new List<string>();

        await using (var r = new Resource("conn", log))
        {
            log.Add("query");
        }

        Assert.Equal(["query", "dispose-async conn"], log);
    }

    [Fact]
    public void Finally_runs_even_when_you_return()
    {
        var log = new List<string>();

        int Compute()
        {
            try { return 1; }
            finally { log.Add("cleanup"); }
        }

        Assert.Equal(1, Compute());
        Assert.Equal(["cleanup"], log);
    }
}
