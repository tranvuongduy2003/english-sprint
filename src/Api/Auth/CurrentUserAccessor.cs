using System.Security.Claims;
using EnglishSprint.Application.Abstractions.Auth;
using EnglishSprint.Domain.Users;

namespace EnglishSprint.Api.Auth;

internal sealed class CurrentUserAccessor(IHttpContextAccessor httpContextAccessor) : ICurrentUserAccessor
{
    public UserId? UserId
    {
        get
        {
            var userIdValue = httpContextAccessor.HttpContext?.User
                .FindFirstValue(SessionAuthenticationDefaults.UserIdClaimType);

            return Guid.TryParse(userIdValue, out var parsedUserId)
                ? Domain.Users.UserId.From(parsedUserId)
                : null;
        }
    }

    public bool IsAuthenticated => UserId is not null;
}
