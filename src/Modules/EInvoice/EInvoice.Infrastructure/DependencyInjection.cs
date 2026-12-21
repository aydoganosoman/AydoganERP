using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.InvoiceInbox.Services;
using EInvoice.Application.Features.Submissions.Services;
using EInvoice.Infrastructure.Data;
using EInvoice.Infrastructure.Services;
using Finance.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EInvoice.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers EInvoice infrastructure services. Integrators register themselves separately.</summary>
    public static IServiceCollection AddEInvoiceInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<EInvoiceDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("AppDb")));
        services.AddScoped<IEInvoiceDbContext>(provider => provider.GetRequiredService<EInvoiceDbContext>());

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IntegratorRegistry>();
        services.AddScoped<SubmissionProcessor>();
        services.AddScoped<DespatchAnswerService>();
        services.AddScoped<IEDocumentStates, EDocumentStates>();
        services.AddScoped<TenantManagement.Contracts.ITenantEInvoiceUsageReader, TenantEInvoiceUsageReader>();

        services.Configure<SubmissionDispatcherOptions>(configuration.GetSection("EInvoice:Dispatcher"));
        services.AddHostedService<SubmissionDispatcher>();

        services.AddScoped<InboxService>();
        services.Configure<InboxSyncOptions>(configuration.GetSection(InboxSyncOptions.Section));
        services.AddHostedService<InboxSyncWorker>();
        return services;
    }
}
