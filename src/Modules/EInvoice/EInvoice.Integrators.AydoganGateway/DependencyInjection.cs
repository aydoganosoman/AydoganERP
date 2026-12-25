using EInvoice.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EInvoice.Integrators.AydoganGateway;

public static class DependencyInjection
{
    public static IServiceCollection AddAydoganGatewayIntegrator(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AydoganGatewayOptions>(configuration.GetSection(AydoganGatewayOptions.Section));
        services.AddHttpClient(AydoganGatewayIntegrator.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(60));
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IEInvoiceIntegrator, AydoganGatewayIntegrator>();
        return services;
    }
}
