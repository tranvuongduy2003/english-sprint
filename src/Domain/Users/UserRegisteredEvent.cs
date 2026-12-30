using EnglishSprint.Domain.Abstractions;

namespace EnglishSprint.Domain.Users;

public sealed record UserRegisteredEvent(
    UserId UserId,
    DisplayName DisplayName,
    EmailAddress Email) : DomainEvent;
