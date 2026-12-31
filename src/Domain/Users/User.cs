using EnglishSprint.Domain.Abstractions;

namespace EnglishSprint.Domain.Users;

public sealed class User : AggregateRoot<UserId>
{
    private User()
    {
    }

    public Username Username { get; private set; } = null!;

    public DisplayName DisplayName { get; private set; } = null!;

    public EmailAddress Email { get; private set; } = null!;

    public PasswordHash PasswordHash { get; private set; } = null!;

    public UserRole Role { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static User Register(
        Username username,
        DisplayName displayName,
        EmailAddress email,
        PasswordHash passwordHash,
        UserRole role,
        DateTimeOffset createdAt)
    {
        var userId = UserId.New();
        var user = new User
        {
            Id = userId,
            Username = username,
            DisplayName = displayName,
            Email = email,
            PasswordHash = passwordHash,
            Role = role,
            CreatedAt = createdAt,
            UpdatedAt = createdAt,
        };

        user.Raise(new UserRegisteredEvent(userId, displayName, email));

        return user;
    }

    public void UpdateProfile(DisplayName? displayName, EmailAddress? email)
    {
        var changed = false;

        if (displayName is not null && displayName.Value != DisplayName.Value)
        {
            DisplayName = displayName;
            changed = true;
        }

        if (email is not null && email.Value != Email.Value)
        {
            Email = email;
            changed = true;
        }

        if (!changed)
        {
            return;
        }

        UpdatedAt = DateTimeOffset.UtcNow;
        Raise(new UserProfileUpdatedEvent(Id, displayName, email));
    }

    public static User FromPersistence(
        UserId id,
        Username username,
        DisplayName displayName,
        EmailAddress email,
        PasswordHash passwordHash,
        UserRole role,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt) =>
        new()
        {
            Id = id,
            Username = username,
            DisplayName = displayName,
            Email = email,
            PasswordHash = passwordHash,
            Role = role,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt,
        };
}
