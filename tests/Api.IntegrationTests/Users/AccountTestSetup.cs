using System.Net.Http.Json;
using EnglishSprint.Application.Abstractions.Auth;
using EnglishSprint.Application.Abstractions.Persistence;
using EnglishSprint.Contracts.Users;
using EnglishSprint.Domain.Users;
using EnglishSprint.Infrastructure.Persistence;
using EnglishSprint.Testing.Common.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSprint.Api.IntegrationTests.Users;

internal static class AccountTestSetup
{
    private const string FixturePassword = "SecurePass1!";

    public static async Task<User> SeedUserAsync(
        this IntegrationTestFixture fixture,
        string displayName,
        string email,
        string password,
        UserRole role = UserRole.User)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDatabaseContext>();
        var user = User.Register(DisplayName.Create(displayName), EmailAddress.Create(email),
            hasher.Hash(Password.Create(password)), role, DateTimeOffset.UtcNow);

        await users.AddAsync(user);
        await context.SaveChangesAsync();
        return user;
    }

    public static async Task<Guid> SeedAndSignInAsync(
        this IntegrationTestFixture fixture, HttpClient client, string? email = null)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        email ??= $"test_{suffix}@example.com";
        var user = await fixture.SeedUserAsync($"Test User {suffix}", email, FixturePassword);
        using var response = await client.PostAsJsonAsync("/api/auth/login", new LoginUserRequest(email, FixturePassword));
        response.EnsureSuccessStatusCode();
        return user.Id.Value;
    }
}
