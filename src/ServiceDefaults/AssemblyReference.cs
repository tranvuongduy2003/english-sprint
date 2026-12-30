using System.Reflection;

namespace EnglishSprint.ServiceDefaults;

public static class AssemblyReference
{
    public static Assembly Assembly { get; } = typeof(AssemblyReference).Assembly;
}
