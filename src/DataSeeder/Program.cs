using System.Net;
using System.Text.Json;
using EnglishSprint.DataSeeder.Helpers;
using EnglishSprint.DataSeeder.Seeders;
using EnglishSprint.Domain.Users;
using EnglishSprint.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

const string defaultPassword = "DevPass123!";

if (!string.Equals(Environment.GetEnvironmentVariable("ENGLISH_SPRINT_SEED"), "true", StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine("Synthetic account seeding requires ENGLISH_SPRINT_SEED=true.");
    return 1;
}

var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

var connectionString = ConnectionStringResolver.Resolve();
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("Connection string 'App' not found.");
    return 1;
}

var isStaging = string.Equals(
    Environment.GetEnvironmentVariable("ENGLISH_SPRINT_SEED_TARGET"), "staging", StringComparison.Ordinal);
var seedPassword = defaultPassword;
if (isStaging)
{
    seedPassword = Environment.GetEnvironmentVariable("ENGLISH_SPRINT_STAGING_SEED_PASSWORD") ?? string.Empty;
    if (!StagingDatabase.IsValid(connectionString) || seedPassword.Length < 20 || seedPassword == defaultPassword)
    {
        Console.Error.WriteLine("Staging seeding requires a direct, TLS-verified Neon staging database and a unique fixture password of at least 20 characters.");
        return 1;
    }
}
else
{
    var host = new NpgsqlConnectionStringBuilder(connectionString).Host;
    if (!string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
        && !(IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address)))
    {
        Console.Error.WriteLine("Local synthetic accounts can only be seeded into a loopback PostgreSQL database.");
        return 1;
    }
}

var password = Password.Create(seedPassword);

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

Console.WriteLine("Applying migrations...");
await dbContext.Database.MigrateAsync();
Console.WriteLine("Migrations applied.");

var identityHasher = new PasswordHasher<object>();
var hash = identityHasher.HashPassword(null!, password.Value);
var passwordHash = PasswordHash.Create(hash);
var now = DateTimeOffset.UtcNow;

await UserSeeder.SeedAsync(dbContext, passwordHash, now, dataDirectory, jsonOptions);

Console.WriteLine("Seeding complete.");
return 0;
