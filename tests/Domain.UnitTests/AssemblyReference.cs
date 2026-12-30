using System.Reflection;

namespace EnglishSprint.Domain.UnitTests;

public static class AssemblyReference
{
    public static Assembly Assembly { get; } = typeof(AssemblyReference).Assembly;
}
