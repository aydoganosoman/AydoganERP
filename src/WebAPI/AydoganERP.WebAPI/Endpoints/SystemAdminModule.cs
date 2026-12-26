using AydoganERP.WebAPI.Observability;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace AydoganERP.WebAPI.Endpoints;

public sealed class SystemAdminModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/system")
            .WithTags("System - System Admin")
            .RequireSuperAdmin();

        group.MapGet("/health", async (HealthCheckService healthChecks, CancellationToken ct) =>
        {
            var report = await healthChecks.CheckHealthAsync(ct);

            var payload = new SystemHealthReportResponse(
                report.Status.ToString(),
                Math.Round(report.TotalDuration.TotalMilliseconds, 2),
                DateTime.UtcNow,
                report.Entries
                    .OrderBy(e => e.Key)
                    .Select(e => new SystemHealthCheckEntryResponse(
                        e.Key,
                        e.Value.Status.ToString(),
                        Math.Round(e.Value.Duration.TotalMilliseconds, 2),
                        e.Value.Description,
                        e.Value.Tags.ToArray(),
                        e.Value.Data,
                        e.Value.Exception?.Message))
                    .ToList());

            return TypedResults.Ok(payload);
        })
        .WithSummary("Ayrıntılı sistem sağlık raporunu getir")
        .WithDescription("PostgreSQL (MasterDb/AppDb), MinIO ve outbox dahil tüm sağlık kontrollerinin durumunu, süresini ve hata ayrıntılarını döndürür. Operasyonel izleme amacıyla yalnızca SuperAdmin erişebilir.");

        group.MapGet("/info", (
            SystemInfoProvider infoProvider,
            IHostEnvironment environment,
            IOptions<OpenTelemetryOptions> otelOptions) =>
            TypedResults.Ok(infoProvider.GetInfo(environment, otelOptions.Value)))
        .WithSummary("Sistem ve çalışma ortamı bilgisini getir")
        .WithDescription("Uygulama sürümü, çalışma ortamı, .NET/işletim sistemi bilgileri ve OpenTelemetry yapılandırma özetini döndürür. Yalnızca SuperAdmin erişebilir.");

        group.MapGet("/telemetry", (
            TelemetrySnapshotStore telemetryStore,
            IOptions<OpenTelemetryOptions> otelOptions,
            int? traceLimit,
            int? endpointLimit) =>
            TypedResults.Ok(telemetryStore.GetSnapshot(
                traceLimit ?? 50,
                endpointLimit ?? 20,
                otelOptions.Value)))
        .WithSummary("Bellek içi telemetri anlık görüntüsünü getir")
        .WithDescription("Son HTTP isteklerine ait özet metrikleri, en sık/en yavaş uç noktaları ve son trace kayıtlarını döndürür. `traceLimit` ve `endpointLimit` ile sonuç sayıları sınırlandırılabilir; yalnızca SuperAdmin erişebilir.");
    }
}

public sealed record SystemHealthReportResponse(
    string Status,
    double TotalDurationMs,
    DateTime CheckedAtUtc,
    IReadOnlyList<SystemHealthCheckEntryResponse> Checks);

public sealed record SystemHealthCheckEntryResponse(
    string Name,
    string Status,
    double DurationMs,
    string? Description,
    string[] Tags,
    IReadOnlyDictionary<string, object> Data,
    string? Error);
