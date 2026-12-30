using EnglishSprint.Application.Abstractions.Auth;
using EnglishSprint.Application.Abstractions.Messaging;
using EnglishSprint.Application.Abstractions.Persistence;
using EnglishSprint.Application.Common;

namespace EnglishSprint.Application.Users.Queries;

public sealed class GetCurrentUserQueryHandler(
    ICurrentUserAccessor currentUserAccessor,
    IUserRepository userRepository)
    : QueryHandler<GetCurrentUserQuery, CurrentUserResult>
{
    public override async Task<Result<CurrentUserResult>> Handle(
        GetCurrentUserQuery query,
        CancellationToken cancellationToken)
    {
        if (currentUserAccessor.UserId is null)
        {
            return Error.Unauthorized("UNAUTHORIZED", "Authentication is required.");
        }

        var user = await userRepository.GetByIdAsync(currentUserAccessor.UserId.Value, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("USER_NOT_FOUND", "User was not found.");
        }

        return new CurrentUserResult(
            user.Id.Value,
            user.DisplayName.Value,
            user.Email.DisplayValue,
            user.Role.ToString());
    }
}
