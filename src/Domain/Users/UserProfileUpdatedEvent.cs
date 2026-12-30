using EnglishSprint.Domain.Abstractions;

namespace EnglishSprint.Domain.Users;

public sealed record UserProfileUpdatedEvent(
    UserId UserId,
    DisplayName? DisplayName,
    EmailAddress? Email) : DomainEvent;
