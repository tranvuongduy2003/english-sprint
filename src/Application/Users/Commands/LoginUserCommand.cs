using EnglishSprint.Application.Abstractions.Messaging;

namespace EnglishSprint.Application.Users.Commands;

public sealed record LoginUserCommand(string Username, string Password) : ICommand<LoginUserResult>;

public sealed record LoginUserResult(
    Guid UserId,
    string DisplayName,
    string Email,
    string Role,
    Guid SessionId,
    DateTimeOffset SessionExpiresAt);
