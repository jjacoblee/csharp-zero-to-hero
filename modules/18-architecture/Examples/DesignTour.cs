namespace M18.Architecture.Examples;

public class DesignTour
{
    // ANEMIC: a bag of setters. Every rule lives "somewhere else" (a service, a controller, three
    // services...), so nothing stops any caller from producing nonsense.
    private sealed class AnemicInvoice
    {
        public decimal Total { get; set; }
        public decimal Paid { get; set; }
        public string Status { get; set; } = "Open";
    }

    // RICH: state changes only through methods that enforce the rules. An invalid invoice is unrepresentable.
    private sealed class Invoice(decimal total)
    {
        public decimal Total { get; } = total > 0 ? total : throw new ArgumentOutOfRangeException(nameof(total));
        public decimal Paid { get; private set; }
        public bool IsSettled => Paid == Total;

        public void Pay(decimal amount)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
            if (Paid + amount > Total) throw new InvalidOperationException("Overpayment.");
            Paid += amount;
        }
    }

    [Fact]
    public void An_anemic_model_cannot_defend_itself()
    {
        var invoice = new AnemicInvoice { Total = 100, Paid = 250, Status = "Open" };   // compiles, runs, is wrong

        Assert.True(invoice.Paid > invoice.Total);
    }

    [Fact]
    public void A_rich_model_keeps_its_own_invariants()
    {
        var invoice = new Invoice(100);
        invoice.Pay(60);

        Assert.Throws<InvalidOperationException>(() => invoice.Pay(60));
        Assert.False(invoice.IsSettled);

        invoice.Pay(40);
        Assert.True(invoice.IsSettled);
    }

    private interface IClock { DateTimeOffset Now { get; } }                 // owned by the core ("port")
    private sealed class FixedClock(DateTimeOffset now) : IClock { public DateTimeOffset Now => now; }   // "adapter"

    private sealed class Greeter(IClock clock)                              // core logic
    {
        public string Greet() => clock.Now.Hour < 12 ? "Good morning" : "Good afternoon";
    }

    [Fact]
    public void The_dependency_rule_core_owns_the_interface_the_edge_implements_it()
    {
        // The arrow of SOURCE-CODE dependency points inward: Greeter knows IClock, never FixedClock,
        // SystemClock, SQL Server or HTTP. That is all "clean architecture" means, and DI wires it up.
        var morning = new Greeter(new FixedClock(new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero)));
        var afternoon = new Greeter(new FixedClock(new DateTimeOffset(2026, 1, 1, 15, 0, 0, TimeSpan.Zero)));

        Assert.Equal("Good morning", morning.Greet());
        Assert.Equal("Good afternoon", afternoon.Greet());
    }

    [Fact]
    public void A_pipeline_is_just_functions_wrapping_functions()
    {
        // What ASP.NET middleware, HttpClient handlers and mediator behaviors all are underneath.
        var log = new List<string>();
        Func<string, string> handler = input => { log.Add("handler"); return input.ToUpperInvariant(); };

        Func<Func<string, string>, Func<string, string>> logging = next => input =>
        {
            log.Add("log before");
            var result = next(input);
            log.Add("log after");
            return result;
        };
        Func<Func<string, string>, Func<string, string>> validation = next => input =>
            string.IsNullOrWhiteSpace(input) ? throw new ArgumentException("empty") : next(input);

        var pipeline = logging(validation(handler));   // outermost first

        Assert.Equal("HI", pipeline("hi"));
        Assert.Equal(["log before", "handler", "log after"], log);
        Assert.Throws<ArgumentException>(() => pipeline(" "));
    }
}
