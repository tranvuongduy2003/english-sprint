using System.Reflection;

namespace EnglishSprint.Api.IntegrationTests;

public static class AssemblyReference
{
    public static Assembly Assembly { get; } = typeof(AssemblyReference).Assembly;
}
