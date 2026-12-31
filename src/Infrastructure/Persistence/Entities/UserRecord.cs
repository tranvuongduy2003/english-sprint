using EnglishSprint.Domain.Users;

namespace EnglishSprint.Infrastructure.Persistence.Entities;

public sealed class UserRecord
{
    // Baseline migration debt: shipped auth identity uses a GUID key.
    public Guid Id { get; set; }

    public long AccountId { get; private set; }

    public required string Username { get; set; }

    public required string DisplayName { get; set; }

    public required string Email { get; set; }

    public required string PasswordHash { get; set; }

    public UserRole Role { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public long RowVersion { get; set; }

    public ICollection<UserSessionRecord> Sessions { get; set; } = [];
}
