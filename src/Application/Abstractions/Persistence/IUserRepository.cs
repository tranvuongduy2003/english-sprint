using EnglishSprint.Domain.Users;

namespace EnglishSprint.Application.Abstractions.Persistence;

public interface IUserRepository
{
    Task AddAsync(User user, CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmailExcludingUserIdAsync(string normalizedEmail, UserId excludeUserId, CancellationToken cancellationToken = default);

    Task<User?> GetByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken = default);

    Task<(User User, long Version)?> GetProfileAsync(UserId userId, CancellationToken cancellationToken);

    Task UpdateProfileAsync(User user, long version, CancellationToken cancellationToken);

    Task<User?> GetByIdAsync(UserId userId, CancellationToken cancellationToken = default);
}
