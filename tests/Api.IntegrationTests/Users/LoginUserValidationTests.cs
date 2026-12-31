using System.Net;
using System.Net.Http.Json;
using EnglishSprint.Api.IntegrationTests.Integration;
using EnglishSprint.Application.Common;
using EnglishSprint.Application.Users.Commands;
using EnglishSprint.Contracts.Users;
using EnglishSprint.Infrastructure.Persistence;
using EnglishSprint.Testing.Common.Fixtures;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSprint.Api.IntegrationTests.Users;

[Collection(IntegrationTestCollection.Name)]
public sealed class LoginUserValidationTests(IntegrationTestFixture fixture)
{
    private readonly HttpClient _client = fixture.Factory.CreateClient(
        new WebApplicationFactoryClientOptions { HandleCookies = true });

    [Fact]
    public async Task LoginUserCommand_ValidationFailure_ReturnsResultWithoutThrowing()
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var act = async () => await sender.Send(new LoginUserCommand("invalid username", "SecurePass1!"));

        var result = await act.Should().NotThrowAsync();
        result.Subject.IsFailure.Should().BeTrue();
        result.Subject.Error!.Code.Should().Be(Error.ValidationFailedCode);
    }

    [Theory]
    [InlineData("legacy@example.com")]
    [InlineData("two words")]
    [InlineData("_invalid-start")]
    [InlineData("đăng-nhập")]
    [InlineData("   ")]
    public async Task LoginUser_InvalidUsername_Returns422(string username)
    {
        using var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginUserRequest(username, "SecurePass1!"));

        await LoginUserTestHelpers.AssertValidationFailedAsync(
            response,
            assertErrors: errors =>
            {
                errors.Should().ContainKey("username");
                errors["username"].Should().NotBeEmpty();
            });
    }

    [Fact]
    public async Task LoginUser_EmptyPassword_Returns422()
    {
        using var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginUserRequest("valid-username", string.Empty));

        await LoginUserTestHelpers.AssertValidationFailedAsync(
            response,
            assertErrors: errors =>
            {
                errors.Should().ContainKey("password");
                errors["password"].Should().NotBeEmpty();
            });
    }

    [Fact]
    public async Task LoginUser_EmailOnlyPayloadWithMatchingPassword_Returns400WithoutCookie()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var email = $"legacy_{suffix}@example.com";
        const string password = "SecurePass1!";
        await fixture.SeedUserAsync($"sprinter_{suffix}", email, password);

        using var response = await _client.PostAsJsonAsync("/api/auth/login", new { email, password });

        await HttpValidationAssertions.AssertInvalidRequestAsync(response);
        response.Headers.Contains("Set-Cookie").Should().BeFalse();
    }

    [Fact]
    public async Task LoginUser_ValidationFailure_DoesNotInsert_UserSession()
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var databaseContext = scope.ServiceProvider.GetRequiredService<ApplicationDatabaseContext>();

        var sessionsBefore = await databaseContext.UserSessions.CountAsync();

        using var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginUserRequest("legacy@example.com", "SecurePass1!"));

        await LoginUserTestHelpers.AssertValidationFailedAsync(response);

        (await databaseContext.UserSessions.CountAsync()).Should().Be(sessionsBefore);
    }

    [Fact]
    public async Task LoginUser_SingleSubmit_InsertsOneSession()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var email = $"login_{suffix}@example.com";
        const string password = "SecurePass1!";

        var username = $"user_{suffix}";
        var seededUser = await fixture.SeedUserAsync(username, email, password);

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var databaseContext = scope.ServiceProvider.GetRequiredService<ApplicationDatabaseContext>();

        var sessionsForUserBefore = await databaseContext.UserSessions.CountAsync(
            session => session.UserId == seededUser.Id.Value);

        using var loginClient = fixture.Factory.CreateClient(
            new WebApplicationFactoryClientOptions { HandleCookies = true });

        using var loginResponse = await loginClient.PostAsJsonAsync(
            "/api/auth/login",
            new LoginUserRequest(username, password));

        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        loginResponse.Headers.Should().ContainKey("Set-Cookie");

        var sessionsForUserAfter = await databaseContext.UserSessions.CountAsync(
            session => session.UserId == seededUser.Id.Value);

        sessionsForUserAfter.Should().Be(sessionsForUserBefore + 1);
    }
}
