using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishSprint.Api.IntegrationTests.Integration;
using EnglishSprint.Api.IntegrationTests.Users;
using EnglishSprint.Application.Abstractions.Auth;
using EnglishSprint.Contracts.Users;
using EnglishSprint.DataSeeder.Helpers;
using EnglishSprint.DataSeeder.Seeders;
using EnglishSprint.Domain.Users;
using EnglishSprint.Infrastructure.Persistence;
using EnglishSprint.Infrastructure.Persistence.Entities;
using EnglishSprint.Testing.Common.Fixtures;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSprint.Api.IntegrationTests.Infrastructure;

[Collection(IntegrationTestCollection.Name)]
public sealed class StagingUserSeederTests(IntegrationTestFixture fixture)
{
    private static readonly Guid AdminFixtureId = Guid.Parse("d4ce6f45-e660-487b-84f8-c5b316f3ccde");
    private static readonly Guid DemoFixtureId = Guid.Parse("67f7f0f7-5148-4d16-8977-066756b82c3a");
    private static readonly DateTimeOffset SeedTime = new(2026, 7, 11, 12, 0, 0, TimeSpan.Zero);
    private const string StagingDefault = "admin";
    private const string LocalPassword = "DevPass123!";

    [Fact]
    public async Task Seed_StagingCredentialsAuthorizeAdmin_AndLeaveOtherAccountsUntouched()
    {
        var otherAccount = await fixture.SeedUserAsync("unrelated-seed-user", "unrelated-seed-user@example.test", "SecurePass1!");
        var originalOtherAccount = await ReadUserAsync(otherAccount.Id.Value);

        await SeedAsync("staging", null, SeedConfigurationTests.StagingConnection);

        var firstAdmin = await ReadUserAsync(AdminFixtureId);
        firstAdmin.Should().NotBeNull();
        firstAdmin!.Role.Should().Be(UserRole.Admin);
        (await ReadUserAsync(DemoFixtureId)).Should().BeNull();
        await AssertLoginAsync("admin", StagingDefault, AdminFixtureId, HttpStatusCode.OK);

        await SeedAsync(null, null, SeedConfigurationTests.LocalConnection);

        var localDemo = await ReadUserAsync(DemoFixtureId);
        localDemo.Should().NotBeNull();
        await AssertLoginAsync("admin", LocalPassword, AdminFixtureId, HttpStatusCode.OK);
        await AssertLoginAsync("user", LocalPassword, DemoFixtureId, HttpStatusCode.Forbidden);

        await SeedAsync("staging", SeedConfigurationTests.StrongOverride, SeedConfigurationTests.StagingConnection);

        var updatedAdmin = await ReadUserAsync(AdminFixtureId);
        updatedAdmin.Should().NotBeNull();
        updatedAdmin!.AccountId.Should().Be(firstAdmin.AccountId);
        updatedAdmin.PasswordHash.Should().NotBe(firstAdmin.PasswordHash);
        (await ReadUserAsync(DemoFixtureId)).Should().BeEquivalentTo(localDemo);
        (await ReadUserAsync(otherAccount.Id.Value)).Should().BeEquivalentTo(originalOtherAccount);
        await AssertLoginAsync("admin", SeedConfigurationTests.StrongOverride, AdminFixtureId, HttpStatusCode.OK);

        using var unsignedClient = CreateClient();
        using var defaultLogin = await unsignedClient.PostAsJsonAsync("/api/auth/login", new LoginUserRequest("admin", StagingDefault));
        await LoginUserTestHelpers.AssertInvalidCredentialsAsync(defaultLogin);
    }

    private async Task SeedAsync(string? target, string? passwordOverride, string connectionString)
    {
        SeedConfiguration.TryCreate("true", target, passwordOverride, connectionString, out var configuration, out var error)
            .Should().BeTrue(error);
        configuration.Should().NotBeNull();

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<ApplicationDatabaseContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var hash = hasher.Hash(configuration!.Password);

        await UserSeeder.SeedAsync(database, hash, SeedTime, Path.Combine(AppContext.BaseDirectory, "Data"),
            new JsonSerializerOptions(JsonSerializerDefaults.Web), configuration.IsStaging);
    }

    private async Task<UserRecord?> ReadUserAsync(Guid id)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<ApplicationDatabaseContext>();
        return await database.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == id);
    }

    private async Task AssertLoginAsync(string username, string password, Guid expectedUserId, HttpStatusCode expectedAdminStatus)
    {
        using var client = CreateClient();
        using var login = await client.PostAsJsonAsync("/api/auth/login", new LoginUserRequest(username, password));
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var account = await login.Content.ReadFromJsonAsync<LoginUserResponse>();
        account.Should().NotBeNull();
        account!.UserId.Should().Be(expectedUserId);

        using var adminResponse = await client.GetAsync("/api/admin/ping");
        adminResponse.StatusCode.Should().Be(expectedAdminStatus);
    }

    private HttpClient CreateClient() =>
        fixture.Factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
}
