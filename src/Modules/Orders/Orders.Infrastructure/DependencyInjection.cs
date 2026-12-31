using BuildingBlocks.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Orders.Application.Abstractions;
using Orders.Contracts;
using Orders.Infrastructure.Data;
using Orders.Infrastructure.Services;

namespace Orders.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddOrdersInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<OrdersDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("AppDb")));

        services.AddScoped<IOrdersDbContext>(provider => provider.GetRequiredService<OrdersDbContext>());
        services.AddScoped<IOrderLinkReader, OrderLinkReader>();
        services.AddModuleOutbox<OrdersDbContext>("orders");
        services.AddModuleInbox<OrdersDbContext>();

        return services;
    }
}
