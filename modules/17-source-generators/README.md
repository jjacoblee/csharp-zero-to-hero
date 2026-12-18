# 17 · Source generators

**Level:** expert · **Time:** 3 hours · **Prerequisites:** 05, 11, 15

<!-- real-world:start -->
## Real-world example

**The situation.** 400 tag definitions exist twice: in the PLC export, and in a C# file that someone
typed by hand. Every month a tag is added to one and not the other, and the screen shows a blank
where a value should be.

**What goes wrong.** Two copies of the same list drift apart. Code that looks names up by reflection
at runtime is slow and fails late, on the plant floor, instead of in your build.

**The solved pattern.** **Generate code from the one source of truth, at build time.** A source
generator is a small program the compiler runs while it builds yours. It reads the source of truth
and writes the repetitive C# for you, so a missing or misspelled name is a build error. The JSON
serializer, logging and regular expressions in .NET all use generators this way. The exercise builds
one for enums, the same idea at a size you can read in one sitting.

**Interview version:** "What is reflection, and when would you use it?"
**Job version:** a build that fails when the tag list and the code disagree, before anything reaches
the plant.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

Normally you write code, and the compiler turns it into a program. A **source generator** adds a
step in the middle: it is a small program that runs **inside the compiler**, looks at the code you
wrote, and writes additional C# files that are compiled together with yours.

```mermaid
flowchart LR
    A["Your code<br/>(.cs files)"] --> B["Compiler reads it<br/>and builds a model"]
    B --> C["Source generator<br/>inspects the model"]
    C --> D["Generated code<br/>(extra .cs files)"]
    A --> E["Compiler output<br/>(your program)"]
    D --> E
```

You have already used several without writing one:

| You wrote | A generator wrote the rest |
| --- | --- |
| `[LoggerMessage(...)] partial void StockLow(...)` (module 12) | the method body |
| `[GeneratedRegex("...")] partial Regex Slug()` | a hand-optimised matcher for that pattern |
| `[JsonSerializable(typeof(Order))]` (module 07) | serialisation code without reflection |

Why bother, when **reflection** can inspect types while the program runs? Because reflection is
slow, allocates memory, and does not work with ahead-of-time compilation (module 20). A generator
does the inspection once, at build time, and the result is ordinary fast code.

### How a generator sees your code

The compiler (its name is **Roslyn**) gives the generator two views:

- the **syntax tree**: the text of your code as a tree. "Here is an enum declaration called `Color`
  with three members."
- the **semantic model** with **symbols**: what the code *means*. "This `Color` is the type
  `Shop.Color`, it lives in namespace `Shop`, it carries the attribute `EnumNamesAttribute`."

### The three steps of every generator

```mermaid
flowchart LR
    F["1. Find<br/>'every enum with [EnumNames]'"] --> M["2. Extract a model<br/>plain data: namespace, name, members"]
    M --> R["3. Render<br/>build the C# text, AddSource(...)"]
```

Step 2 matters more than it looks. Your editor runs generators again on **every keystroke**. An
**incremental** generator avoids repeating work: if the extracted model is equal to last time, step
3 is skipped. That only works when the model is simple, comparable data (strings, numbers, a
`record struct`), and never the compiler's own big objects.

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **source generator** | code that runs in the compiler and adds source files to your project |
| **Roslyn** | the C# compiler, usable as a library |
| **syntax tree / syntax node** | your code's text as a tree / one piece of it |
| **symbol** | what a name means: a type, a method, a field |
| **attribute** | a `[Marker]` on a declaration that tools can look for |
| **`partial`** | a class or method whose parts can live in several files, some of them generated |
| **incremental generator** | a generator built as a pipeline that caches unchanged steps |
| **hint name** | the file name you give to a piece of generated code |
| **reflection** | inspecting types while the program runs: flexible, slow |
| **`netstandard2.0`** | the older target a generator project must use so every compiler host can load it |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> Source generators are a compiler feature, so they can run in a Framework project that uses an
> SDK-style project file and a recent compiler, but the generated code must itself be C#
> 7.3-compatible if the project stays on that language level, and most public generators assume
> modern .NET. In Framework code bases the same job is usually done by T4 templates or by reflection
> at start-up.
>
> More: [module 22, .NET Framework for modern .NET developers](../22-dotnet-framework/README.md).

