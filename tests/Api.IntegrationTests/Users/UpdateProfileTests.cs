using System.Net;
using System.Net.Http.Json;
using EnglishSprint.Api.IntegrationTests.Integration;
using EnglishSprint.Contracts.Users;
using EnglishSprint.Testing.Common.Fixtures;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EnglishSprint.Api.IntegrationTests.Users;

[Collection(IntegrationTestCollection.Name)]
public sealed class UpdateProfileTests(IntegrationTestFixture fixture)
{
    private readonly HttpClient _client = fixture.Factory.CreateClient(
        new WebApplicationFactoryClientOptions { HandleCookies = true });

    [Fact]
    public async Task UpdateDisplayName_Returns200_WithUpdatedValues()
    {
        var userId = await SignInAsync();

        var request = new UpdateProfileRequest("Updated Name", null);
        using var response = await _client.PatchAsJsonAsync("/api/users/me", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<UpdateProfileResponse>();
        result.Should().NotBeNull();
        result!.DisplayName.Should().Be("Updated Name");
        result.UserId.Should().Be(userId);

        using var me = await _client.GetAsync("/api/auth/me");
        var current = await me.Content.ReadFromJsonAsync<LoginUserResponse>();
        current!.DisplayName.Should().Be("Updated Name");
    }

    [Fact]
    public async Task UpdateEmail_Returns200_WithUpdatedEmail()
    {
        var userId = await SignInAsync();

        var request = new UpdateProfileRequest(null, "newemail@example.com");
        using var response = await _client.PatchAsJsonAsync("/api/users/me", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<UpdateProfileResponse>();
        result.Should().NotBeNull();
        result!.Email.Should().Be("newemail@example.com");
    }

    [Fact]
    public async Task UpdateEmail_WhenTakenByAnotherUser_Returns422()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        await SignInAsync($"first_{suffix}@example.com");
        await SignInAsync($"second_{suffix}@example.com");

        var request = new UpdateProfileRequest(null, $"first_{suffix}@example.com");
        using var response = await _client.PatchAsJsonAsync("/api/users/me", request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task UpdateDisplayName_WhenEmpty_Returns422()
    {
        await SignInAsync();

        var request = new UpdateProfileRequest("", null);
        using var response = await _client.PatchAsJsonAsync("/api/users/me", request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task UpdateProfile_WhenNotAuthenticated_Returns401()
    {
        using var client = fixture.Factory.CreateClient();
        var request = new UpdateProfileRequest("New Name", null);
        using var response = await client.PatchAsJsonAsync("/api/users/me", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("DELETE")]
    public async Task FormerAvatarRoute_WhenAuthenticated_Returns404(string method)
    {
        await SignInAsync();

        using var request = new HttpRequestMessage(new HttpMethod(method), "/api/users/me/avatar");
        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task<Guid> SignInAsync(string? email = null)
    {
        return await fixture.SeedAndSignInAsync(_client, email);
    }
}
