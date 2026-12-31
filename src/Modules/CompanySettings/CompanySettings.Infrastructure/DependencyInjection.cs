using BuildingBlocks.Infrastructure.Outbox;
using CompanySettings.Application.Abstractions;
using CompanySettings.Contracts;
using CompanySettings.Infrastructure.Data;
using CompanySettings.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CompanySettings.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCompanySettingsInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<CompanySettingsDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("AppDb")));

        services.AddScoped<ICompanySettingsDbContext>(provider => provider.GetRequiredService<CompanySettingsDbContext>());
        services.AddScoped<IDocumentNumberAllocator, DocumentNumberAllocator>();
        services.AddScoped<IStockSettings, StockSettings>();
        services.AddScoped<IBarcodeSettings, BarcodeSettings>();
        services.AddScoped<ICompanyBankAccountReader, CompanyBankAccountReader>();
        services.AddScoped<ICodeCounterService, CodeCounterService>();
        services.AddScoped<ICompanyVatRateBroadcaster, CompanyVatRateBroadcaster>();
        services.AddScoped<IReportTemplateSeeder, ReportTemplateSeeder>();
        services.AddScoped<IReportTemplateBroadcaster, ReportTemplateBroadcaster>();
        services.AddModuleInbox<CompanySettingsDbContext>();

        return services;
    }
}
