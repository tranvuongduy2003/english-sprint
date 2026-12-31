using System.Net;
using System.Net.Http.Json;
using EnglishSprint.Api.IntegrationTests.Integration;
using EnglishSprint.Application.Abstractions.Auth;
using EnglishSprint.Application.Abstractions.Persistence;
using EnglishSprint.Application.Users.Commands;
using EnglishSprint.Contracts.Users;
using EnglishSprint.Domain.Users;
using EnglishSprint.Infrastructure.Persistence;
using EnglishSprint.Testing.Common.Fixtures;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSprint.Api.IntegrationTests.Users;

[Collection(IntegrationTestCollection.Name)]
public sealed class LoginUserTests(IntegrationTestFixture fixture)
{
    private readonly HttpClient _client = fixture.Factory.CreateClient(
        new WebApplicationFactoryClientOptions { HandleCookies = true });

    private HttpClient CreateClient() =>
        fixture.Factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

    [Fact]
    public async Task LoginUser_Returns200_AndSetsSessionCookie()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var email = $"login_{suffix}@example.com";
        const string password = "SecurePass1!";

        using var loginClient = CreateClient();

        var username = $"user_{suffix}";
        var seededUser = await fixture.SeedUserAsync(username, email, password);

        using var loginResponse = await loginClient.PostAsJsonAsync(
            "/api/auth/login",
            new LoginUserRequest(username, password));

        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        loginResponse.Headers.Should().ContainKey("Set-Cookie");

        var loginBody = await loginResponse.Content.ReadFromJsonAsync<LoginUserResponse>();
        loginBody.Should().NotBeNull();
        loginBody!.UserId.Should().Be(seededUser.Id.Value);
        loginBody.DisplayName.Should().Be(seededUser.DisplayName.Value);
        loginBody.Email.Should().Be(email);
        loginBody.Role.Should().Be(nameof(UserRole.User));
    }

    [Fact]
    public async Task LoginUser_MalformedJson_Returns400_INVALID_REQUEST()
    {
        using var response = await _client.PostAsync(
            "/api/auth/login",
            HttpValidationAssertions.JsonContent("{"));

        await HttpValidationAssertions.AssertInvalidRequestAsync(response);
    }

    [Fact]
    public async Task PasswordHasher_Verify_ReturnsTrue_ForSeededPassword()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var email = $"login_{suffix}@example.com";
        const string password = "SecurePass1!";

        var username = $"user_{suffix}";
        await fixture.SeedUserAsync(username, email, password);

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        var user = await userRepository.GetByUsernameAsync(username);

        user.Should().NotBeNull();
        passwordHasher.Verify(Password.Create(password), user!.PasswordHash).Should().BeTrue();
    }

    [Fact]
    public async Task UserRepository_GetByUsernameAsync_ReturnsNull_WhenUnknown()
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        var user = await userRepository.GetByUsernameAsync($"missing_{Guid.NewGuid():N}");

        user.Should().BeNull();
    }

    [Fact]
    public async Task LoginUserCommand_Succeeds_ForSeededUser()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var email = $"login_{suffix}@example.com";
        const string password = "SecurePass1!";

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var username = $"user_{suffix}";
        var seededUser = await fixture.SeedUserAsync(username, email, password);

        var loginResult = await sender.Send(new LoginUserCommand(username, password));

        loginResult.IsSuccess.Should().BeTrue();
        loginResult.Value!.UserId.Should().Be(seededUser.Id.Value);
        loginResult.Value.DisplayName.Should().Be($"user_{suffix}");
        loginResult.Value.SessionId.Should().NotBeEmpty();
    }

    [Fact]
    public async Task LoginUser_UnknownUsernameAndWrongPassword_ReturnSameError_AndCreateNoSession()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var username = $"user_{suffix}";
        var email = $"login_{suffix}@example.com";
        const string password = "SecurePass1!";
        await fixture.SeedUserAsync(username, email, password);

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<ApplicationDatabaseContext>();
        var sessionsBefore = await database.UserSessions.CountAsync();

        using var client = CreateClient();
        using var wrongPasswordResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginUserRequest(username, "WrongPass1!"));
        using var unknownUserResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginUserRequest($"unknown_{suffix}", password));

        var wrongPasswordProblem = await LoginUserTestHelpers.AssertInvalidCredentialsAsync(wrongPasswordResponse);
        var unknownUserProblem = await LoginUserTestHelpers.AssertInvalidCredentialsAsync(unknownUserResponse);
        wrongPasswordProblem.Title.Should().Be(unknownUserProblem.Title);
        wrongPasswordProblem.Detail.Should().Be(unknownUserProblem.Detail);
        wrongPasswordProblem.Type.Should().Be(unknownUserProblem.Type);
        (await database.UserSessions.CountAsync()).Should().Be(sessionsBefore);
    }

    [Fact]
    public async Task LoginUser_TrimmedMixedCaseUsername_Returns200_WhenNormalizedMatches()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var email = $"contact_{suffix}@example.com";
        var mixedCaseUsername = $"  Jane_{suffix.ToUpperInvariant()}  ";
        const string password = "SecurePass1!";

        using var loginClient = CreateClient();

        var username = $"jane_{suffix}";
        await fixture.SeedUserAsync(username, email, password);

        using var loginResponse = await loginClient.PostAsJsonAsync(
            "/api/auth/login",
            new LoginUserRequest(mixedCaseUsername, password));

        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        loginResponse.Headers.Should().ContainKey("Set-Cookie");
    }

    [Fact]
    public async Task LoginUser_AfterProfileEmailChange_SameUsernameReturnsUpdatedProfile()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var username = $"sprinter_{suffix}";
        var originalEmail = $"original_{suffix}@example.com";
        var updatedEmail = $"updated_{suffix}@example.com";
        const string password = "SecurePass1!";
        var seededUser = await fixture.SeedUserAsync(username, originalEmail, password);
        var request = new LoginUserRequest(username, password);

        using var client = CreateClient();
        using var login = await client.PostAsJsonAsync("/api/auth/login", request);
        login.EnsureSuccessStatusCode();

        using var profile = await client.PatchAsJsonAsync("/api/users/me", new UpdateProfileRequest(null, updatedEmail));
        profile.EnsureSuccessStatusCode();

        using var freshClient = CreateClient();
        using var relogin = await freshClient.PostAsJsonAsync("/api/auth/login", request);
        relogin.EnsureSuccessStatusCode();

        var body = await relogin.Content.ReadFromJsonAsync<LoginUserResponse>();
        body.Should().NotBeNull();
        body!.UserId.Should().Be(seededUser.Id.Value);
        body.Email.Should().Be(updatedEmail);
    }
}
