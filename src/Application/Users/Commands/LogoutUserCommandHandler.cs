using EnglishSprint.Application.Abstractions.Auth;
using EnglishSprint.Application.Abstractions.Messaging;
using EnglishSprint.Application.Common;
using Microsoft.Extensions.Logging;

namespace EnglishSprint.Application.Users.Commands;

public sealed class LogoutUserCommandHandler(
    ISessionStore sessionStore,
    ILogger<LogoutUserCommandHandler> logger)
    : CommandHandler<LogoutUserCommand>
{
    public override async Task<Result> Handle(
        LogoutUserCommand command,
        CancellationToken cancellationToken)
    {
        await sessionStore.RevokeSessionAsync(
            command.SessionId,
            command.UserId,
            cancellationToken);

        logger.LogInformation(
            "UserLoggedOut {UserId} {SessionId}",
            command.UserId,
            command.SessionId);

        return Result.Success();
    }
}
