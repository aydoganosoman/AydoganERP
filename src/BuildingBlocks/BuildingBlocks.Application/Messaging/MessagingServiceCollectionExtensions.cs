using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Application.Messaging;

public static class MessagingServiceCollectionExtensions
{
    /// <summary>Registers the sender and pipeline behaviours; the given order is the execution order.</summary>
    public static IServiceCollection AddRequestPipeline(this IServiceCollection services, params Type[] behaviours)
    {
        services.AddScoped<ISender, Sender>();

        foreach (var behaviour in behaviours)
        {
            services.AddScoped(typeof(IPipelineBehavior<,>), behaviour);
        }

        return services;
    }

    public static IServiceCollection AddRequestHandlers(this IServiceCollection services, Assembly assembly)
    {
        var registrations = assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .SelectMany(type => type.GetInterfaces()
                .Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IRequestHandler<,>))
                .Select(contract => (contract, type)));

        foreach (var (contract, implementation) in registrations)
        {
            services.AddScoped(contract, implementation);
        }

        return services;
    }
}
