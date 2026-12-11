using Microsoft.Extensions.Time.Testing;

namespace M11.Testing.Examples;

// describe('Calculator', ...) -> a class.   it('adds', ...) -> a [Fact] method.
public class XunitTour(ITestOutputHelper output)   // console.log -> ITestOutputHelper (shown per test)
{
    // beforeEach: the constructor. xUnit creates a NEW instance of this class for EVERY test,
    // so instance fields can never leak state between tests.
    private readonly List<int> _numbers = [1, 2, 3];

    [Fact]
    public void A_fact_is_one_test()
    {
        _numbers.Add(4);
        Assert.Equal(4, _numbers.Count);   // (expected, actual). Not expect(actual).toBe(expected)!
    }

    [Fact]
    public void And_it_did_not_see_the_other_tests_mutation() => Assert.Equal(3, _numbers.Count);

    [Theory]                           // test.each
    [InlineData(2, 3, 5)]
    [InlineData(-1, 1, 0)]
    [InlineData(0, 0, 0)]
    public void A_theory_runs_once_per_data_row(int a, int b, int expected) => Assert.Equal(expected, a + b);

    public static TheoryData<string, bool> EmailCases => new()
    {
        { "ada@example.com", true },
        { "no-at-sign", false },
        { "", false },
    };

    [Theory]
    [MemberData(nameof(EmailCases))]   // data too rich for attributes: objects, computed values
    public void Theories_can_take_data_from_a_member(string email, bool valid) => Assert.Equal(valid, email.Contains('@'));

    [Fact]
    public void The_assertions_you_will_use_90_percent_of_the_time()
    {
        Assert.Equal("a", "a");
        Assert.Equal([1, 2, 3], _numbers);                    // collections compare element by element
        Assert.Equal(0.3, 0.1 + 0.2, precision: 10);
        Assert.True(_numbers.Count > 0, "message shown on failure");
        Assert.Null((string?)null);
        Assert.Contains(2, _numbers);
        Assert.Contains(_numbers, n => n > 2);
        Assert.Single(new[] { 42 });
        Assert.Empty(Array.Empty<int>());
        Assert.All(_numbers, n => Assert.InRange(n, 1, 3));
        Assert.StartsWith("Hel", "Hello");
        Assert.IsType<List<int>>(_numbers);
        Assert.Same(_numbers, _numbers);                      // reference equality (toBe vs toEqual)
        Assert.Equivalent(new { A = 1, B = "x" }, new { B = "x", A = 1 });   // structural, like toEqual
    }

    [Fact]
    public async Task Exceptions_are_asserted_not_try_caught()
    {
        var sync = Assert.Throws<ArgumentOutOfRangeException>(() => _numbers[99]);
        var async = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await Task.Yield();
            throw new InvalidOperationException("nope");
        });

        Assert.Equal("nope", async.Message);
        Assert.NotNull(sync);
        output.WriteLine("Async tests return Task. Never async void.");
    }

    [Fact]
    public void FakeTimeProvider_is_jest_useFakeTimers()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var fired = false;
        using var timer = clock.CreateTimer(_ => fired = true, null, TimeSpan.FromMinutes(5), Timeout.InfiniteTimeSpan);

        clock.Advance(TimeSpan.FromMinutes(4));
        Assert.False(fired);

        clock.Advance(TimeSpan.FromMinutes(1));   // five minutes pass in zero milliseconds
        Assert.True(fired);
        Assert.Equal(5, clock.GetUtcNow().Minute);
    }

    [Fact(Skip = "Shows up as skipped in the report, with this reason")]
    public void Skipped_test() => Assert.Fail("never runs");
}

// beforeAll / afterAll: a fixture. Created once, shared by every test in the class, disposed at the end.
public sealed class ExpensiveResource : IDisposable
{
    public static int Instances;
    public ExpensiveResource() => Interlocked.Increment(ref Instances);
    public Guid Id { get; } = Guid.NewGuid();
    public void Dispose() { }
}

public class ClassFixtureTour(ExpensiveResource shared) : IClassFixture<ExpensiveResource>
{
    private static Guid? _seen;

    [Fact]
    public void First_test_gets_the_fixture() => AssertSameInstance();

    [Fact]
    public void Second_test_gets_the_same_one() => AssertSameInstance();

    private void AssertSameInstance()
    {
        _seen ??= shared.Id;
        Assert.Equal(_seen, shared.Id);
        Assert.Equal(1, ExpensiveResource.Instances);
    }
}
