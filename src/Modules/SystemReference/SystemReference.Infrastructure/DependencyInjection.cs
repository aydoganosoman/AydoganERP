using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SystemReference.Application.Abstractions;
using SystemReference.Contracts;
using SystemReference.Infrastructure.Data;
using SystemReference.Infrastructure.Options;
using SystemReference.Infrastructure.Services;

namespace SystemReference.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSystemReferenceInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<SystemReferenceDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("AppDb")));

        services.Configure<ExchangeRatesOptions>(configuration.GetSection(ExchangeRatesOptions.SectionName));
        services.AddHttpClient("TcmbExchangeRates");

        services.AddScoped<ISystemReferenceDbContext>(provider => provider.GetRequiredService<SystemReferenceDbContext>());
        services.AddScoped<IPlaceDirectory, PlaceDirectory>();
        services.AddScoped<ICountryDirectory, CountryDirectory>();
        services.AddScoped<ITaxCodeDirectory, TaxCodeDirectory>();
        services.AddScoped<IExchangeRateProvider, ExchangeRateProvider>();
        services.AddScoped<ITcmbRateSyncService, TcmbRateSyncService>();
        services.AddHostedService<TcmbRateSyncBackgroundService>();

        return services;
    }
}
