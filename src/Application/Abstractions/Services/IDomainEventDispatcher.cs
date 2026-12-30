using EnglishSprint.Domain.Abstractions;

namespace EnglishSprint.Application.Abstractions.Services;

public interface IDomainEventDispatcher
{
    Task DispatchAsync(IReadOnlyCollection<IDomainEvent> domainEvents, CancellationToken cancellationToken = default);
}
