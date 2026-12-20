using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;

namespace BuildingBlocks.Infrastructure.Storage;

public sealed class MinioBucketInitializer
{
    private readonly IMinioClient _client;
    private readonly MinioOptions _options;
    private readonly ILogger<MinioBucketInitializer> _logger;

    public MinioBucketInitializer(
        IMinioClient client,
        IOptions<MinioOptions> options,
        ILogger<MinioBucketInitializer> logger)
    {
        _client = client;
        _options = options.Value;
        _logger = logger;
    }

    public async Task EnsureBucketExistsAsync(CancellationToken cancellationToken = default)
    {
        var bucketName = _options.BucketName;
        var exists = await _client.BucketExistsAsync(
            new BucketExistsArgs().WithBucket(bucketName),
            cancellationToken);

        if (exists)
        {
            _logger.LogInformation("MinIO bucket '{BucketName}' already exists.", bucketName);
            return;
        }

        await _client.MakeBucketAsync(
            new MakeBucketArgs().WithBucket(bucketName),
            cancellationToken);

        _logger.LogInformation("MinIO bucket '{BucketName}' created (private).", bucketName);
    }
}
