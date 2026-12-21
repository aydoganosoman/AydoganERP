using BuildingBlocks.Infrastructure.Outbox;
using Inventory.Application.Abstractions;
using Inventory.Contracts;
using Inventory.Infrastructure.Data;
using Inventory.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInventoryInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<InventoryDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("AppDb")));

        services.AddScoped<IInventoryDbContext>(provider => provider.GetRequiredService<InventoryDbContext>());
        services.AddModuleInbox<InventoryDbContext>();

        services.AddScoped<IProductSalesTerms, ProductSalesTerms>();
        services.AddScoped<IBarcodeSequences, BarcodeSequences>();

        return services;
    }
}
