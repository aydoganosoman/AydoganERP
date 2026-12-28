using BuildingBlocks.Application.Common.Email;
using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TenantManagement.Application.Features.Tenants.Common;

namespace TenantManagement.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddTenantManagementApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;
        services.AddRequestHandlers(assembly);
        services.AddValidatorsFromAssembly(assembly);
        services.AddEmailTemplates(assembly, "TenantManagement.Application.Templates");
        services.AddScoped<ITenantWelcomeEmailBuilder, TenantWelcomeEmailBuilder>();
        return services;
    }
}
