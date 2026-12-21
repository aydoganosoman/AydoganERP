using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Outbox;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;
using Minio.Exceptions;

namespace BuildingBlocks.Infrastructure.Storage;

public sealed class MinioFileStorageService : IFileStorageService
{
    private readonly IMinioClient _client;
    private readonly ITenantContext _tenantContext;
    private readonly MinioOptions _options;
    private readonly ILogger<MinioFileStorageService> _logger;
    private readonly IDefaultOutboxDbContext? _outboxDb;
    private readonly ITenantStorageQuotaProvider? _quotaProvider;

    public MinioFileStorageService(
        IMinioClient client,
        ITenantContext tenantContext,
        IOptions<MinioOptions> options,
        ILogger<MinioFileStorageService> logger,
        IDefaultOutboxDbContext? outboxDb = null,
        ITenantStorageQuotaProvider? quotaProvider = null)
    {
        _client = client;
        _tenantContext = tenantContext;
        _options = options.Value;
        _logger = logger;
        _outboxDb = outboxDb;
        _quotaProvider = quotaProvider;
    }

    public async Task<StoredFileResult> UploadAsync(FileUploadRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Content);

        if (request.Length <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "File length must be greater than zero.");
        }

        if (request.Length > _options.MaxFileSizeBytes)
        {
            throw new InvalidOperationException(
                $"File size ({request.Length} bytes) exceeds maximum allowed limit ({_options.MaxFileSizeBytes} bytes).");
        }

        var tenantId = RequireTenantId();
        var companyId = StoragePathBuilder.IsCompanyScoped(request.Area)
            ? RequireCompanyId()
            : _tenantContext.CompanyId;

        if (_quotaProvider is not null)
        {
            var quotaMb = await _quotaProvider.GetStorageQuotaMbAsync(tenantId, cancellationToken);
            if (quotaMb.HasValue)
            {
                var limitBytes = quotaMb.Value * 1024L * 1024L;
                var usedBytes = await GetTenantUsageBytesAsync(tenantId, cancellationToken);
                if (usedBytes + request.Length > limitBytes)
                {
                    throw new ValidationException([new ValidationFailure("File",
                        $"Kiracının depolama kotası ({quotaMb.Value} MB) aşıldı. Yeni dosya yüklemek için alan açın veya kotayı artırın.")]);
                }
            }
        }

        var extension = Path.GetExtension(request.FileName);
        var objectKey = StoragePathBuilder.BuildObjectKey(
            tenantId,
            companyId,
            request.Area,
            request.SubPath,
            extension);

        var contentType = string.IsNullOrWhiteSpace(request.ContentType)
            ? "application/octet-stream"
            : request.ContentType;

        var response = await _client.PutObjectAsync(
            new PutObjectArgs()
                .WithBucket(_options.BucketName)
                .WithObject(objectKey)
                .WithStreamData(request.Content)
                .WithObjectSize(request.Length)
                .WithContentType(contentType),
            cancellationToken);

        _logger.LogInformation(
            "Uploaded object '{ObjectKey}' ({SizeBytes} bytes) to bucket '{BucketName}'.",
            objectKey,
            request.Length,
            _options.BucketName);

        return new StoredFileResult(
            ObjectKey: objectKey,
            OriginalFileName: Path.GetFileName(request.FileName),
            ContentType: contentType,
            SizeBytes: request.Length,
            ETag: response.Etag);
    }

    public async Task<FileDownloadResult?> DownloadAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        EnsureCurrentTenantOwnership(objectKey);

        try
        {
            var stat = await _client.StatObjectAsync(
                new StatObjectArgs()
                    .WithBucket(_options.BucketName)
                    .WithObject(objectKey),
                cancellationToken);

            var buffer = new MemoryStream(stat.Size > 0 && stat.Size <= int.MaxValue ? (int)stat.Size : 0);

            await _client.GetObjectAsync(
                new GetObjectArgs()
                    .WithBucket(_options.BucketName)
                    .WithObject(objectKey)
                    .WithCallbackStream(async (stream, ct) => await stream.CopyToAsync(buffer, ct)),
                cancellationToken);

            buffer.Position = 0;

            DateTimeOffset? lastModified = stat.LastModified == default
                ? null
                : stat.LastModified.Kind == DateTimeKind.Unspecified
                    ? new DateTimeOffset(stat.LastModified, TimeSpan.Zero)
                    : new DateTimeOffset(stat.LastModified.ToUniversalTime());

            return new FileDownloadResult(
                content: buffer,
                contentType: string.IsNullOrWhiteSpace(stat.ContentType) ? "application/octet-stream" : stat.ContentType,
                sizeBytes: stat.Size,
                eTag: stat.ETag,
                lastModified: lastModified);
        }
        catch (ObjectNotFoundException)
        {
            return null;
        }
        catch (BucketNotFoundException)
        {
            return null;
        }
    }

    public async Task<bool> ExistsAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        EnsureCurrentTenantOwnership(objectKey);

        try
        {
            await _client.StatObjectAsync(
                new StatObjectArgs()
                    .WithBucket(_options.BucketName)
                    .WithObject(objectKey),
                cancellationToken);
            return true;
        }
        catch (ObjectNotFoundException)
        {
            return false;
        }
        catch (BucketNotFoundException)
        {
            return false;
        }
    }

    public async Task DeleteAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        EnsureCurrentTenantOwnership(objectKey);

        await _client.RemoveObjectAsync(
            new RemoveObjectArgs()
                .WithBucket(_options.BucketName)
                .WithObject(objectKey),
            cancellationToken);

        _logger.LogInformation(
            "Deleted object '{ObjectKey}' from bucket '{BucketName}'.",
            objectKey,
            _options.BucketName);
    }

    public async Task ScheduleDeleteAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        EnsureCurrentTenantOwnership(objectKey);

        if (_outboxDb is null)
        {
            _logger.LogWarning(
                "IDefaultOutboxDbContext is unavailable; could not enqueue async deletion for '{ObjectKey}'.",
                objectKey);
            return;
        }

        _outboxDb.OutboxMessages.Add(OutboxMessage.Create(new FileDeletionRequestedEvent(objectKey)));
        await _outboxDb.SaveChangesAsync(cancellationToken);
        _logger.LogWarning(
            "Enqueued outbox deletion for object '{ObjectKey}' in bucket '{BucketName}'.",
            objectKey,
            _options.BucketName);
    }

    public async Task EnsureCompanyFoldersAsync(Guid tenantId, Guid companyId, CancellationToken cancellationToken = default)
    {
        var markerKeys = StoragePathBuilder.BuildFolderMarkerKeys(tenantId, companyId);

        foreach (var markerKey in markerKeys)
        {
            using var emptyStream = new MemoryStream(Array.Empty<byte>());
            await _client.PutObjectAsync(
                new PutObjectArgs()
                    .WithBucket(_options.BucketName)
                    .WithObject(markerKey)
                    .WithStreamData(emptyStream)
                    .WithObjectSize(0)
                    .WithContentType("application/octet-stream"),
                cancellationToken);
        }

        _logger.LogInformation(
            "Ensured MinIO folder markers for tenant '{TenantId}', company '{CompanyId}' in bucket '{BucketName}'.",
            tenantId,
            companyId,
            _options.BucketName);
    }

    public async Task<long> GetTenantUsageBytesAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var prefix = $"tenants/{tenantId:D}/";
        long totalBytes = 0;

        try
        {
            var args = new ListObjectsArgs()
                .WithBucket(_options.BucketName)
                .WithPrefix(prefix)
                .WithRecursive(true);

            await foreach (var item in _client.ListObjectsEnumAsync(args, cancellationToken))
            {
                if (!item.IsDir)
                {
                    totalBytes += (long)item.Size;
                }
            }
        }
        catch (BucketNotFoundException)
        {
            return 0;
        }

        return totalBytes;
    }

    private void EnsureCurrentTenantOwnership(string objectKey)
    {
        var tenantId = RequireTenantId();
        StoragePathBuilder.EnsureOwnership(objectKey, tenantId, _tenantContext.CompanyId);
    }

    private Guid RequireTenantId() =>
        _tenantContext.TenantId is { } tenantId && tenantId != Guid.Empty
            ? tenantId
            : throw new InvalidOperationException("Active TenantId is required for storage operations.");

    private Guid RequireCompanyId() =>
        _tenantContext.CompanyId is { } companyId && companyId != Guid.Empty
            ? companyId
            : throw new InvalidOperationException("Active CompanyId is required for company-scoped storage operations.");
}
