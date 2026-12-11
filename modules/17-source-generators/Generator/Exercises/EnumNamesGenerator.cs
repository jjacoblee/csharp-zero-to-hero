using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace M17.SourceGenerators.Exercises;

// ---------------------------------------------------------------------------------------------
// EXERCISE: Write an incremental source generator.
//
//   Enum.ToString() uses reflection and allocates. For every enum marked with the attribute
//   `Generators.EnumNamesAttribute` (the consuming code defines that attribute; find it with
//   ForAttributeWithMetadataName("Generators.EnumNamesAttribute", ...)), generate:
//
//       namespace <the enum's namespace>            // omit for the global namespace
//       {
//           public static class <EnumName>Extensions
//           {
//               public const int MemberCount = <number of members>;
//
//               public static string ToName(this <EnumName> value) => value switch
//               {
//                   <EnumName>.<Member> => "<Member>",   // one arm per member
//                   _ => value.ToString(),               // undefined values fall back
//               };
//           }
//       }
//
//   Rules:
//   - enums WITHOUT the attribute get nothing
//   - use the hint name "<EnumName>Extensions.g.cs"
//   - keep the pipeline model free of symbols and syntax nodes (strings / record structs only)
//
//   AutoToStringGenerator in Generator/Examples is a complete generator to learn from. The tests
//   run YOUR generator over small programs, compile the result and call the generated methods.
// ---------------------------------------------------------------------------------------------
[Generator]
public sealed class EnumNamesGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // TODO: build the pipeline and register the output
    }

    // TODO: a small equatable model (a record struct of strings) and a method that renders it to C#
}
