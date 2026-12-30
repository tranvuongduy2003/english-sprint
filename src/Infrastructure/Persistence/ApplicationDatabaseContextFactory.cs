using EnglishSprint.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnglishSprint.Infrastructure.Persistence;

internal sealed class ApplicationDatabaseContextFactory(
    IDbContextFactory<ApplicationDatabaseContext> databaseContextFactory)
    : IApplicationDatabaseContextFactory
{
    public async Task<IApplicationDatabaseContext> CreateApplicationDatabaseContextAsync(
        CancellationToken cancellationToken = default) =>
        await databaseContextFactory.CreateDbContextAsync(cancellationToken);
}
