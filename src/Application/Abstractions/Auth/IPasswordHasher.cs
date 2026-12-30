using EnglishSprint.Domain.Users;

namespace EnglishSprint.Application.Abstractions.Auth;

public interface IPasswordHasher
{
    PasswordHash Hash(Password password);

    bool Verify(Password password, PasswordHash storedHash);
}
