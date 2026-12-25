using BuildingBlocks.Infrastructure.Outbox;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AydoganERP.WebAPI.Observability.HealthChecks;

public sealed class OutboxHealthCheck : IHealthCheck
{
    private readonly IEnumerable<IOutboxSource> _sources;

    public OutboxHealthCheck(IEnumerable<IOutboxSource> sources)
    {
        _sources = sources;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var data = new Dictionary<string, object>();
        long totalPending = 0;
        long totalFailed = 0;

        try
        {
            foreach (var source in _sources)
            {
                var summary = await source.GetSummaryAsync(cancellationToken);
                totalPending += summary.PendingCount;
                totalFailed += summary.FailedCount;
                data[$"{summary.Source}.pending"] = summary.PendingCount;
                data[$"{summary.Source}.failed"] = summary.FailedCount;
            }

            data["totalPending"] = totalPending;
            data["totalFailed"] = totalFailed;

            return totalFailed > 0
                ? HealthCheckResult.Degraded($"Outbox içinde {totalFailed} başarısız (dead-letter) mesaj var.", data: data)
                : HealthCheckResult.Healthy("Outbox kuyrukları sağlıklı.", data);
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Outbox durumu okunamadı.", ex, data);
        }
    }
}
