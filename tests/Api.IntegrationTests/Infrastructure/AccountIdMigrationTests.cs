using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using EnglishSprint.Domain.Users;
using EnglishSprint.Infrastructure.Migrations;
using EnglishSprint.Infrastructure.Persistence;
using EnglishSprint.Infrastructure.Persistence.Entities;
using Testcontainers.PostgreSql;

namespace EnglishSprint.Api.IntegrationTests.Infrastructure;

public sealed class AccountIdMigrationTests : IAsyncLifetime
{
    private static readonly DateTimeOffset FixtureTimestamp = new(2026, 7, 11, 12, 0, 0, TimeSpan.Zero);
    private const string FixtureHash = "synthetic-unused-hash";
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    [Fact]
    public async Task FreshInstall_GeneratesAndEnforcesUniqueNumericAccountIds()
    {
        await using var database = CreateDatabase();
        await database.Database.MigrateAsync();
        (await database.Database.GetAppliedMigrationsAsync()).Should()
            .ContainSingle().Which.Should().EndWith($"_{nameof(InitialCreate)}");
        var first = CreateUser("fresh-first");
        var second = CreateUser("fresh-second");

        database.Users.AddRange(first, second);
        await database.SaveChangesAsync();

        first.AccountId.Should().BePositive();
        second.AccountId.Should().BePositive().And.NotBe(first.AccountId);
        var columnType = await database.Database.SqlQueryRaw<string>(
            """
            SELECT data_type AS "Value" FROM information_schema.columns
            WHERE table_schema = 'app' AND table_name = 'users' AND column_name = 'account_id'
                AND is_identity = 'YES' AND is_nullable = 'NO'
            """).SingleAsync();
        columnType.Should().Be("bigint");

        var duplicate = CreateUser("duplicate-account-id");
        var failure = await Assert.ThrowsAsync<PostgresException>(() =>
            database.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO app.users
                    (id, account_id, display_name, email, password_hash, role, created_at, updated_at)
                OVERRIDING SYSTEM VALUE
                VALUES
                    ({duplicate.Id}, {first.AccountId}, {duplicate.DisplayName}, {duplicate.Email},
                     {FixtureHash}, {nameof(UserRole.User)}, {FixtureTimestamp}, {FixtureTimestamp})
                """));
        failure.SqlState.Should().Be(PostgresErrorCodes.UniqueViolation);
    }

    private ApplicationDatabaseContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<ApplicationDatabaseContext>()
            .UseNpgsql(_postgres.GetConnectionString(), npgsql => npgsql.MigrationsHistoryTable(
                "__ef_migrations_history", ApplicationDatabaseContext.SchemaName))
            .Options;

        return new ApplicationDatabaseContext(options);
    }

    private static UserRecord CreateUser(string alias) => new()
    {
        Id = Guid.NewGuid(),
        DisplayName = alias,
        Email = $"{alias}@example.test",
        PasswordHash = FixtureHash,
        Role = UserRole.User,
        CreatedAt = FixtureTimestamp,
        UpdatedAt = FixtureTimestamp,
    };
}
