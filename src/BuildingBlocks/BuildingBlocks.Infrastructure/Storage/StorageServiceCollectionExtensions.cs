using BuildingBlocks.Application.Common.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Minio;

namespace BuildingBlocks.Infrastructure.Storage;

public static class StorageServiceCollectionExtensions
{
    public static IServiceCollection AddMinioStorage(this IServiceCollection services, IConfiguration configuration)
    {
        var options = new MinioOptions();
        configuration.GetSection(MinioOptions.SectionName).Bind(options);
        options.Validate();

        services.AddSingleton(Options.Create(options));

        services.AddSingleton<IMinioClient>(_ =>
        {
            var builder = new MinioClient()
                .WithEndpoint(options.Endpoint)
                .WithCredentials(options.AccessKey, options.SecretKey);

            if (options.UseSSL)
            {
                builder = builder.WithSSL();
            }

            return builder.Build();
        });

        services.AddSingleton<MinioBucketInitializer>();
        services.AddScoped<IFileStorageService, MinioFileStorageService>();

        return services;
    }
}
