using BuildingBlocks.Infrastructure.Storage;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;

namespace AydoganERP.WebAPI.Observability.HealthChecks;

public sealed class MinioHealthCheck : IHealthCheck
{
    private readonly IMinioClient _client;
    private readonly MinioOptions _options;

    public MinioHealthCheck(IMinioClient client, IOptions<MinioOptions> options)
    {
        _client = client;
        _options = options.Value;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var data = new Dictionary<string, object>
        {
            ["endpoint"] = _options.Endpoint,
            ["bucket"] = _options.BucketName
        };

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(3));

        try
        {
            var exists = await _client.BucketExistsAsync(
                new BucketExistsArgs().WithBucket(_options.BucketName),
                timeoutCts.Token);

            data["bucketExists"] = exists;

            return exists
                ? HealthCheckResult.Healthy("MinIO depolama servisi erişilebilir.", data)
                : HealthCheckResult.Degraded($"MinIO erişilebilir ancak '{_options.BucketName}' bucket bulunamadı.", data: data);
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("MinIO depolama servisi erişilemiyor.", ex, data);
        }
    }
}
