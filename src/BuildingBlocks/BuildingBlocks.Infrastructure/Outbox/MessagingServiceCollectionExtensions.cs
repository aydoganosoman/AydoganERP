using BuildingBlocks.Infrastructure.Inbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Infrastructure.Outbox;

public static class MessagingServiceCollectionExtensions
{
    public static IServiceCollection AddMessagingRetention(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<MessagingRetentionOptions>(
            configuration.GetSection(MessagingRetentionOptions.SectionName));
        return services;
    }

    /// <summary>
    /// Registers a module's outbox publisher, retention cleanup job, and admin dead-letter source as one unit.
    /// </summary>
    public static IServiceCollection AddModuleOutbox<TContext>(
        this IServiceCollection services,
        string sourceName)
        where TContext : DbContext, IOutboxDbContext
    {
        services.AddHostedService<OutboxProcessor<TContext>>();
        services.AddHostedService<OutboxCleanupService<TContext>>();
        services.AddScoped<IOutboxSource>(provider =>
            new OutboxSource<TContext>(sourceName, provider.GetRequiredService<TContext>()));
        return services;
    }

    /// <summary>
    /// Registers a module's inbox retention cleanup job.
    /// </summary>
    public static IServiceCollection AddModuleInbox<TContext>(this IServiceCollection services)
        where TContext : DbContext, IInboxDbContext
    {
        services.AddHostedService<InboxCleanupService<TContext>>();
        return services;
    }
}
