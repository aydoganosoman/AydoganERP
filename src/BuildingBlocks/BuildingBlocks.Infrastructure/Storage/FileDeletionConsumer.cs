using BuildingBlocks.Application.Common.Storage;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;
using Minio.Exceptions;

namespace BuildingBlocks.Infrastructure.Storage;

/// <summary>
/// Asynchronously removes objects from MinIO with MassTransit retry resilience.
/// </summary>
public sealed class FileDeletionConsumer : IConsumer<FileDeletionRequestedEvent>
{
    private readonly IMinioClient _client;
    private readonly MinioOptions _options;
    private readonly ILogger<FileDeletionConsumer> _logger;

    public FileDeletionConsumer(
        IMinioClient client,
        IOptions<MinioOptions> options,
        ILogger<FileDeletionConsumer> logger)
    {
        _client = client;
        _options = options.Value;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<FileDeletionRequestedEvent> context)
    {
        var objectKey = context.Message.ObjectKey;
        if (string.IsNullOrWhiteSpace(objectKey))
        {
            return;
        }

        try
        {
            await _client.RemoveObjectAsync(
                new RemoveObjectArgs()
                    .WithBucket(_options.BucketName)
                    .WithObject(objectKey),
                context.CancellationToken);

            _logger.LogInformation(
                "Async deleted object '{ObjectKey}' from bucket '{BucketName}'.",
                objectKey,
                _options.BucketName);
        }
        catch (ObjectNotFoundException)
        {
            // Already removed; idempotent.
        }
        catch (BucketNotFoundException)
        {
            // Nothing to remove.
        }
    }
}
