using System.Threading.Channels;
using EnglishSprint.Application.Abstractions.Auth;
using EnglishSprint.Application.Abstractions.Cache;
using EnglishSprint.Application.Abstractions.IntegrationEvents;
using EnglishSprint.Application.Abstractions.Persistence;
using EnglishSprint.Infrastructure.Auth;
using EnglishSprint.Infrastructure.Cache;
using EnglishSprint.Infrastructure.IntegrationEvents;
using EnglishSprint.Infrastructure.Persistence;
using EnglishSprint.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSprint.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services)
    {
        static void ConfigureApplicationDatabaseContext(IServiceProvider provider, DbContextOptionsBuilder contextOptions)
        {
            var postgresConnectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString("App");
            contextOptions.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);

            if (!string.IsNullOrWhiteSpace(postgresConnectionString))
            {
                contextOptions.UseNpgsql(
                    postgresConnectionString,
                    npgsql => npgsql.MigrationsHistoryTable(
                        "__ef_migrations_history",
                        ApplicationDatabaseContext.SchemaName));
            }
        }

        services.AddDbContext<ApplicationDatabaseContext>(ConfigureApplicationDatabaseContext);
        services.AddDbContextFactory<ApplicationDatabaseContext>(
            ConfigureApplicationDatabaseContext,
            ServiceLifetime.Scoped);

        services.AddSingleton<ICacheService, MemoryCacheService>();

        services.AddScoped<IApplicationDatabaseContext>(serviceProvider =>
            serviceProvider.GetRequiredService<ApplicationDatabaseContext>());
        services.AddScoped<IApplicationDatabaseContextFactory, ApplicationDatabaseContextFactory>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ISessionStore, SessionStore>();
        services.AddScoped<IPasswordHasher, IdentityPasswordHasher>();

        services.AddSingleton(_ => Channel.CreateUnbounded<QueuedIntegrationEvent>(
            new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false
            }));
        services.AddSingleton<IIntegrationEventPublisher, ChannelIntegrationEventPublisher>();
        services.AddHostedService<ChannelIntegrationEventConsumerService>();
        return services;
    }
}
