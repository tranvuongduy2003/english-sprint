namespace EnglishSprint.Application.Abstractions.Persistence;

using EnglishSprint.Application.Common;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

    bool IsConcurrencyConflict(Exception exception);

    bool TryMapPersistenceException(Exception exception, out Error? error);
}
