using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Infrastructure.Inbox;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;
using Minio.Exceptions;

namespace BuildingBlocks.Infrastructure.Storage;

/// <summary>
/// Asynchronously removes objects from MinIO with MassTransit retry resilience and inbox deduplication.
/// </summary>
public sealed class FileDeletionConsumer : IConsumer<FileDeletionRequestedEvent>
{
    private readonly IMinioClient _client;
    private readonly MinioOptions _options;
    private readonly IDefaultInboxDbContext _inboxDb;
    private readonly ILogger<FileDeletionConsumer> _logger;

    public FileDeletionConsumer(
        IMinioClient client,
        IOptions<MinioOptions> options,
        IDefaultInboxDbContext inboxDb,
        ILogger<FileDeletionConsumer> logger)
    {
        _client = client;
        _options = options.Value;
        _inboxDb = inboxDb;
        _logger = logger;
    }

    public Task Consume(ConsumeContext<FileDeletionRequestedEvent> context)
    {
        var objectKey = context.Message.ObjectKey;
        if (string.IsNullOrWhiteSpace(objectKey))
        {
            return Task.CompletedTask;
        }

        return _inboxDb.TryExecuteInboxAsync(
            context.MessageId,
            nameof(FileDeletionConsumer),
            async ct =>
            {
                try
                {
                    await _client.RemoveObjectAsync(
                        new RemoveObjectArgs()
                            .WithBucket(_options.BucketName)
                            .WithObject(objectKey),
                        ct);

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
            },
            context.CancellationToken);
    }
}
