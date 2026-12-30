using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace EnglishSprint.Infrastructure.Persistence;

public static class DatabaseMigrationExtensions
{
    public static async Task ApplyMigrationsAsync(
        this IHost host,
        CancellationToken cancellationToken = default)
    {
        var environment = host.Services.GetRequiredService<IHostEnvironment>();
        if (!environment.IsDevelopment() && !environment.IsStaging())
        {
            return;
        }

        var configuration = host.Services.GetRequiredService<IConfiguration>();
        var connectionString = configuration.GetConnectionString("App");

        var logger = host.Services.GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(DatabaseMigrationExtensions));

        if (environment.IsStaging() && !StagingDatabase.IsValid(connectionString))
        {
            throw new InvalidOperationException("Staging requires a direct, TLS-verified Neon staging database connection.");
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            logger.LogWarning(
                "Skipping EF Core migrations: no PostgreSQL connection string is configured.");
            return;
        }

        await using var scope = host.Services.CreateAsyncScope();
        var databaseContext = scope.ServiceProvider.GetRequiredService<ApplicationDatabaseContext>();

        try
        {
            // MigrateAsync creates the app schema and migration history on a fresh database.
            await databaseContext.Database.MigrateAsync(cancellationToken);

            logger.LogInformation("EF Core database migrations are up to date.");
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Failed to apply EF Core migrations during startup.");
            throw;
        }
    }
}
