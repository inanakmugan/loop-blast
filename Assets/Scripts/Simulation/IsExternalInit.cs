namespace System.Runtime.CompilerServices
{
    // The compiler needs this type to emit the init accessors of C# 9
    // positional records; the Unity profile does not ship it.
    internal static class IsExternalInit
    {
    }
}
