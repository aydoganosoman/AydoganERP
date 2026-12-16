using EInvoice.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EInvoice.Integrators.MySoft;

public static class DependencyInjection
{
    public static IServiceCollection AddMySoftIntegrator(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<MySoftOptions>(configuration.GetSection(MySoftOptions.Section));
        services.AddHttpClient(MySoftIntegrator.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(60));
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IEInvoiceIntegrator, MySoftIntegrator>();
        return services;
    }
}
