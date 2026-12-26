using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Infrastructure.Inbox;
using BuildingBlocks.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TenantManagement.Application.Abstractions;
using TenantManagement.Contracts;
using TenantManagement.Infrastructure.Data;
using TenantManagement.Infrastructure.Services;

namespace TenantManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddTenantManagementInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<MasterDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("MasterDb")));

        services.AddScoped<ITenantManagementDbContext>(provider => provider.GetRequiredService<MasterDbContext>());
        services.AddScoped<IDefaultOutboxDbContext>(provider => provider.GetRequiredService<MasterDbContext>());
        services.AddScoped<IDefaultInboxDbContext>(provider => provider.GetRequiredService<MasterDbContext>());

        services.AddModuleOutbox<MasterDbContext>("master");
        services.AddModuleInbox<MasterDbContext>();

        services.AddScoped<ITenantProvisioningService, TenantProvisioningService>();
        services.AddScoped<ITenantDirectory, TenantDirectory>();
        services.AddScoped<IBranchDirectory, BranchDirectory>();
        services.AddScoped<ITenantStorageQuotaProvider, TenantDirectory>();
        services.AddScoped<ITenantFeatureChecker, TenantDirectory>();
        services.AddScoped<IEInvoiceCredentialStore, EInvoiceCredentialStore>();
        services.AddScoped<MinioExistingTenantBackfill>();
        services.AddHostedService<TenantLicenseLifecycleWorker>();

        return services;
    }
}
