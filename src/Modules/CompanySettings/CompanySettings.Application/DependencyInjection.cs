using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CompanySettings.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddCompanySettingsApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;
        services.AddRequestHandlers(assembly);
        services.AddValidatorsFromAssembly(assembly);
        return services;
    }
}
