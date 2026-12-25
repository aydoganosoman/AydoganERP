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
        });

        group.MapGet("/info", (
            SystemInfoProvider infoProvider,
            IHostEnvironment environment,
            IOptions<OpenTelemetryOptions> otelOptions) =>
            TypedResults.Ok(infoProvider.GetInfo(environment, otelOptions.Value)));

        group.MapGet("/telemetry", (
            TelemetrySnapshotStore telemetryStore,
            IOptions<OpenTelemetryOptions> otelOptions,
            int? traceLimit,
            int? endpointLimit) =>
            TypedResults.Ok(telemetryStore.GetSnapshot(
                traceLimit ?? 50,
                endpointLimit ?? 20,
                otelOptions.Value)));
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
