using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Identity.Application.Common;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;
        services.AddRequestHandlers(assembly);
        services.AddValidatorsFromAssembly(assembly);
        services.AddScoped<AccessGuard>();
        services.AddScoped<TenantTokenIssuer>();
        return services;
    }
}
