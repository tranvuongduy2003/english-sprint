using EnglishSprint.Application.Abstractions.Persistence;
using EnglishSprint.Application.Common;
using EnglishSprint.Application.Users.Commands;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EnglishSprint.Infrastructure.Persistence;

internal sealed class UnitOfWork(ApplicationDatabaseContext databaseContext) : IUnitOfWork
{
    private const string UniqueViolationSqlState = "23505";
    private const string EmailUniqueConstraint = "ux_users_email";

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        databaseContext.SaveChangesAsync(cancellationToken);

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        var transaction = await databaseContext.Database.BeginTransactionAsync(cancellationToken);
        return new UnitOfWorkTransaction(transaction);
    }

    public bool IsConcurrencyConflict(Exception exception) =>
        exception is DbUpdateConcurrencyException;

    public bool TryMapPersistenceException(Exception exception, out Error? error)
    {
        error = null;

        var postgresException = exception as PostgresException ?? exception.InnerException as PostgresException;
        if (postgresException is null)
        {
            return false;
        }

        if (postgresException.SqlState != UniqueViolationSqlState)
        {
            return false;
        }

        error = postgresException.ConstraintName switch
        {
            EmailUniqueConstraint => ProfileErrors.EmailTaken,
            _ => null
        };

        return error is not null;
    }
}
