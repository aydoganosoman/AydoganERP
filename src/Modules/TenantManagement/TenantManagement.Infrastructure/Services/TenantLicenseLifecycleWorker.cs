using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TenantManagement.Domain.Entities;
using TenantManagement.Infrastructure.Data;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Infrastructure.Services;

/// <summary>
/// Periodically synchronizes stored tenant license statuses when a trial/license enters GracePeriod or Expired,
/// recording immutable audit events in <c>master.tenant_license_events</c>.
/// </summary>
public sealed class TenantLicenseLifecycleWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TenantLicenseLifecycleWorker> _logger;

    public TenantLicenseLifecycleWorker(IServiceScopeFactory scopeFactory, ILogger<TenantLicenseLifecycleWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Delay first sweep slightly so startup migrations finish first.
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SweepOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during tenant license lifecycle sweep.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    public async Task<int> SweepOnceAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MasterDbContext>();

        var now = DateTime.UtcNow;
        var candidates = await db.Tenants
            .Where(t => t.IsActive && (t.LicenseStatus == LicenseStatus.Active
                || t.LicenseStatus == LicenseStatus.Trial
                || t.LicenseStatus == LicenseStatus.GracePeriod))
            .ToListAsync(cancellationToken);

        var transitioned = 0;
        foreach (var tenant in candidates)
        {
            var effective = tenant.GetEffectiveLicenseStatus(now);
            if (effective != tenant.LicenseStatus)
            {
                var previous = tenant.LicenseStatus;
                tenant.UpdateLicense(effective, tenant.LicenseStartsAt, tenant.LicenseEndsAt, tenant.TrialEndsAt, tenant.GracePeriodDays);
                db.TenantLicenseEvents.Add(TenantLicenseEvent.Create(
                    tenant.Id,
                    "StatusAutoTransitioned",
                    $"Lisans durumu otomatik olarak {previous} → {effective} oldu.",
                    oldValue: previous.ToString(),
                    newValue: effective.ToString(),
                    note: "Otomatik süre kontrolü",
                    performedByUserId: null));
                transitioned++;
            }
        }

        if (transitioned > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Transitioned license status for {Count} tenant(s).", transitioned);
        }

        return transitioned;
    }
}
