using EnglishSprint.Application.Abstractions.Messaging;

namespace EnglishSprint.Application.Users.Commands;

public sealed record UpdateProfileCommand(
    string? DisplayName,
    string? Email) : ICommand<UpdateProfileResult>;

public sealed record UpdateProfileResult(
    Guid UserId,
    string DisplayName,
    string Email);
