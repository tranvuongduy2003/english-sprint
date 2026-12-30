using System.Text.Json;

namespace EnglishSprint.DataSeeder.Helpers;

internal static class ConnectionStringResolver
{
    internal static string? Resolve()
    {
        return Environment.GetEnvironmentVariable("ConnectionStrings__app")
               ?? Environment.GetEnvironmentVariable("ConnectionStrings__App")
               ?? ReadFromAppSettings();
    }

    private static string? ReadFromAppSettings()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path))
        {
            return null;
        }

        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        return doc.RootElement
            .GetProperty("ConnectionStrings")
            .GetProperty("App")
            .GetString();
    }
}
