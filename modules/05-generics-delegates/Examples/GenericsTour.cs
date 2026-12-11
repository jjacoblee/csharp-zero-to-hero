using System.Numerics;

namespace M05.Generics.Examples;

public class GenericsTour
{
    [Fact]
    public void Generics_are_real_at_runtime()
    {
        // TS erases <T>. .NET keeps it: these are two different runtime types, and
        // List<int> stores ints inline with no boxing.
        Assert.NotEqual(typeof(List<int>), typeof(List<string>));
        Assert.Equal(typeof(int), new List<int>().GetType().GetGenericArguments()[0]);

        static string NameOf<T>() => typeof(T).Name;   // impossible in TS without passing a value
        Assert.Equal("DateTime", NameOf<DateTime>());

        static T? Default<T>() => default;             // 0, false, null... depending on T
        Assert.Equal(0, Default<int>());
        Assert.Null(Default<string>());
    }

    private interface IEntity { int Id { get; } }
    private record User(int Id, string Name) : IEntity;

    // Constraints: `T extends IEntity` is `where T : IEntity`. There are more kinds than in TS:
    //   class / struct / notnull / new() / unmanaged / a base class / an interface / another T
    private static T? FindById<T>(IEnumerable<T> items, int id) where T : class, IEntity =>
        items.FirstOrDefault(i => i.Id == id);

    private static T Create<T>() where T : new() => new T();

    [Fact]
    public void Constraints_unlock_members_on_T()
    {
        Assert.Equal("Ada", FindById([new User(1, "Ada"), new User(2, "Linus")], 1)?.Name);
        Assert.Empty(Create<List<int>>());
    }

    private static T Total<T>(params ReadOnlySpan<T> values) where T : INumber<T>
    {
        var sum = T.Zero;                 // a STATIC member called through the type parameter
        foreach (var v in values) sum += v;
        return sum;
    }

    [Fact]
    public void Generic_math_uses_static_abstract_interface_members()
    {
        Assert.Equal(6, Total(1, 2, 3));
        Assert.Equal(1.5m, Total(0.5m, 1.0m));
        Assert.Equal(42, Parse<int>("42"));
        Assert.Equal(Guid.Empty, Parse<Guid>("00000000-0000-0000-0000-000000000000"));

        static T Parse<T>(string s) where T : IParsable<T> => T.Parse(s, null);
    }

    [Fact]
    public void Variance_out_is_covariant_in_is_contravariant()
    {
        IEnumerable<string> strings = ["a", "b"];
        IEnumerable<object> objects = strings;        // OK: IEnumerable<out T> only hands T out

        Action<object> printAnything = _ => { };
        Action<string> printString = printAnything;   // OK: Action<in T> only takes T in

        // List<object> list = new List<string>();    // CS0029: List<T> is invariant, and that protects you:
        //                                               list.Add(42) would put an int in a List<string>.
        Assert.Same(strings, objects);
        Assert.NotNull(printString);
    }
}

public class DelegatesTour
{
    [Fact]
    public void Func_Action_and_Predicate_are_the_function_types()
    {
        Func<int, int, int> add = (a, b) => a + b;       // (a: number, b: number) => number
        Action<string> log = _ => { };                   // (s: string) => void
        Predicate<int> isEven = n => n % 2 == 0;         // (n: number) => boolean
        Func<string, int> parse = int.Parse;             // method group: pass a method by name

        log("x");
        Assert.Equal(5, add(2, 3));
        Assert.True(isEven(4));
        Assert.Equal(7, parse("7"));
    }

    [Fact]
    public void Closures_capture_variables_not_values()
    {
        var actions = new List<Func<int>>();
        for (var i = 0; i < 3; i++) actions.Add(() => i);          // ONE `i` shared by all three (like `var` in JS)

        var perIteration = new List<Func<int>>();
        foreach (var n in new[] { 0, 1, 2 }) perIteration.Add(() => n); // foreach: a fresh variable each time

        Assert.Equal([3, 3, 3], actions.Select(a => a()));
        Assert.Equal([0, 1, 2], perIteration.Select(a => a()));
    }

    [Fact]
    public void Static_lambdas_cannot_capture()
    {
        var factor = 2;
        Func<int, int> capturing = n => n * factor;      // allocates a closure object
        Func<int, int> pure = static n => n * 2;         // `static` = compile error if you capture by accident

        Assert.Equal(capturing(4), pure(4));
    }

    private class Thermostat
    {
        // An event is a delegate field that outsiders may only += and -=. Think EventEmitter with types.
        public event EventHandler<double>? TemperatureChanged;

        public void Set(double value) => TemperatureChanged?.Invoke(this, value);
    }

    [Fact]
    public void Events_are_typed_multicast_delegates()
    {
        var thermostat = new Thermostat();
        var readings = new List<double>();
        void Handler(object? sender, double value) => readings.Add(value);

        thermostat.TemperatureChanged += Handler;
        thermostat.Set(21.5);
        thermostat.TemperatureChanged -= Handler;  // forgetting this is the classic .NET memory leak
        thermostat.Set(30);

        Assert.Equal([21.5], readings);
    }
}
