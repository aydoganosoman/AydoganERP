using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Application.Abstractions;
using Shared.Contracts;
using Shared.Infrastructure.Data;
using Shared.Infrastructure.Services;

namespace Shared.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSharedInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<SharedDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("AppDb")));

        services.AddScoped<ISharedDbContext>(provider => provider.GetRequiredService<SharedDbContext>());
        services.AddScoped<IClassificationDirectory, ClassificationDirectory>();

        return services;
    }
}
