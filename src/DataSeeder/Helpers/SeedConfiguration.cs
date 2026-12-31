using System.Diagnostics.CodeAnalysis;
using System.Net;
using EnglishSprint.Domain.Exceptions;
using EnglishSprint.Infrastructure.Persistence;
using Npgsql;
using Credential = EnglishSprint.Domain.Users.Password;

namespace EnglishSprint.DataSeeder.Helpers;

internal sealed record SeedConfiguration(bool IsStaging, Credential Password)
{
    private const string LocalPassword = "DevPass123!";
    private const string StagingDefaultPassword = "admin";
    private const int MinimumStagingOverrideLength = 20;

    internal static bool IsEnabled(string? enabled) =>
        string.Equals(enabled, "true", StringComparison.OrdinalIgnoreCase);

    internal static bool TryCreate(
        string? enabled,
        string? seedTarget,
        string? passwordOverride,
        string? connectionString,
        [NotNullWhen(true)] out SeedConfiguration? configuration,
        out string error)
    {
        configuration = null;

        if (!IsEnabled(enabled))
        {
            error = "Synthetic account seeding requires ENGLISH_SPRINT_SEED=true.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            error = "Connection string 'App' not found.";
            return false;
        }

        if (string.Equals(seedTarget, "staging", StringComparison.Ordinal))
        {
            return TryCreateStaging(passwordOverride, connectionString, out configuration, out error);
        }

        if (!IsLoopbackDatabase(connectionString))
        {
            error = "Local synthetic accounts can only be seeded into a loopback PostgreSQL database.";
            return false;
        }

        configuration = new SeedConfiguration(false, Credential.Create(LocalPassword));
        error = string.Empty;
        return true;
    }

    private static bool TryCreateStaging(
        string? passwordOverride,
        string connectionString,
        [NotNullWhen(true)] out SeedConfiguration? configuration,
        out string error)
    {
        configuration = null;
        if (!StagingDatabase.IsValid(connectionString))
        {
            error = "Staging seeding requires a direct, TLS-verified Neon staging database.";
            return false;
        }

        if (passwordOverride is null)
        {
            configuration = new SeedConfiguration(true, Credential.ForCredentialVerification(StagingDefaultPassword));
            error = string.Empty;
            return true;
        }

        const string overrideError = "The staging fixture password override must differ from the local fixture credential, contain at least 20 characters and meet the password rules.";
        if (passwordOverride.Length < MinimumStagingOverrideLength || passwordOverride == LocalPassword)
        {
            error = overrideError;
            return false;
        }

        try
        {
            configuration = new SeedConfiguration(true, Credential.Create(passwordOverride));
            error = string.Empty;
            return true;
        }
        catch (BusinessRuleValidationException)
        {
            error = overrideError;
            return false;
        }
    }

    private static bool IsLoopbackDatabase(string connectionString)
    {
        try
        {
            var host = new NpgsqlConnectionStringBuilder(connectionString).Host;
            return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
                || (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address));
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
