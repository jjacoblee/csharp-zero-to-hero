// netstandard2.0 predates `init` setters and records. The compiler only needs this type to exist.
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit;
}
