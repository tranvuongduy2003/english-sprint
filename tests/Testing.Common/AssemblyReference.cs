using System.Reflection;

namespace EnglishSprint.Testing.Common;

public static class AssemblyReference
{
    public static Assembly Assembly { get; } = typeof(AssemblyReference).Assembly;
}
