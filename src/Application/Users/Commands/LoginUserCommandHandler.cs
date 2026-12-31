using EnglishSprint.Application.Abstractions.Auth;
using EnglishSprint.Application.Abstractions.Messaging;
using EnglishSprint.Application.Abstractions.Persistence;
using EnglishSprint.Application.Common;
using EnglishSprint.Application.Users;
using EnglishSprint.Domain.Users;

namespace EnglishSprint.Application.Users.Commands;

public sealed class LoginUserCommandHandler(
    IUserRepository userRepository,
    ISessionStore sessionStore,
    IPasswordHasher passwordHasher,
    IPendingSessionCacheCollector pendingSessionCacheCollector)
    : CommandHandler<LoginUserCommand, LoginUserResult>
{
    public override async Task<Result<LoginUserResult>> Handle(
        LoginUserCommand command,
        CancellationToken cancellationToken)
    {
        var username = Username.Create(command.Username);
        var password = Password.ForCredentialVerification(command.Password);

        var user = await userRepository.GetByUsernameAsync(username.Value, cancellationToken);
        if (user is null || !passwordHasher.Verify(password, user.PasswordHash))
        {
            return LoginErrors.InvalidCredentials;
        }

        var session = await sessionStore.CreateSessionAsync(user.Id, cancellationToken);
        pendingSessionCacheCollector.Enqueue(
            new PendingSessionCacheEntry(
                session.SessionId,
                user.Id.Value,
                session.ExpiresAt));

        return new LoginUserResult(
            user.Id.Value,
            user.DisplayName.Value,
            user.Email.DisplayValue,
            user.Role.ToString(),
            session.SessionId,
            session.ExpiresAt);
    }
}
