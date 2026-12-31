using System.Net;
using EnglishSprint.Api.IntegrationTests.Integration;
using EnglishSprint.Testing.Common.Fixtures;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace EnglishSprint.Api.IntegrationTests.Infrastructure;

[Collection(IntegrationTestCollection.Name)]
public sealed class DevelopmentCorsTests(IntegrationTestFixture fixture)
{
    [Theory]
    [InlineData("https://frontend.example.test", true)]
    [InlineData("http://localhost:5173", true)]
    [InlineData("http://127.0.0.1:5173", true)]
    [InlineData("http://frontend.example.test", false)]
    [InlineData("http://192.0.2.14:5173", false)]
    [InlineData("ftp://frontend.example.test", false)]
    [InlineData("not-an-origin", false)]
    public async Task LoginPreflight_OnlyPermitsConfiguredHttpsAndLoopbackHttp(string origin, bool allowed)
    {
        await using var factory = fixture.Factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Cors:AllowedOrigins:0"] = origin,
                    ["Cors:AllowedOrigins:1"] = "https://configured.example.test",
                })));
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/login");
        request.Headers.TryAddWithoutValidation("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        if (allowed)
        {
            response.Headers.GetValues("Access-Control-Allow-Origin").Should().ContainSingle().Which.Should().Be(origin);
            response.Headers.GetValues("Access-Control-Allow-Credentials").Should().ContainSingle().Which.Should().Be("true");
            response.Headers.GetValues("Access-Control-Allow-Methods").Should().Contain("POST");
            response.Headers.GetValues("Access-Control-Allow-Headers").Should().Contain("content-type");
        }
        else
        {
            response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
            response.Headers.Contains("Access-Control-Allow-Credentials").Should().BeFalse();
        }
    }
}
