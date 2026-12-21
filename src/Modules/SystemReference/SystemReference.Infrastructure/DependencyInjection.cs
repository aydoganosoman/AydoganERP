using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SystemReference.Application.Abstractions;
using SystemReference.Contracts;
using SystemReference.Infrastructure.Data;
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

        services.AddScoped<ISystemReferenceDbContext>(provider => provider.GetRequiredService<SystemReferenceDbContext>());
        services.AddScoped<IPlaceDirectory, PlaceDirectory>();
        services.AddScoped<ITaxCodeDirectory, TaxCodeDirectory>();

        return services;
    }
}
