from lib import *


class S11E1(Sol):
    title = "11 · Solution 1 · TrialService"
    goal = "Traced with a fake clock that starts on 1 March, 12:00"
    module, anchor = "11", "class TrialService("
    steps = [
        ("TimeProvider clock", "The class does not ask the computer for the time. It asks a clock that is handed to it.", "clock = fake, 1 March 12:00"),
        ("clock.GetUtcNow()", "StartTrial reads 'now' from that clock...", "now = 1 March 12:00"),
        ("new Trial", "...and the trial ends 14 days later.", "ExpiresAt = 15 March 12:00"),
        ("clock.GetUtcNow() >= trial.ExpiresAt", "The test moves the fake clock forward 14 days. No waiting. '>=' means: expired exactly AT the end.", "now = 15 March 12:00\nIsExpired = true"),
        ("trial.ExpiresAt - clock.GetUtcNow()", "DaysLeft: the remaining time as a TimeSpan.", "now = 2 March 18:00\nremaining = 12.75 days"),
        ("Math.Ceiling", "A started day counts as a whole day; never below zero.", "DaysLeft = 13"),
    ]
    why = [
        "Code that calls `DateTime.UtcNow` directly can only be tested by waiting or by being vague. With an injected `TimeProvider` a test can jump two weeks in a microsecond and check the exact boundary.",
        "`TimeProvider` is built into .NET (since 8). In production register `TimeProvider.System`; in tests use `FakeTimeProvider`.",
        "The boundary (`>=` or `>`?) is where bugs hide. The tests pin it down.",
    ]


class S11E2a(Sol):
    title = "11 · Solution 2 · FakeEmailSender"
    goal = "A hand-written stand-in that remembers what it was asked to do"
    module, anchor = "11", "class FakeEmailSender"
    steps = [
        ("IEmailSender", "The fake implements the same interface as the real sender, so the code under test cannot tell the difference.", ""),
        ("List<SentEmail> Sent", "It records every email instead of sending it. Tests look at this list afterwards.", "Sent = [ ]"),
        ("Exception? FailWith", "A switch for tests: 'pretend that sending fails with this exception'.", "FailWith = null"),
        ("Task.FromException", "If the switch is set, return a FAILED task, just as a real async sender would.", "(if set) await throws"),
        ("Sent.Add", "Otherwise remember the email...", 'Sent = [ (ada@x.test, "Welcome, Ada!") ]'),
        ("Task.CompletedTask", "...and report success. There is nothing to wait for.", "completed"),
    ]
    why = [
        "A fake is ordinary code: readable, debuggable, reusable in every test. Mocking libraries generate something similar, but tests written against them tend to check *how* a method was called rather than *what happened*.",
        "`Task.FromException` matters. Throwing directly would raise the error at the call, not at the `await`, which is not how a real async method fails.",
    ]


class S11E2b(Sol):
    title = "11 · Solution 2 · WelcomeService"
    goal = 'Traced with  WelcomeAsync("ada@x.test", "Ada")'
    module, anchor = "11", "class WelcomeService("
    steps = [
        ("IEmailSender emails", "The service depends on the interface. Production gives it the real sender, tests give it the fake.", "emails = FakeEmailSender"),
        ("Contains('@')", "A wrong argument is the CALLER's mistake: throw immediately.", '"ada@x.test" contains @: ok'),
        ("SendAsync", "Try to send.", 'Sent = [ (ada@x.test, "Welcome, Ada!") ]'),
        ("return true", "It worked.", "returns true"),
        ("catch (EmailDeliveryException)", "A delivery failure is an EXPECTED outcome: report it as false. Only this exception type is caught.", "(if FailWith set) returns false"),
    ]
    why = [
        "Two kinds of failure, treated differently: a programming error throws, an expected outside failure becomes a return value.",
        "Catching only `EmailDeliveryException` lets real bugs (a null reference, say) still surface instead of being swallowed as \"email failed\".",
    ]


