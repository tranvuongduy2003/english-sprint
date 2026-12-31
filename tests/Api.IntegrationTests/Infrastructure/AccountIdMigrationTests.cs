using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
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
        var applied = (await database.Database.GetAppliedMigrationsAsync()).ToArray();
        applied.Should().HaveCount(2);
        applied[0].Should().EndWith($"_{nameof(InitialCreate)}");
        applied[1].Should().EndWith($"_{nameof(AddUsernames)}");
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
                    (id, account_id, username, display_name, email, password_hash, role, created_at, updated_at)
                OVERRIDING SYSTEM VALUE
                VALUES
                    ({duplicate.Id}, {first.AccountId}, {duplicate.Username}, {duplicate.DisplayName}, {duplicate.Email},
                     {FixtureHash}, {nameof(UserRole.User)}, {FixtureTimestamp}, {FixtureTimestamp})
                """));
        failure.SqlState.Should().Be(PostgresErrorCodes.UniqueViolation);
        failure.ConstraintName.Should().Be("ux_users_account_id");
    }

    [Fact]
    public async Task FreshInstall_EnforcesRequiredUniqueNormalizedUsernames()
    {
        await using var database = CreateDatabase();
        await database.Database.MigrateAsync();
        var user = CreateUser("sprinter");
        database.Users.Add(user);
        await database.SaveChangesAsync();

        var missingUsername = CreateUser("missing-username");
        var missing = await Assert.ThrowsAsync<PostgresException>(() =>
            database.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO app.users (id, display_name, email, password_hash, role, created_at, updated_at)
                VALUES ({missingUsername.Id}, {missingUsername.DisplayName}, {missingUsername.Email},
                    {FixtureHash}, {nameof(UserRole.User)}, {FixtureTimestamp}, {FixtureTimestamp})
                """));
        missing.SqlState.Should().Be(PostgresErrorCodes.NotNullViolation);
        missing.ColumnName.Should().Be("username");

        var duplicateUsername = CreateUser("duplicate-username");
        var duplicate = await Assert.ThrowsAsync<PostgresException>(() =>
            database.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO app.users (id, username, display_name, email, password_hash, role, created_at, updated_at)
                VALUES ({duplicateUsername.Id}, {user.Username}, {duplicateUsername.DisplayName},
                    {duplicateUsername.Email}, {FixtureHash}, {nameof(UserRole.User)}, {FixtureTimestamp}, {FixtureTimestamp})
                """));
        duplicate.SqlState.Should().Be(PostgresErrorCodes.UniqueViolation);
        duplicate.ConstraintName.Should().Be("ux_users_username");

        var unnormalizedUsername = CreateUser("unnormalized-username");
        var unnormalized = await Assert.ThrowsAsync<PostgresException>(() =>
            database.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO app.users (id, username, display_name, email, password_hash, role, created_at, updated_at)
                VALUES ({unnormalizedUsername.Id}, {user.Username.ToUpperInvariant()}, {unnormalizedUsername.DisplayName},
                    {unnormalizedUsername.Email}, {FixtureHash}, {nameof(UserRole.User)}, {FixtureTimestamp}, {FixtureTimestamp})
                """));
        unnormalized.SqlState.Should().Be(PostgresErrorCodes.CheckViolation);
    }

    [Fact]
    public async Task UpgradeFromInitialCreate_BackfillsUsernamesAndPreservesAccountDataAndSessionOwnership()
    {
        await using var database = CreateDatabase();
        var initialMigration = database.Database.GetMigrations().Single(id => id.EndsWith($"_{nameof(InitialCreate)}"));
        await database.GetService<IMigrator>().MigrateAsync(initialMigration);

        var adminId = Guid.Parse("d4ce6f45-e660-487b-84f8-c5b316f3ccde");
        var demoId = Guid.Parse("67f7f0f7-5148-4d16-8977-066756b82c3a");
        var unrelatedId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var sessionExpiry = FixtureTimestamp.AddHours(1);

        var admin = await InsertLegacyUserAsync(database, adminId, "Prior administrator", "changed-admin@example.test", UserRole.Admin);
        var demo = await InsertLegacyUserAsync(database, demoId, "Prior demo", "changed-demo@example.test", UserRole.User);
        var unrelated = await InsertLegacyUserAsync(database, unrelatedId, "Other user", "admin@englishsprint.test", UserRole.User);

        await database.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO app.user_sessions (id, user_id, created_at, expires_at, last_seen_at)
            VALUES ({sessionId}, {unrelatedId}, {FixtureTimestamp}, {sessionExpiry}, {FixtureTimestamp})
            """);

        await database.Database.MigrateAsync();

        var users = await database.Users.AsNoTracking().ToDictionaryAsync(user => user.Id);
        users.Should().HaveCount(3);
        users[adminId].Should().BeEquivalentTo(admin with { Username = "admin" });
        users[demoId].Should().BeEquivalentTo(demo with { Username = "user" });
        users[unrelatedId].Should().BeEquivalentTo(unrelated with { Username = $"account-{unrelated.AccountId}" });

        var session = await database.UserSessions.AsNoTracking().SingleAsync();
        session.Id.Should().Be(sessionId);
        session.UserId.Should().Be(unrelated.Id);
        session.CreatedAt.Should().Be(FixtureTimestamp);
        session.LastSeenAt.Should().Be(FixtureTimestamp);
        session.ExpiresAt.Should().Be(sessionExpiry);
        session.RevokedAt.Should().BeNull();
    }

    private static async Task<LegacyUser> InsertLegacyUserAsync(
        ApplicationDatabaseContext database, Guid id, string displayName, string email, UserRole role)
    {
        await database.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO app.users (id, display_name, email, password_hash, role, created_at, updated_at, row_version)
            VALUES ({id}, {displayName}, {email}, {FixtureHash}, {role.ToString()}, {FixtureTimestamp}, {FixtureTimestamp}, 3)
            """);
        var accountId = await database.Database.SqlQuery<long>(
            $"""SELECT account_id AS "Value" FROM app.users WHERE id = {id}""").SingleAsync();

        return new LegacyUser(id, accountId, string.Empty, displayName, email, FixtureHash, role,
            FixtureTimestamp, FixtureTimestamp, 3);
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
        Username = alias,
        DisplayName = alias,
        Email = $"{alias}@example.test",
        PasswordHash = FixtureHash,
        Role = UserRole.User,
        CreatedAt = FixtureTimestamp,
        UpdatedAt = FixtureTimestamp,
    };

    private sealed record LegacyUser(Guid Id, long AccountId, string Username, string DisplayName, string Email,
        string PasswordHash, UserRole Role, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, long RowVersion);
}
