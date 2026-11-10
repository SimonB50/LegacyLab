#if NET35
namespace System.Runtime.CompilerServices;

/// <summary>
/// Compiler polyfill for .NET 3.5 targets (v5, v7); the C# compiler recognises the attribute by its full name.
/// </summary>
[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
internal sealed class CallerMemberNameAttribute : Attribute
{
}
#endif
