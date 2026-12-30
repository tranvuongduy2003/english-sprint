using System.Reflection;

namespace EnglishSprint.Contracts;

public static class AssemblyReference
{
    public static Assembly Assembly { get; } = typeof(AssemblyReference).Assembly;
}
