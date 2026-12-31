using System.Net;
using System.Net.Http.Json;
using EnglishSprint.Api.IntegrationTests.Integration;
using EnglishSprint.Contracts.Users;
using EnglishSprint.Domain.Users;
using EnglishSprint.Testing.Common.Fixtures;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EnglishSprint.Api.IntegrationTests.Users;

[Collection(IntegrationTestCollection.Name)]
public sealed class AdminAuthorizationTests(IntegrationTestFixture fixture)
{
    private HttpClient CreateClient() =>
        fixture.Factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

    [Fact]
    public async Task AdminEndpoint_WithoutSession_Returns401()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync("/api/admin/ping");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AdminEndpoint_WithRegularUser_Returns403()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        using var client = CreateClient();

        var email = $"user_{suffix}@example.com";
        var username = $"user_{suffix}";
        await fixture.SeedUserAsync(username, email, "SecurePass1!");
        using var login = await client.PostAsJsonAsync("/api/auth/login", new LoginUserRequest(username, "SecurePass1!"));
        login.EnsureSuccessStatusCode();

        using var response = await client.GetAsync("/api/admin/ping");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AdminEndpoint_WithAdminUser_Returns200()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var email = $"admin_{suffix}@example.com";
        const string password = "SecurePass1!";

        var username = $"admin_{suffix}";
        await fixture.SeedUserAsync(username, email, password, UserRole.Admin);

        using var client = CreateClient();
        using var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginUserRequest(username, password));

        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        using var response = await client.GetAsync("/api/admin/ping");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
