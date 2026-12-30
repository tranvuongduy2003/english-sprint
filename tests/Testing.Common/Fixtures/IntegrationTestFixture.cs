using EnglishSprint.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace EnglishSprint.Testing.Common.Fixtures;

public sealed class IntegrationTestFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgresContainer = new PostgreSqlBuilder("postgres:16-alpine")
        .Build();

    public IntegrationTestWebApplicationFactory Factory { get; private set; } = null!;

    public IntegrationTestWebApplicationFactory CreateFactory(
        Action<IServiceCollection>? configureTestServices = null) =>
        new(
            _postgresContainer.GetConnectionString(),
            configureTestServices);

    public async Task InitializeAsync()
    {
        await _postgresContainer.StartAsync();

        Factory = CreateFactory();

        await ApplyMigrationsAsync();
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        await _postgresContainer.DisposeAsync();
    }

    private async Task ApplyMigrationsAsync()
    {
        var options = new DbContextOptionsBuilder<ApplicationDatabaseContext>()
            .UseNpgsql(
                _postgresContainer.GetConnectionString(),
                npgsql => npgsql.MigrationsHistoryTable(
                    "__ef_migrations_history",
                    ApplicationDatabaseContext.SchemaName))
            .Options;

        await using var databaseContext = new ApplicationDatabaseContext(options);
        await databaseContext.Database.MigrateAsync();
    }
}
