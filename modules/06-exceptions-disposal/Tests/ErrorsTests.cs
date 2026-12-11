namespace M06.Errors.Tests;

public class ErrorsTests
{
    [Fact]
    public void Ex1_Result_exposes_value_or_error_never_both()
    {
        var ok = Result<int>.Ok(5);
        var fail = Result<int>.Fail("nope");

        Assert.Equal(5, ok.Value);
        Assert.Equal("nope", fail.Error);
        Assert.Throws<InvalidOperationException>(() => fail.Value);
        Assert.Throws<InvalidOperationException>(() => ok.Error);
    }

    [Fact]
    public void Ex1_Result_Map_and_Bind_short_circuit_on_failure()
    {
        var calls = 0;
        Result<int> Half(int n) { calls++; return n % 2 == 0 ? Result<int>.Ok(n / 2) : Result<int>.Fail($"{n} is odd"); }

        var good = Result<int>.Ok(8).Bind(Half).Bind(Half).Map(n => $"got {n}");
        var bad = Result<int>.Ok(6).Bind(Half).Bind(Half).Bind(Half).Map(n => $"got {n}");

        Assert.Equal("got 2", good.Value);
        Assert.Equal("3 is odd", bad.Error);
        Assert.Equal(4, calls); // 2 for good, 2 for bad: the third Half never ran
    }

    [Fact]
    public void Ex1_Result_Match_handles_both_cases()
    {
        static string Render(Result<int> r) => r.Match(v => $"ok:{v}", e => $"error:{e}");

        Assert.Equal("ok:1", Render(Result<int>.Ok(1)));
        Assert.Equal("error:bad", Render(Result<int>.Fail("bad")));
    }

    [Theory]
    [InlineData(null, "Age is required")]
    [InlineData("  ", "Age is required")]
    [InlineData("abc", "Age must be a number")]
    [InlineData("1.5", "Age must be a number")]
    [InlineData("-1", "Age must be between 0 and 150")]
    [InlineData("151", "Age must be between 0 and 150")]
    public void Ex2_ParseAge_reports_failures_as_values(string? input, string error)
    {
        var result = Signup.ParseAge(input);

        Assert.False(result.IsSuccess);
        Assert.Equal(error, result.Error);
    }

    [Theory]
    [InlineData("0", 0)]
    [InlineData("42", 42)]
    [InlineData("150", 150)]
    public void Ex2_ParseAge_accepts_valid_ages(string input, int age) => Assert.Equal(age, Signup.ParseAge(input).Value);

    [Fact]
    public void Ex3_TempFile_exists_until_disposed()
    {
        string path;
        using (var temp = new TempFile())
        {
            path = temp.Path;
            Assert.True(File.Exists(path));
            File.WriteAllText(path, "hello");
        }

        Assert.False(File.Exists(path));
    }

    [Fact]
    public void Ex3_TempFile_dispose_is_idempotent_and_guards_use_after_dispose()
    {
        var temp = new TempFile();
        File.Delete(temp.Path);   // someone else removed it already

        temp.Dispose();
        temp.Dispose();

        Assert.Throws<ObjectDisposedException>(() => temp.Path);
    }

    private sealed class Probe(string name, List<string> log, bool fail = false) : IDisposable
    {
        public void Dispose()
        {
            log.Add(name);
            if (fail) throw new InvalidOperationException(name);
        }
    }

    [Fact]
    public void Ex4_CompositeDisposable_disposes_in_reverse_once()
    {
        var log = new List<string>();
        var composite = new CompositeDisposable();
        composite.Add(new Probe("a", log));
        composite.Add(new Probe("b", log));
        composite.Add(new Probe("c", log));

        composite.Dispose();
        composite.Dispose();

        Assert.Equal(["c", "b", "a"], log);
        Assert.Throws<ObjectDisposedException>(() => composite.Add(new Probe("late", log)));
    }

    [Fact]
    public void Ex4_CompositeDisposable_keeps_going_and_aggregates_failures()
    {
        var log = new List<string>();
        var composite = new CompositeDisposable();
        composite.Add(new Probe("a", log, fail: true));
        composite.Add(new Probe("b", log));
        composite.Add(new Probe("c", log, fail: true));

        var ex = Assert.Throws<AggregateException>(composite.Dispose);

        Assert.Equal(["c", "b", "a"], log);
        Assert.Equal(["c", "a"], ex.InnerExceptions.Select(e => e.Message));
    }

    [Fact]
    public void Ex5a_OrFallback_only_swallows_retryable_transient_errors()
    {
        Assert.Equal(1, Safe.OrFallback(() => 1, -1));
        Assert.Equal(-1, Safe.OrFallback<int>(() => throw new TransientException("blip", isRetryable: true), -1));
        Assert.Throws<TransientException>(() => Safe.OrFallback<int>(() => throw new TransientException("fatal", isRetryable: false), -1));
        Assert.Throws<InvalidOperationException>(() => Safe.OrFallback<int>(() => throw new InvalidOperationException(), -1));
    }

    [Fact]
    public void Ex5b_Save_translates_io_failures_and_keeps_the_cause()
    {
        var cause = new FileNotFoundException("disk says no");

        var ex = Assert.Throws<StorageException>(() => Safe.Save("report.pdf", () => throw cause));

        Assert.Equal("Could not save 'report.pdf'", ex.Message);
        Assert.Same(cause, ex.InnerException);
        Assert.Throws<ArgumentException>(() => Safe.Save("x", () => throw new ArgumentException()));
        Safe.Save("fine", () => { });
    }
}
