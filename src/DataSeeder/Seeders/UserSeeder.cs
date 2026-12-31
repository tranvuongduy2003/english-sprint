using System.Text.Json;
using EnglishSprint.DataSeeder.Models;
using EnglishSprint.Domain.Users;
using EnglishSprint.Infrastructure.Persistence;
using EnglishSprint.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnglishSprint.DataSeeder.Seeders;

internal static class UserSeeder
{
    private static readonly Guid StagingAdminId = new("d4ce6f45-e660-487b-84f8-c5b316f3ccde");

    internal static async Task SeedAsync(
        ApplicationDatabaseContext dbContext,
        PasswordHash passwordHash,
        DateTimeOffset now,
        string dataDirectory,
        JsonSerializerOptions jsonOptions,
        bool isStaging)
    {
        var filePath = Path.Combine(dataDirectory, "Users.json");
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Synthetic user data was not found.");
        }

        var json = await File.ReadAllTextAsync(filePath);
        var seeds = JsonSerializer.Deserialize<List<UserSeed>>(json, jsonOptions);

        if (seeds is null or { Count: 0 })
        {
            throw new InvalidDataException("Synthetic user data is empty or invalid.");
        }

        if (isStaging)
        {
            var stagingAdmins = seeds.Where(seed => seed.Id == StagingAdminId).ToList();
            if (stagingAdmins is not [{ Username: "admin", Role: nameof(UserRole.Admin) }])
            {
                throw new InvalidDataException("Synthetic staging administrator data is invalid.");
            }

            seeds = stagingAdmins;
        }

        var normalizedSeeds = seeds
            .Select(seed => new
            {
                seed.Id,
                Username = Username.Create(seed.Username).Value,
                seed.DisplayName,
                Email = seed.Email.ToLowerInvariant(),
                Role = Enum.Parse<UserRole>(seed.Role),
            })
            .ToList();

        var seedIds = normalizedSeeds.Select(seed => seed.Id).ToList();
        var existingUsers = await dbContext.Users
            .AsTracking()
            .Where(user => seedIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id);

        var added = 0;
        var updated = 0;

        foreach (var seed in normalizedSeeds)
        {
            if (!existingUsers.TryGetValue(seed.Id, out var existingUser))
            {
                dbContext.Users.Add(new UserRecord
                {
                    Id = seed.Id,
                    Username = seed.Username,
                    DisplayName = seed.DisplayName,
                    Email = seed.Email,
                    PasswordHash = passwordHash.Value,
                    Role = seed.Role,
                    CreatedAt = now,
                    UpdatedAt = now,
                    RowVersion = 1,
                });
                added++;
                continue;
            }

            existingUser.Username = seed.Username;
            existingUser.DisplayName = seed.DisplayName;
            existingUser.Email = seed.Email;
            existingUser.PasswordHash = passwordHash.Value;
            existingUser.Role = seed.Role;
            existingUser.UpdatedAt = now;
            existingUser.RowVersion = Math.Max(existingUser.RowVersion + 1, 1);
            updated++;
        }

        await dbContext.SaveChangesAsync();

        Console.WriteLine($"Ensured {normalizedSeeds.Count} users ({added} added, {updated} updated).");
    }
}
