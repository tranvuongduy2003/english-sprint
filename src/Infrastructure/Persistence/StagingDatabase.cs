using Npgsql;

namespace EnglishSprint.Infrastructure.Persistence;

public static class StagingDatabase
{
    public static bool IsValid(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return false;
        }

        try
        {
            var database = new NpgsqlConnectionStringBuilder(connectionString);
            return database.Database == "english_sprint_staging"
                && database.SslMode == SslMode.VerifyFull
                && Uri.CheckHostName(database.Host) == UriHostNameType.Dns
                && database.Host!.EndsWith(".neon.tech", StringComparison.OrdinalIgnoreCase)
                && !database.Host.Contains("-pooler.", StringComparison.OrdinalIgnoreCase);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
