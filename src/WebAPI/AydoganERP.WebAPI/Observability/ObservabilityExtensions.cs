using System.Reflection;
using AydoganERP.WebAPI.Observability.HealthChecks;
using BuildingBlocks.Infrastructure.Outbox;
using BuildingBlocks.Infrastructure.Storage;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Minio;
using Npgsql;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace AydoganERP.WebAPI.Observability;

public static class ObservabilityExtensions
{
    public static IServiceCollection AddAydoganObservability(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var otelOptions = new OpenTelemetryOptions();
        configuration.GetSection(OpenTelemetryOptions.SectionName).Bind(otelOptions);
        services.AddSingleton(Options.Create(otelOptions));

        var telemetryStore = new TelemetrySnapshotStore();
        services.AddSingleton(telemetryStore);
        services.AddSingleton<SystemInfoProvider>();

        var masterConn = configuration.GetConnectionString("MasterDb") ?? string.Empty;
        var appConn = configuration.GetConnectionString("AppDb") ?? string.Empty;

        services.AddHealthChecks()
            .AddCheck(
                "postgres-master",
                new PostgresHealthCheck(masterConn, "MasterDb"),
                failureStatus: HealthStatus.Unhealthy,
                tags: ["ready", "db"])
            .AddCheck(
                "postgres-app",
                new PostgresHealthCheck(appConn, "AppDb"),
                failureStatus: HealthStatus.Unhealthy,
                tags: ["ready", "db"])
            .AddCheck(
                "minio",
                sp => new MinioHealthCheck(
                    sp.GetRequiredService<IMinioClient>(),
                    sp.GetRequiredService<IOptions<MinioOptions>>()),
                failureStatus: HealthStatus.Unhealthy,
                tags: ["ready", "storage"])
            .AddCheck(
                "outbox",
                sp => new OutboxHealthCheck(sp.GetServices<IOutboxSource>()),
                failureStatus: HealthStatus.Degraded,
                tags: ["system", "messaging"]);

        var version = (Assembly.GetEntryAssembly() ?? typeof(ObservabilityExtensions).Assembly)
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? "1.0.0";

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(
                serviceName: otelOptions.ServiceName,
                serviceVersion: version))
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation(options =>
                    {
                        options.RecordException = true;
                    })
                    .AddHttpClientInstrumentation()
                    .AddNpgsql()
                    .AddSource("MassTransit")
                    .AddProcessor(new InMemoryTelemetryProcessor(telemetryStore));

                if (!string.IsNullOrWhiteSpace(otelOptions.OtlpEndpoint))
                {
                    tracing.AddOtlpExporter(exporter => ConfigureOtlp(exporter, otelOptions));
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddMeter("Npgsql")
                    .AddMeter("MassTransit");

                if (!string.IsNullOrWhiteSpace(otelOptions.OtlpEndpoint))
                {
                    metrics.AddOtlpExporter(exporter => ConfigureOtlp(exporter, otelOptions));
                }
            });

        return services;
    }

    public static IEndpointRouteBuilder MapAydoganHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", () => TypedResults.Ok(new HealthStatusResponse("Healthy")))
            .AllowAnonymous()
            .WithTags("System - Health")
            .WithSummary("Genel sağlık kontrolü")
            .WithDescription("API sürecinin ayakta olduğunu doğrulayan hafif ve anonim sağlık kontrolü uç noktasıdır. Yük dengeleyici ve temel erişim kontrolleri için kullanılır.");

        app.MapGet("/health/live", () => TypedResults.Ok(new HealthLiveResponse("Healthy", DateTime.UtcNow)))
            .AllowAnonymous()
            .WithTags("System - Health")
            .WithSummary("Canlılık (liveness) kontrolü")
            .WithDescription("Uygulamanın yanıt verebilir durumda olduğunu ve sunucu UTC zamanını döndüren anonim kontroldür. Konteyner orkestrasyonunda liveness probe olarak kullanılır.");

        app.MapGet("/health/ready", async (HealthCheckService healthChecks, CancellationToken ct) =>
        {
            var report = await healthChecks.CheckHealthAsync(
                registration => registration.Tags.Contains("ready"),
                ct);

            var payload = new HealthReadyResponse(
                report.Status.ToString(),
                Math.Round(report.TotalDuration.TotalMilliseconds, 2),
                report.Entries
                    .OrderBy(e => e.Key)
                    .Select(e => new HealthCheckItemResponse(
                        e.Key,
                        e.Value.Status.ToString(),
                        Math.Round(e.Value.Duration.TotalMilliseconds, 2)))
                    .ToList());

            return report.Status == HealthStatus.Unhealthy
                ? Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable)
                : TypedResults.Ok(payload);
        })
            .AllowAnonymous()
            .Produces<HealthReadyResponse>(StatusCodes.Status200OK)
            .Produces<HealthReadyResponse>(StatusCodes.Status503ServiceUnavailable)
            .WithTags("System - Health")
            .WithSummary("Hazırlık (readiness) kontrolü")
            .WithDescription("PostgreSQL ve MinIO gibi `ready` etiketli bağımlılıkları denetler. Tüm bağımlılıklar sağlıklıysa `200 OK`, herhangi biri erişilemezse `503 Service Unavailable` döndürür.");

        return app;
    }

    public sealed record HealthStatusResponse(string Status);
    public sealed record HealthLiveResponse(string Status, DateTime TimestampUtc);
    public sealed record HealthReadyResponse(string Status, double TotalDurationMs, IReadOnlyList<HealthCheckItemResponse> Checks);
    public sealed record HealthCheckItemResponse(string Name, string Status, double DurationMs);

    private static IHealthChecksBuilder AddCheck(
        this IHealthChecksBuilder builder,
        string name,
        Func<IServiceProvider, IHealthCheck> factory,
        HealthStatus failureStatus,
        IEnumerable<string> tags) =>
        builder.Add(new HealthCheckRegistration(name, factory, failureStatus, tags));

    private static void ConfigureOtlp(OtlpExporterOptions exporter, OpenTelemetryOptions options)
    {
        exporter.Endpoint = new Uri(options.OtlpEndpoint!);
        if (!string.IsNullOrWhiteSpace(options.OtlpHeaders))
        {
            exporter.Headers = options.OtlpHeaders;
        }
    }
}
