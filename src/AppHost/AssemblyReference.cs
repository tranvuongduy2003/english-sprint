using System.Reflection;

namespace EnglishSprint.AppHost;

public static class AssemblyReference
{
    public static Assembly Assembly { get; } = typeof(AssemblyReference).Assembly;
}
