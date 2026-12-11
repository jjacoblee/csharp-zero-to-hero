using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace M17.SourceGenerators.Tests;

public class EnumNamesGeneratorTests
{
    private const string AttributeSource = """
        namespace Generators
        {
            [System.AttributeUsage(System.AttributeTargets.Enum)]
            public sealed class EnumNamesAttribute : System.Attribute { }
        }
        """;

    /// <summary>Compiles `source`, runs the generator over it, and returns what came out.</summary>
    private static (Compilation Output, GeneratorDriverRunResult Run) Generate(string source)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path));

        var input = CSharpCompilation.Create(
            assemblyName: $"Generated_{Guid.NewGuid():N}",
            syntaxTrees: [CSharpSyntaxTree.ParseText(AttributeSource), CSharpSyntaxTree.ParseText(source)],
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new EnumNamesGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(input, out var output, out var diagnostics);

        Assert.Empty(diagnostics);
        return (output, driver.GetRunResult());
    }

    private static Assembly Load(Compilation compilation)
    {
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        Assert.True(result.Success, "Generated code does not compile:\n" + string.Join("\n", result.Diagnostics));
        return Assembly.Load(stream.ToArray());
    }

    private const string ColorSource = """
        namespace Demo
        {
            [Generators.EnumNames]
            public enum Color { Red, Green = 5, Blue }

            public enum NotMarked { A, B }
        }
        """;

    [Fact]
    public void Generates_one_file_per_marked_enum()
    {
        var (_, run) = Generate(ColorSource);

        var generated = Assert.Single(run.GeneratedTrees);
        Assert.EndsWith("ColorExtensions.g.cs", generated.FilePath);
    }

    [Fact]
    public void ToName_returns_each_member_name()
    {
        var assembly = Load(Generate(ColorSource).Output);
        var color = assembly.GetType("Demo.Color", throwOnError: true)!;
        var toName = assembly.GetType("Demo.ColorExtensions", throwOnError: true)!.GetMethod("ToName")!;

        Assert.Equal("Red", toName.Invoke(null, [Enum.ToObject(color, 0)]));
        Assert.Equal("Green", toName.Invoke(null, [Enum.ToObject(color, 5)]));
        Assert.Equal("Blue", toName.Invoke(null, [Enum.ToObject(color, 6)]));
    }

    [Fact]
    public void ToName_falls_back_for_undefined_values()
    {
        var assembly = Load(Generate(ColorSource).Output);
        var color = assembly.GetType("Demo.Color")!;
        var toName = assembly.GetType("Demo.ColorExtensions", throwOnError: true)!.GetMethod("ToName")!;

        Assert.Equal("99", toName.Invoke(null, [Enum.ToObject(color, 99)]));
    }

    [Fact]
    public void ToName_is_an_extension_method_and_MemberCount_is_a_constant()
    {
        var assembly = Load(Generate(ColorSource).Output);
        var extensions = assembly.GetType("Demo.ColorExtensions", throwOnError: true)!;

        Assert.True(extensions.IsAbstract && extensions.IsSealed, "The class should be static.");
        Assert.True(extensions.GetMethod("ToName")!.IsDefined(typeof(System.Runtime.CompilerServices.ExtensionAttribute), false));

        var memberCount = extensions.GetField("MemberCount")!;
        Assert.True(memberCount.IsLiteral, "MemberCount should be a const.");
        Assert.Equal(3, memberCount.GetRawConstantValue());
    }

    [Fact]
    public void Unmarked_enums_are_ignored()
    {
        var assembly = Load(Generate(ColorSource).Output);

        Assert.Null(assembly.GetType("Demo.NotMarkedExtensions"));
    }

    [Fact]
    public void Works_in_the_global_namespace_and_nested_namespaces()
    {
        var assembly = Load(Generate("""
            [Generators.EnumNames]
            public enum Level { Low, High }

            namespace Shop.Orders
            {
                [Generators.EnumNames]
                public enum Status { Draft, Paid, Shipped, Cancelled }
            }
            """).Output);

        var level = assembly.GetType("Level")!;
        var status = assembly.GetType("Shop.Orders.Status")!;

        Assert.Equal("High", assembly.GetType("LevelExtensions", throwOnError: true)!.GetMethod("ToName")!.Invoke(null, [Enum.ToObject(level, 1)]));
        Assert.Equal("Shipped", assembly.GetType("Shop.Orders.StatusExtensions", throwOnError: true)!.GetMethod("ToName")!.Invoke(null, [Enum.ToObject(status, 2)]));
        Assert.Equal(4, assembly.GetType("Shop.Orders.StatusExtensions")!.GetField("MemberCount")!.GetRawConstantValue());
    }

    [Fact]
    public void Nothing_is_generated_when_nothing_is_marked()
    {
        var (_, run) = Generate("public enum Plain { A }");

        Assert.Empty(run.GeneratedTrees);
    }
}
