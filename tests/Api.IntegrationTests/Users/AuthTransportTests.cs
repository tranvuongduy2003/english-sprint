using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using EnglishSprint.Api.Auth;
using EnglishSprint.Api.Common;
using EnglishSprint.Api.IntegrationTests.Integration;
using EnglishSprint.Application.Abstractions.Auth;
using EnglishSprint.Application.Abstractions.Persistence;
using EnglishSprint.Application.Common;
using EnglishSprint.Application.Options;
using EnglishSprint.Application.Users.Commands;
using EnglishSprint.Domain.Users;
using EnglishSprint.Testing.Common.Fixtures;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace EnglishSprint.Api.IntegrationTests.Users;

[Collection(IntegrationTestCollection.Name)]
public sealed class AuthTransportTests(IntegrationTestFixture fixture)
{
    [Fact]
    public async Task SessionWithMissingAccount_CannotAccessProtectedEndpoint()
    {
        var sessionId = Guid.NewGuid();
        await using var factory = fixture.CreateFactory(services =>
            RegisterResolvedSession(services, sessionId, UserId.New()));
        using var client = factory.CreateClient();
        using var request = CreateSessionRequest(factory, HttpMethod.Get, "/api/auth/me", sessionId);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_WhenAccountDisappearsAfterAuthentication_ReturnsNotFound()
    {
        var user = await SeedAccountAsync();
        var sessionId = Guid.NewGuid();

        var users = Substitute.For<IUserRepository>();
        users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(
            Task.FromResult<User?>(user),
            Task.FromResult<User?>(null));

        await using var factory = fixture.CreateFactory(services =>
        {
            RegisterResolvedSession(services, sessionId, user.Id);
            services.RemoveAll<IUserRepository>();
            services.AddSingleton(users);
        });
        using var client = factory.CreateClient();
        using var request = CreateSessionRequest(factory, HttpMethod.Get, "/api/auth/me", sessionId);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Code.Should().Be("USER_NOT_FOUND");
    }

    [Fact]
    public async Task Logout_WhenRevocationReturnsFailure_ReportsFailureAndKeepsCookie()
    {
        var user = await SeedAccountAsync();
        var sessionId = Guid.NewGuid();
        var sender = Substitute.For<ISender>();
        var command = new LogoutUserCommand(sessionId, user.Id.Value);
        sender.Send(command, Arg.Any<CancellationToken>()).Returns(
            Task.FromResult(Result.Failure(Error.Conflict("REVOCATION_CONFLICT", "Revocation must be retried."))));

        await using var factory = fixture.CreateFactory(services =>
        {
            RegisterResolvedSession(services, sessionId, user.Id);
            services.RemoveAll<ISender>();
            services.AddSingleton(sender);
        });
        using var client = factory.CreateClient();
        using var request = CreateSessionRequest(factory, HttpMethod.Post, "/api/auth/logout", sessionId);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        response.Headers.Contains("Set-Cookie").Should().BeFalse();
        var problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Code.Should().Be("REVOCATION_CONFLICT");
        await sender.Received(1).Send(command, Arg.Any<CancellationToken>());
    }

    [Fact]
    public void CurrentUserAccessor_ReportsAuthenticationForValidUserClaim()
    {
        var context = new DefaultHttpContext();
        var httpContextAccessor = Substitute.For<IHttpContextAccessor>();
        httpContextAccessor.HttpContext.Returns(context);
        var currentUser = new CurrentUserAccessor(httpContextAccessor);
        var userId = UserId.New();

        currentUser.IsAuthenticated.Should().BeFalse();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(SessionAuthenticationDefaults.UserIdClaimType, userId.ToString())],
            SessionAuthenticationDefaults.Scheme));
        currentUser.IsAuthenticated.Should().BeTrue();
        currentUser.UserId.Should().Be(userId);
    }

    private Task<User> SeedAccountAsync()
    {
        var alias = $"auth_{Guid.NewGuid():N}";
        return fixture.SeedUserAsync(alias, $"{alias}@example.com", "SecurePass1!");
    }

    private static void RegisterResolvedSession(IServiceCollection services, Guid sessionId, UserId userId)
    {
        var sessionStore = Substitute.For<ISessionStore>();
        sessionStore.ResolveUserIdAsync(sessionId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<UserId?>(userId));
        services.RemoveAll<ISessionStore>();
        services.AddSingleton(sessionStore);
    }

    private static HttpRequestMessage CreateSessionRequest(
        IntegrationTestWebApplicationFactory factory,
        HttpMethod method,
        string path,
        Guid sessionId)
    {
        var options = factory.Services.GetRequiredService<IOptions<AuthSessionOptions>>().Value;
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add("Cookie", $"{options.CookieName}={sessionId:D}");
        return request;
    }
}
