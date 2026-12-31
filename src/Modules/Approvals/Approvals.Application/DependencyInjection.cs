using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Approvals.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApprovalsApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;
        services.AddRequestHandlers(assembly);
        services.AddValidatorsFromAssembly(assembly);
        return services;
    }
}
