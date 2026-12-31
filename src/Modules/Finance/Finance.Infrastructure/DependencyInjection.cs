using BuildingBlocks.Infrastructure.Inbox;
using BuildingBlocks.Infrastructure.Outbox;
using Finance.Application.Abstractions;
using Finance.Contracts;
using Finance.Infrastructure.Data;
using Finance.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Finance.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFinanceInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<FinanceDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("AppDb")));

        services.AddScoped<IFinanceDbContext>(provider => provider.GetRequiredService<FinanceDbContext>());
        services.AddModuleOutbox<FinanceDbContext>("finance");
        services.AddModuleInbox<FinanceDbContext>();

        services.AddScoped<IInvoiceDocumentReader, InvoiceDocumentReader>();
        services.AddScoped<IPurchaseInvoiceImporter, PurchaseInvoiceImporter>();
        services.AddScoped<IDespatchDocumentReader, DespatchDocumentReader>();
        services.AddScoped<IOrderDocumentConverter, OrderDocumentConverter>();
        services.AddScoped<IDocumentPartyDirectory, DocumentPartyDirectory>();
        services.AddScoped<IFinanceDashboardReader, FinanceDashboardReader>();

        return services;
    }
}
