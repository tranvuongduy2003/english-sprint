using EnglishSprint.Domain.Users;

namespace EnglishSprint.Application.Abstractions.Auth;

public interface ICurrentUserAccessor
{
    UserId? UserId { get; }

    bool IsAuthenticated { get; }
}
