using System.Net;
using System.Net.Http.Json;
using EnglishSprint.Api.IntegrationTests.Integration;
using EnglishSprint.Testing.Common.Fixtures;
using FluentAssertions;

namespace EnglishSprint.Api.IntegrationTests.Users;

[Collection(IntegrationTestCollection.Name)]
public sealed class PrivateSignInTests(IntegrationTestFixture fixture)
{
    [Fact]
    public async Task PublicAccountCreationRouteIsUnavailable()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/users", new
        {
            DisplayName = "Synthetic student",
            Email = "synthetic@example.com",
            Password = "FixtureOnly1!"
        });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Headers.Should().NotContainKey("Set-Cookie");
    }
}
