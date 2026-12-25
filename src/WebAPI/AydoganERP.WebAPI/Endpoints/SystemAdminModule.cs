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

            var payload = new
            {
                Status = report.Status.ToString(),
                TotalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 2),
                CheckedAtUtc = DateTime.UtcNow,
                Checks = report.Entries
                    .OrderBy(e => e.Key)
                    .Select(e => new
                    {
                        Name = e.Key,
                        Status = e.Value.Status.ToString(),
                        DurationMs = Math.Round(e.Value.Duration.TotalMilliseconds, 2),
                        Description = e.Value.Description,
                        Tags = e.Value.Tags.ToArray(),
                        Data = e.Value.Data,
                        Error = e.Value.Exception?.Message
                    })
                    .ToList()
            };

            return Results.Ok(payload);
        });

        group.MapGet("/info", (
            SystemInfoProvider infoProvider,
            IHostEnvironment environment,
            IOptions<OpenTelemetryOptions> otelOptions) =>
            Results.Ok(infoProvider.GetInfo(environment, otelOptions.Value)));

        group.MapGet("/telemetry", (
            TelemetrySnapshotStore telemetryStore,
            IOptions<OpenTelemetryOptions> otelOptions,
            int? traceLimit,
            int? endpointLimit) =>
            Results.Ok(telemetryStore.GetSnapshot(
                traceLimit ?? 50,
                endpointLimit ?? 20,
                otelOptions.Value)));
    }
}
