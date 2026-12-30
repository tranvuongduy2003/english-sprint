using System.Reflection;

namespace EnglishSprint.Api;

public static class AssemblyReference
{
    public static Assembly Assembly { get; } = typeof(AssemblyReference).Assembly;
}
