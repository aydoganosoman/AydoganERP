using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Application.Common.Email;

public static class EmailTemplateServiceCollectionExtensions
{
    /// <summary>Registers embedded HTML email templates owned by a module.</summary>
    public static IServiceCollection AddEmailTemplates(
        this IServiceCollection services,
        Assembly assembly,
        string resourcePrefix)
    {
        services.AddSingleton(new EmailTemplateSource(assembly, resourcePrefix));
        return services;
    }
}
