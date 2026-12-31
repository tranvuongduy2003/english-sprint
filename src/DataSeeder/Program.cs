using System.Text.Json;
using EnglishSprint.DataSeeder.Helpers;
using EnglishSprint.DataSeeder.Seeders;
using EnglishSprint.Domain.Exceptions;
using EnglishSprint.Domain.Users;
using EnglishSprint.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var enabled = Environment.GetEnvironmentVariable("ENGLISH_SPRINT_SEED");
var connectionString = SeedConfiguration.IsEnabled(enabled) ? ConnectionStringResolver.Resolve() : null;
if (!SeedConfiguration.TryCreate(
    enabled,
    Environment.GetEnvironmentVariable("ENGLISH_SPRINT_SEED_TARGET"),
    Environment.GetEnvironmentVariable("ENGLISH_SPRINT_STAGING_SEED_PASSWORD"),
    connectionString,
    out var seedConfiguration,
    out var error))
{
    Console.Error.WriteLine(error);
    return 1;
}

var dataDirectory = Path.Combine(AppContext.BaseDirectory, "Data");
if (!Directory.Exists(dataDirectory))
{
    Console.Error.WriteLine($"Data directory not found: {dataDirectory}");
    return 1;
}

var options = new DbContextOptionsBuilder<ApplicationDatabaseContext>()
    .UseNpgsql(connectionString, npgsql =>
        npgsql.MigrationsHistoryTable("__ef_migrations_history", ApplicationDatabaseContext.SchemaName))
    .Options;

await using var dbContext = new ApplicationDatabaseContext(options);

try
{
    Console.WriteLine("Applying migrations...");
    await dbContext.Database.MigrateAsync();
    Console.WriteLine("Migrations applied.");

    var identityHasher = new PasswordHasher<object>();
    var hash = identityHasher.HashPassword(null!, seedConfiguration.Password.Value);
    var passwordHash = PasswordHash.Create(hash);
    var now = DateTimeOffset.UtcNow;
    var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

    await UserSeeder.SeedAsync(dbContext, passwordHash, now, dataDirectory, jsonOptions, seedConfiguration.IsStaging);
}
catch (Exception exception) when (exception is NpgsqlException or DbUpdateException
    or InvalidOperationException or TimeoutException or IOException or InvalidDataException
    or JsonException or BusinessRuleValidationException)
{
    Console.Error.WriteLine("Synthetic account seeding failed.");
    return 1;
}

Console.WriteLine("Seeding complete.");
return 0;