class S11E3a(Sol):
    title = "11 · Solution 3 · ShippingCalculator"
    goal = "Traced with orderTotal = 10, weightKg = 3.5, express = false"
    module, anchor = "11", "class ShippingCalculator"
    steps = [
        ("ThrowIfNegativeOrZero", "Guard: a weight of zero or less is not a parcel.", "weightKg = 3.5: ok"),
        ("Math.Ceiling", "The first 2 kg are included. Every STARTED kilogram above that counts.", "3.5 - 2 = 1.5  ->  extraKg = 2"),
        ("4.99m + extraKg * 1.50m", "Base price plus the surcharge.", "4.99 + 2 * 1.50 = 7.99"),
        ("if (express)", "Express doubles the price and is never free.", "express?  no"),
        ("orderTotal >= 50m", "Standard shipping is free from 50 upwards.", "10 >= 50?  no\nreturns 7.99"),
    ]
    why = [
        "Money is `decimal`, never `double`: `double` cannot represent 4.99 exactly.",
        "Every line holds a rule with an edge: exactly 2 kg, just over 2 kg, exactly 50. The test cases in part 2 aim at those edges.",
    ]


class S11E3b(Sol):
    title = "11 · Solution 3 · ShippingSpec.Cases"
    goal = "Each case is chosen to catch one specific mistake"
    module, anchor = "11", "IReadOnlyList<ShippingCase> Cases"
    steps = [
        ("new(10m, 1, false", "The plain case: proves the basics work.", "4.99"),
        ("new(10m, 2, false", "Exactly on the weight limit. Catches '>=' written instead of '>'.", "2 kg -> still 4.99"),
        ("new(10m, 2.1, false", "Just over the limit. Catches rounding down.", "2.1 kg -> 6.49"),
        ("new(10m, 3.5, false", "A partial kilo further up. Catches Math.Round.", "3.5 kg -> 7.99"),
        ("new(49.99m", "Just below the free threshold...", "49.99 -> 4.99"),
        ("new(50m, 1, false", "...and exactly on it. Catches '>' written instead of '>='.", "50.00 -> free"),
        ("new(50m, 1, true", "Express with a large order. Catches 'free shipping' applied too early.", "express -> 9.98, not 0"),
        ("new(10m, 0, false", "Invalid input: null means 'must throw'.", "weight 0 -> exception"),
    ]
    why = [
        "Ten well-aimed cases beat a hundred random ones. Pick values **on** each boundary and **just beside** it.",
        "The tests for this exercise run your cases against several deliberately broken calculators. A good case list makes every broken one fail.",
        "This is a parameterised test (a theory in xUnit): one test body, a table of data.",
    ]


class S11E4(Sol):
    title = "11 · Solution 4 · TaskTrackerFactory"
    goal = "Starting the real API in memory, with two things swapped"
    module, anchor = "11", "class TaskTrackerFactory"
    steps = [
        ("WebApplicationFactory<ApiMarker>", "The factory boots the REAL application (its Program.cs) inside the test process. No network port.", ""),
        ("mode=memory&cache=shared", "A private SQLite database in memory, with a unique name per factory, so tests cannot disturb each other.", "db = file:m11-4be1...  (in memory)"),
        ("_keepAlive.Open()", "An in-memory database vanishes when its last connection closes. This one connection keeps it alive.", "connection #1 open (kept)"),
        ("FakeTimeProvider Clock", "A clock the tests can move.", "Clock = 1 March 2026 12:00"),
        ("UseSetting", "Point the application's connection string at the private database.", "ConnectionStrings:Tasks = (in memory)"),
        ("RemoveAll<TimeProvider>", "ConfigureTestServices runs AFTER the app's own registrations: remove the real clock...", "TimeProvider: (removed)"),
        ("AddSingleton<TimeProvider>(Clock)", "...and put the fake in its place.", "TimeProvider -> Clock (fake)"),
        ("_keepAlive.Dispose()", "When the factory is disposed the last connection closes and the database is gone.", "database dropped"),
    ]
    why = [
        "An integration test exercises routing, JSON, validation, DI wiring and SQL together, the parts unit tests cannot reach, while still running in milliseconds.",
        "Only things that make tests slow or random are replaced: the database location and the clock. Everything else is the production code path.",
        "A real SQLite database (not the EF Core in-memory provider) means real SQL, real constraints and real transactions.",
    ]
