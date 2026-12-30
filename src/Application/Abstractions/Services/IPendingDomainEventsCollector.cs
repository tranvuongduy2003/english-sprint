using EnglishSprint.Domain.Abstractions;

namespace EnglishSprint.Application.Abstractions.Services;

public interface IPendingDomainEventsCollector
{
    void AddRange(IEnumerable<IDomainEvent> domainEvents);

    IReadOnlyCollection<IDomainEvent> Drain();
}
