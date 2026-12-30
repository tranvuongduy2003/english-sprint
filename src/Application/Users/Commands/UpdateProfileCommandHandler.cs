using EnglishSprint.Application.Abstractions.Auth;
using EnglishSprint.Application.Abstractions.Messaging;
using EnglishSprint.Application.Abstractions.Persistence;
using EnglishSprint.Application.Abstractions.Services;
using EnglishSprint.Application.Common;
using EnglishSprint.Domain.Exceptions;
using EnglishSprint.Domain.Users;

namespace EnglishSprint.Application.Users.Commands;

public sealed class UpdateProfileCommandHandler(
    ICurrentUserAccessor currentUserAccessor,
    IUserRepository userRepository,
    IPendingDomainEventsCollector pendingDomainEventsCollector)
    : CommandHandler<UpdateProfileCommand, UpdateProfileResult>
{
    public override async Task<Result<UpdateProfileResult>> Handle(
        UpdateProfileCommand command,
        CancellationToken cancellationToken)
    {
        if (currentUserAccessor.UserId is not { } userId)
        {
            return Error.Unauthorized("UNAUTHORIZED", "You must be signed in.");
        }

        if (await userRepository.GetProfileAsync(userId, cancellationToken) is not { } profile)
        {
            return Error.NotFound("USER_NOT_FOUND", "User not found.");
        }

        var (user, version) = profile;
        if (command.Email is not null)
        {
            var email = EmailAddress.Create(command.Email);
            if (email.Value != user.Email.Value)
            {
                if (await userRepository.ExistsByEmailExcludingUserIdAsync(email.Value, userId, cancellationToken))
                {
                    return ProfileErrors.EmailTaken;
                }
            }
        }

        try
        {
            DisplayName? displayName = command.DisplayName is not null
                ? DisplayName.Create(command.DisplayName)
                : null;

            EmailAddress? email = command.Email is not null
                ? EmailAddress.Create(command.Email)
                : null;

            user.UpdateProfile(displayName, email);

            if (user.DomainEvents.Count > 0)
            {
                await userRepository.UpdateProfileAsync(user, version, cancellationToken);
                pendingDomainEventsCollector.AddRange(user.DomainEvents);
            }

            return new UpdateProfileResult(
                user.Id.Value,
                user.DisplayName.Value,
                user.Email.DisplayValue);
        }
        catch (BusinessRuleValidationException exception)
        {
            return Error.Validation(
                exception.Code ?? Error.ValidationFailedCode,
                exception.Message);
        }
    }
}
