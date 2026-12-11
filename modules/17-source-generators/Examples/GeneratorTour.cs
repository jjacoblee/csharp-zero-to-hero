using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace M17.SourceGenerators.Examples;

// The attribute AND the ToString() below do not exist in any file you can open in the repo.
// AutoToStringGenerator writes both while this project compiles.
// Look in obj/Debug/net10.0/generated/ after a build.
[AutoToString]
public partial class Customer
{
    public string Name { get; set; } = "";
    public int Age { get; set; }
    private string Secret { get; set; } = "not printed";
}

public record OrderDto(int Id, string Customer, decimal Total);

// System.Text.Json's generator: serialization code is written at compile time instead of being
// discovered by reflection at startup. Faster, and required for trimming / Native AOT.
[JsonSerializable(typeof(OrderDto))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial class AppJsonContext : JsonSerializerContext;

public partial class GeneratorTour
{
    [Fact]
    public void Our_own_generator_added_a_method_to_Customer()
    {
        var customer = new Customer { Name = "Ada", Age = 36 };

        Assert.Equal("Customer { Name = Ada, Age = 36 }", customer.ToString());
        Assert.Equal(typeof(Customer), typeof(Customer).GetMethod(nameof(ToString))!.DeclaringType);   // really overridden
    }

    // The regex is parsed and turned into plain C# matching code at COMPILE time:
    // no runtime construction cost, and a typo in the pattern is a build error.
    [GeneratedRegex(@"^(?<user>[^@\s]+)@(?<domain>[^@\s]+\.[a-z]{2,})$", RegexOptions.IgnoreCase)]
    private static partial Regex EmailPattern();

    [Fact]
    public void The_framework_ships_generators_you_already_use()
    {
        var match = EmailPattern().Match("ada@example.com");
        Assert.True(match.Success);
        Assert.Equal("example.com", match.Groups["domain"].Value);

        var json = JsonSerializer.Serialize(new OrderDto(7, "ada", 12.5m), AppJsonContext.Default.OrderDto);
        Assert.Equal("""{"id":7,"customer":"ada","total":12.5}""", json);

        // Also generators: [LoggerMessage] (module 12), the configuration binder, the minimal-API
        // request delegate generator, and [LibraryImport] for native interop.
    }
}
