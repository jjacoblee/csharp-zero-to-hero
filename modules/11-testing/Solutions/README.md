# Solutions explained · 11 · Testing: xUnit, fakes and `WebApplicationFactory`

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### TrialService

*Traced with a fake clock that starts on 1 March, 12:00*

![Line-by-line walkthrough of TrialService](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
public sealed class TrialService(TimeProvider clock)
{
    public static readonly TimeSpan Length = TimeSpan.FromDays(14);

    public Trial StartTrial()
    {
        var now = clock.GetUtcNow();
        return new Trial(now, now + Length);
    }

    public bool IsExpired(Trial trial)
    {
        return clock.GetUtcNow() >= trial.ExpiresAt;
    }

    public int DaysLeft(Trial trial)
    {
        var remaining = trial.ExpiresAt - clock.GetUtcNow();
        return remaining <= TimeSpan.Zero ? 0 : (int)Math.Ceiling(remaining.TotalDays);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The class does not ask the computer for the time. It asks a clock that is handed to it. | `clock = fake, 1 March 12:00` |
| 7 | StartTrial reads 'now' from that clock... | `now = 1 March 12:00` |
| 8 | ...and the trial ends 14 days later. | `ExpiresAt = 15 March 12:00` |
| 13 | The test moves the fake clock forward 14 days. No waiting. '>=' means: expired exactly AT the end. | `now = 15 March 12:00`<br>`IsExpired = true` |
| 18 | DaysLeft: the remaining time as a TimeSpan. | `now = 2 March 18:00`<br>`remaining = 12.75 days` |
| 19 | A started day counts as a whole day; never below zero. | `DaysLeft = 13` |

**Why it is written this way**

- Code that calls `DateTime.UtcNow` directly can only be tested by waiting or by being vague. With an injected `TimeProvider` a test can jump two weeks in a microsecond and check the exact boundary.
- `TimeProvider` is built into .NET (since 8). In production register `TimeProvider.System`; in tests use `FakeTimeProvider`.
- The boundary (`>=` or `>`?) is where bugs hide. The tests pin it down.

## Exercise 2

### FakeEmailSender

*A hand-written stand-in that remembers what it was asked to do*

![Line-by-line walkthrough of FakeEmailSender](../media/sol2a.gif)

<sub>[Open as a video](../media/sol2a.mp4) to pause on any step.</sub>

```csharp
public sealed class FakeEmailSender : IEmailSender
{
    public List<SentEmail> Sent { get; } = [];

    public Exception? FailWith { get; set; }

    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        if (FailWith is not null) return Task.FromException(FailWith);

        Sent.Add(new SentEmail(to, subject, body));
        return Task.CompletedTask;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The fake implements the same interface as the real sender, so the code under test cannot tell the difference. |  |
| 3 | It records every email instead of sending it. Tests look at this list afterwards. | `Sent = [ ]` |
| 5 | A switch for tests: 'pretend that sending fails with this exception'. | `FailWith = null` |
| 9 | If the switch is set, return a FAILED task, just as a real async sender would. | `(if set) await throws` |
| 11 | Otherwise remember the email... | `Sent = [ (ada@x.test, "Welcome, Ada!") ]` |
| 12 | ...and report success. There is nothing to wait for. | `completed` |

**Why it is written this way**

- A fake is ordinary code: readable, debuggable, reusable in every test. Mocking libraries generate something similar, but tests written against them tend to check *how* a method was called rather than *what happened*.
- `Task.FromException` matters. Throwing directly would raise the error at the call, not at the `await`, which is not how a real async method fails.

### WelcomeService

*Traced with  WelcomeAsync("ada@x.test", "Ada")*

![Line-by-line walkthrough of WelcomeService](../media/sol2b.gif)

<sub>[Open as a video](../media/sol2b.mp4) to pause on any step.</sub>

```csharp
public sealed class WelcomeService(IEmailSender emails)
{
    public async Task<bool> WelcomeAsync(string email, string name, CancellationToken ct = default)
    {
        if (!email.Contains('@')) throw new ArgumentException("Not an email address.",
            nameof(email));

        try
        {
            await emails.SendAsync(email, $"Welcome, {name}!", "Thanks for joining.", ct);
            return true;
        }
        catch (EmailDeliveryException)
        {
            return false;
        }
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The service depends on the interface. Production gives it the real sender, tests give it the fake. | `emails = FakeEmailSender` |
| 5 | A wrong argument is the CALLER's mistake: throw immediately. | `"ada@x.test" contains @: ok` |
| 10 | Try to send. | `Sent = [ (ada@x.test, "Welcome, Ada!") ]` |
| 11 | It worked. | `returns true` |
| 13 | A delivery failure is an EXPECTED outcome: report it as false. Only this exception type is caught. | `(if FailWith set) returns false` |

**Why it is written this way**

- Two kinds of failure, treated differently: a programming error throws, an expected outside failure becomes a return value.
- Catching only `EmailDeliveryException` lets real bugs (a null reference, say) still surface instead of being swallowed as "email failed".

## Exercise 3

### ShippingCalculator

*Traced with orderTotal = 10, weightKg = 3.5, express = false*

![Line-by-line walkthrough of ShippingCalculator](../media/sol3a.gif)

<sub>[Open as a video](../media/sol3a.mp4) to pause on any step.</sub>

```csharp
public sealed class ShippingCalculator : IShippingCalculator
{
    public decimal Cost(decimal orderTotal, double weightKg, bool express)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(weightKg);

        var extraKg = (decimal)Math.Ceiling(Math.Max(0, weightKg - 2));
        var standard = 4.99m + extraKg * 1.50m;

        if (express) return standard * 2;
        return orderTotal >= 50m ? 0m : standard;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | Guard: a weight of zero or less is not a parcel. | `weightKg = 3.5: ok` |
| 7 | The first 2 kg are included. Every STARTED kilogram above that counts. | `3.5 - 2 = 1.5  ->  extraKg = 2` |
| 8 | Base price plus the surcharge. | `4.99 + 2 * 1.50 = 7.99` |
| 10 | Express doubles the price and is never free. | `express?  no` |
| 11 | Standard shipping is free from 50 upwards. | `10 >= 50?  no`<br>`returns 7.99` |

**Why it is written this way**

- Money is `decimal`, never `double`: `double` cannot represent 4.99 exactly.
- Every line holds a rule with an edge: exactly 2 kg, just over 2 kg, exactly 50. The test cases in part 2 aim at those edges.

### ShippingSpec.Cases

*Each case is chosen to catch one specific mistake*

![Line-by-line walkthrough of ShippingSpec.Cases](../media/sol3b.gif)

<sub>[Open as a video](../media/sol3b.mp4) to pause on any step.</sub>

```csharp
public static IReadOnlyList<ShippingCase> Cases =>
[
    new(10m, 1, false, 4.99m),      // the plain case
    new(10m, 2, false, 4.99m),      // weight boundary: exactly 2 kg is still base price
    new(10m, 2.1, false, 6.49m),    // just over: one started kg
    new(10m, 3.5, false, 7.99m),    // partial kilos round UP
    new(49.99m, 1, false, 4.99m),   // just under the free threshold
    new(50m, 1, false, 0m),         // threshold boundary: exactly 50 is free
    new(50m, 1, true, 9.98m),       // express is never free
    new(10m, 3, true, 12.98m),      // express doubles the weight surcharge too
    new(10m, 0, false, null),       // invalid weight
    new(10m, -1, true, null),
];
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | The plain case: proves the basics work. | `4.99` |
| 4 | Exactly on the weight limit. Catches '>=' written instead of '>'. | `2 kg -> still 4.99` |
| 5 | Just over the limit. Catches rounding down. | `2.1 kg -> 6.49` |
| 6 | A partial kilo further up. Catches Math.Round. | `3.5 kg -> 7.99` |
| 7 | Just below the free threshold... | `49.99 -> 4.99` |
| 8 | ...and exactly on it. Catches '>' written instead of '>='. | `50.00 -> free` |
| 9 | Express with a large order. Catches 'free shipping' applied too early. | `express -> 9.98, not 0` |
| 11 | Invalid input: null means 'must throw'. | `weight 0 -> exception` |

**Why it is written this way**

- Ten well-aimed cases beat a hundred random ones. Pick values **on** each boundary and **just beside** it.
- The tests for this exercise run your cases against several deliberately broken calculators. A good case list makes every broken one fail.
- This is a parameterised test (a theory in xUnit): one test body, a table of data.

## Exercise 4

### TaskTrackerFactory

*Starting the real API in memory, with two things swapped*

![Line-by-line walkthrough of TaskTrackerFactory](../media/sol4.gif)

<sub>[Open as a video](../media/sol4.mp4) to pause on any step.</sub>

```csharp
public sealed class TaskTrackerFactory : WebApplicationFactory<ApiMarker>
{
    private readonly SqliteConnection _keepAlive;

    public TaskTrackerFactory()
    {
        ConnectionString = $"Data Source=file:m11-{Guid.NewGuid():N}?mode=memory&cache=shared";
        _keepAlive = new SqliteConnection(ConnectionString);
        _keepAlive.Open();
    }

    public string ConnectionString { get; }

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 3, 1, 12, 0, 0,
        TimeSpan.Zero));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Tasks", ConnectionString);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _keepAlive.Dispose();
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | The factory boots the REAL application (its Program.cs) inside the test process. No network port. |  |
| 7 | A private SQLite database in memory, with a unique name per factory, so tests cannot disturb each other. | `db = file:m11-4be1...  (in memory)` |
| 9 | An in-memory database vanishes when its last connection closes. This one connection keeps it alive. | `connection #1 open (kept)` |
| 14 | A clock the tests can move. | `Clock = 1 March 2026 12:00` |
| 20 | Point the application's connection string at the private database. | `ConnectionStrings:Tasks = (in memory)` |
| 23 | ConfigureTestServices runs AFTER the app's own registrations: remove the real clock... | `TimeProvider: (removed)` |
| 24 | ...and put the fake in its place. | `TimeProvider -> Clock (fake)` |
| 31 | When the factory is disposed the last connection closes and the database is gone. | `database dropped` |

**Why it is written this way**

- An integration test exercises routing, JSON, validation, DI wiring and SQL together, the parts unit tests cannot reach, while still running in milliseconds.
- Only things that make tests slow or random are replaced: the database location and the clock. Everything else is the production code path.
- A real SQLite database (not the EF Core in-memory provider) means real SQL, real constraints and real transactions.
