using EnglishSprint.Application.Abstractions.Persistence;
using EnglishSprint.Domain.Users;
using EnglishSprint.Infrastructure.Persistence.Mapping;
using Microsoft.EntityFrameworkCore;

namespace EnglishSprint.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(ApplicationDatabaseContext databaseContext) : IUserRepository
{
    public async Task AddAsync(User user, CancellationToken cancellationToken = default) =>
        await databaseContext.Users.AddAsync(UserPersistenceMapper.ToUserRecord(user), cancellationToken);

    public Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        databaseContext.Users.AsNoTracking().AnyAsync(user => user.Email == normalizedEmail, cancellationToken);

    public Task<bool> ExistsByEmailExcludingUserIdAsync(string normalizedEmail, UserId excludeUserId, CancellationToken cancellationToken = default) =>
        databaseContext.Users.AsNoTracking().AnyAsync(user => user.Email == normalizedEmail && user.Id != excludeUserId.Value, cancellationToken);

    public async Task<User?> GetByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken = default)
    {
        var record = await databaseContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(user => user.Username == normalizedUsername, cancellationToken);

        return record is null ? null : UserPersistenceMapper.ToUser(record);
    }

    public async Task<User?> GetByIdAsync(UserId userId, CancellationToken cancellationToken = default)
    {
        var record = await databaseContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(user => user.Id == userId.Value, cancellationToken);

        return record is null ? null : UserPersistenceMapper.ToUser(record);
    }

    public async Task<(User User, long Version)?> GetProfileAsync(UserId userId, CancellationToken cancellationToken)
    {
        var record = await databaseContext.Users.SingleOrDefaultAsync(user => user.Id == userId.Value, cancellationToken);
        return record is null ? null : (UserPersistenceMapper.ToUser(record), record.RowVersion);
    }

    public async Task UpdateProfileAsync(User user, long version, CancellationToken cancellationToken)
    {
        var updated = await databaseContext.Users
            .Where(record => record.Id == user.Id.Value && record.RowVersion == version)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(record => record.DisplayName, user.DisplayName.Value)
                .SetProperty(record => record.Email, user.Email.Value)
                .SetProperty(record => record.UpdatedAt, user.UpdatedAt)
                .SetProperty(record => record.RowVersion, record => record.RowVersion + 1), cancellationToken);

        if (updated == 0)
        {
            throw new DbUpdateConcurrencyException("The profile was modified by another request.");
        }
    }
}
