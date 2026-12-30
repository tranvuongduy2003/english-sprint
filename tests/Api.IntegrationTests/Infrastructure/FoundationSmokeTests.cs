using System.Threading.Channels;
using System.Net;
using EnglishSprint.Api.IntegrationTests.Integration;
using EnglishSprint.Application.Abstractions.Auth;
using EnglishSprint.Application.Abstractions.IntegrationEvents;
using EnglishSprint.Application.Abstractions.Persistence;
using EnglishSprint.Testing.Common.Fixtures;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSprint.Api.IntegrationTests.Infrastructure;

[Collection(IntegrationTestCollection.Name)]
public sealed class FoundationSmokeTests(IntegrationTestFixture fixture)
{
    private readonly HttpClient _client = fixture.Factory.CreateClient(
        new WebApplicationFactoryClientOptions { HandleCookies = true });

    [Fact]
    public async Task HealthEndpoint_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public void InfrastructurePorts_AreRegistered()
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var services = scope.ServiceProvider;

        services.GetService<IUserRepository>().Should().NotBeNull();
        services.GetService<ISessionStore>().Should().NotBeNull();
        services.GetService<Channel<QueuedIntegrationEvent>>().Should().NotBeNull();
        services.GetService<IIntegrationEventPublisher>().Should().NotBeNull();
    }
}