## The short version, for experienced developers

A source generator is a compiler plug-in: it inspects your code **while it compiles** and adds more
C# to the compilation. It is how modern .NET replaced runtime reflection with compile-time code:
`System.Text.Json`, `[LoggerMessage]`, `[GeneratedRegex]`, the configuration binder and minimal APIs
all work this way. Understanding (and being able to write) one is a reliable marker of an expert.

## The TypeScript angle

| TypeScript world | .NET |
| --- | --- |
| decorators + `reflect-metadata` at runtime | attributes + a source generator at compile time |
| a `ts-morph` / `ts-patch` transformer, a Babel plugin | `IIncrementalGenerator` |
| codegen scripts (`prisma generate`, `graphql-codegen`) | the same idea, but inside the compiler, on every keystroke |
| mapped / conditional types | no equivalent in the type system; generate the code instead |

What generators can do: **add** new files (new types, the other half of a `partial` type or method).
What they cannot do: change or remove code you wrote. That restriction keeps builds understandable.

## Anatomy of an incremental generator

```csharp
[Generator]
public sealed class MyGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // 1. Constant source (for example the marker attribute).
        context.RegisterPostInitializationOutput(ctx => ctx.AddSource("MyAttribute.g.cs", "..."));

        // 2. A pipeline: find the declarations you care about and reduce each to a small MODEL.
        var models = context.SyntaxProvider.ForAttributeWithMetadataName(
            "My.Namespace.MyAttribute",
            predicate: static (node, _) => node is ClassDeclarationSyntax,    // cheap syntax filter
            transform: static (ctx, _) => new Model(ctx.TargetSymbol.Name));  // semantic work

        // 3. Models in, source out.
        context.RegisterSourceOutput(models, static (ctx, model) => ctx.AddSource($"{model.Name}.g.cs", Render(model)));
    }
}
```

**Incremental** is the important word. The IDE re-runs generators on every keystroke. The pipeline
caches each stage and re-runs later stages only when a stage's output *changed*, which it decides
with `Equals`. Therefore:

- The model must have **value equality**: a `record struct` of strings and primitives.
- The model must **never** contain `ISymbol`, `SyntaxNode` or `Compilation`. They are never equal
  between edits (cache always misses, the IDE crawls) and they keep entire compilations alive in memory.
- Use `ForAttributeWithMetadataName`; it is backed by an index and orders of magnitude cheaper
  than scanning every syntax node.

## Project setup

