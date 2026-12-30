using EnglishSprint.Application.Abstractions.Messaging;

namespace EnglishSprint.Application.Users.Commands;

public sealed record LogoutUserCommand(Guid SessionId, Guid UserId) : ICommand;
