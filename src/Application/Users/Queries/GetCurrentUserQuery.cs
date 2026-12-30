using EnglishSprint.Application.Abstractions.Messaging;

namespace EnglishSprint.Application.Users.Queries;

public sealed record GetCurrentUserQuery : IQuery<CurrentUserResult>;

public sealed record CurrentUserResult(Guid UserId, string DisplayName, string Email, string Role);