- The generator project targets **`netstandard2.0`** (it is loaded into the compiler, including
  Visual Studio's, whatever your app targets).
- The consumer references it as an analyzer:
  `<ProjectReference Include="..." OutputItemType="Analyzer" ReferenceOutputAssembly="false" />`
- `<EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>` writes the output to
  `obj/.../generated/` so you can read it. Open those files after building this module.

## Testing a generator

A generator is a pure function from a compilation to source text, so it is very testable:
build a `CSharpCompilation` from a string, run a `CSharpGeneratorDriver`, then either inspect the
generated trees or, as this module's tests do, emit the result to an in-memory assembly and
**call the generated code**. Snapshot testing (Verify) is the common alternative.

## Run it

```bash
dotnet test --project modules/17-source-generators --filter-namespace "*.Examples"
dotnet test --project modules/17-source-generators --filter-namespace "*.Tests"

# read what was generated for the examples
find modules/17-source-generators/obj -path "*generated*" -name "*.cs"
```

## Exercises, step by step

This module has one larger exercise, in `Generator/Exercises/EnumNamesGenerator.cs`. Read `Generator/Examples/AutoToStringGenerator.cs` first: it is a complete, commented generator with the same three steps. The tests compile small programs with your generator and call the generated code. After changing a generator, rebuild. If your editor keeps running the old version, restart it (or its C# language server): generators are loaded once per compiler process.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `EnumNamesGenerator`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

`Color.Red.ToString()` is surprisingly slow, because it looks the name up by reflection. Write a generator that, for every enum marked `[EnumNames]`, creates a class `<EnumName>Extensions` with a fast `ToName()` method (a `switch` with one line per member) and a constant `MemberCount`. The exact output shape is in the comment at the top of the exercise file.

**New ideas you will use**

- `context.SyntaxProvider.ForAttributeWithMetadataName("Generators.EnumNamesAttribute", predicate, transform)` is step 1 and 2 in one call: it finds declarations carrying the attribute and lets you turn each into a model.
- In `transform`, `attributeContext.TargetSymbol` is the enum as an `INamedTypeSymbol`. Its members are the `IFieldSymbol`s that have a constant value.
- The model must be plain, comparable data. A `record struct EnumModel(string? Namespace, string Name, string Members)` with the member names joined by commas works well.
- `context.RegisterSourceOutput(models, (output, model) => output.AddSource(hintName, text))` is step 3.

**A plan in plain words**

1. Predicate: `node is EnumDeclarationSyntax`.
2. Transform: read the namespace (or `null` for the global namespace), the enum's name and its member names, and return the model.
3. Write a `Render(model)` method that builds the source text with a `StringBuilder`: optional `namespace X {`, the class, the constant, the `switch` with one arm per member, the `_ => value.ToString()` fallback, and the closing braces.
4. Register the output with the hint name `<EnumName>Extensions.g.cs`.

<details>
<summary>Hint 1</summary>

Namespace: `symbol.ContainingNamespace.IsGlobalNamespace ? null : symbol.ContainingNamespace.ToDisplayString()`

</details>

<details>
<summary>Hint 2</summary>

Members: `symbol.GetMembers().OfType<IFieldSymbol>().Where(f => f.ConstantValue is not null).Select(f => f.Name)`

</details>

<details>
<summary>Hint 3</summary>

An enum with no members must still work: `"".Split(',')` gives one empty string, so treat an empty member list separately.

</details>

<details>
<summary>Hint 4</summary>

When a test fails with a compile error in generated code, print what `Render` returns and read it like any other C# file. Most bugs are a missing brace or comma.

</details>

**Common mistakes**

- Putting the `INamedTypeSymbol` itself into the model. It works, but symbols are never "equal" between two compilations, so the caching is silently lost and the editor slows down in large solutions.
- An array (`string[]`) in the record. Arrays compare by identity, not content, which breaks caching in the same way. That is why the solution joins the names into one string.
- Forgetting the fallback arm. An enum variable can hold a number that has no name (`(Color)42`); without `_ =>` the switch throws.

**Check it:** `make test M=17` &nbsp;·&nbsp; Windows: `.\course test 17`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Generator/Solutions/README.md#exercise-1).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- Do not write a generator when a generic method, an interface or a bit of reflection at startup
  is good enough. They are expensive to write, test and debug.
- Reach for one when you need: zero reflection (Native AOT, trimming), compile-time validation
  (errors as diagnostics instead of runtime exceptions), or to remove boilerplate that must stay
  in sync with types.
- Report problems as diagnostics (`context.ReportDiagnostic`) with a stable id, not by throwing.
- Emit `// <auto-generated/>` and fully qualified names (`global::System.String`) so user code
  cannot break yours with a `using` or a type named `System`.
- Related Roslyn extension points: **analyzers** (custom warnings/errors) and **code fixes**
  (the lightbulb). Teams encode their architectural rules as analyzers.
- Interceptors (the mechanism behind the minimal-API and configuration-binder generators) let
  generated code replace specific calls; powerful and intentionally hard to use.
