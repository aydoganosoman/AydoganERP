using System.Diagnostics;
using AydoganERP.WebAPI.Observability;
using AydoganERP.WebAPI.Observability.HealthChecks;
using BuildingBlocks.Infrastructure.Outbox;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace AydoganERP.Tests;

public class ObservabilityTests
{
    [Fact]
    public void TelemetrySnapshotStore_CapturesHttpServerSpans_ComputesStatusCountsAndPercentiles_AndIgnoresHealth()
    {
        var store = new TelemetrySnapshotStore();
        var processor = new InMemoryTelemetryProcessor(store);
        var options = new OpenTelemetryOptions { ServiceName = "AydoganERP.WebAPI" };

        // Ignored /health span
        RecordSpan(processor, ActivityKind.Server, "GET /health", "GET", "/health", 200, 1);
        RecordSpan(processor, ActivityKind.Server, "GET /health/ready", "GET", "/health/ready", 200, 2);
        RecordSpan(processor, ActivityKind.Server, "GET /api/admin/system/telemetry", "GET", "/api/admin/system/telemetry", 200, 3);

        // Real HTTP server spans (including legacy & v1.21+ semantic convention tags)
        RecordSpan(processor, ActivityKind.Server, "GET /api/invoices", "GET", "/api/invoices", 200, 10);
        RecordSpan(processor, ActivityKind.Server, "GET /api/invoices", "GET", "/api/invoices", 200, 20);
        RecordSpan(processor, ActivityKind.Server, "POST /api/invoices", "POST", "/api/invoices", 400, 50, useLegacyTags: true);
        RecordSpan(processor, ActivityKind.Server, "GET /api/products", "GET", "/api/products", 500, 100, isError: true);

        // Non-server span (should be counted in RecentTraces/TotalSpansCaptured but not HTTP request counts)
        RecordSpan(processor, ActivityKind.Client, "SELECT 1", null, null, null, 5);

        var snapshot = store.GetSnapshot(50, 20, options);

        Assert.Equal(4, snapshot.Summary.TotalRequests);
        Assert.Equal(0, snapshot.Summary.ActiveRequests);
        Assert.Equal(2, snapshot.Summary.Status2xx);
        Assert.Equal(0, snapshot.Summary.Status3xx);
        Assert.Equal(1, snapshot.Summary.Status4xx);
        Assert.Equal(1, snapshot.Summary.Status5xx);
        Assert.Equal(25, snapshot.Summary.ErrorRatePercent);
        Assert.Equal(45, snapshot.Summary.AvgDurationMs);
        Assert.Equal(100, snapshot.Summary.P95DurationMs);
        Assert.Equal(5, snapshot.Summary.TotalSpansCaptured);
        Assert.Equal(5, snapshot.RecentTraces.Count);
        Assert.False(snapshot.Otlp.Enabled);

        Assert.Equal("GET", snapshot.TopEndpoints[0].Method);
        Assert.Equal("/api/invoices", snapshot.TopEndpoints[0].Route);
        Assert.Equal(2, snapshot.TopEndpoints[0].Count);

        Assert.Equal("GET", snapshot.SlowestEndpoints[0].Method);
        Assert.Equal("/api/products", snapshot.SlowestEndpoints[0].Route);
        Assert.Equal(1, snapshot.SlowestEndpoints[0].ErrorCount);
    }

    [Fact]
    public void TelemetrySnapshotStore_EnforcesMaxRingBufferCap()
    {
        var store = new TelemetrySnapshotStore();
        var processor = new InMemoryTelemetryProcessor(store);
        var options = new OpenTelemetryOptions();

        for (var i = 0; i < 125; i++)
        {
            RecordSpan(processor, ActivityKind.Server, $"GET /api/items/{i}", "GET", "/api/items/{id}", 200, i);
        }

        var snapshot = store.GetSnapshot(100, 10, options);

        Assert.Equal(125, snapshot.Summary.TotalRequests);
        Assert.Equal(125, snapshot.Summary.TotalSpansCaptured);
        Assert.Equal(100, snapshot.RecentTraces.Count);
        Assert.Equal("GET /api/items/124", snapshot.RecentTraces[0].Operation);
    }

    [Fact]
    public void SystemInfoProvider_ReturnsValidServerAndRuntimeDetails()
    {
        var provider = new SystemInfoProvider();
        var env = new FakeHostEnvironment { EnvironmentName = "Testing" };
        var options = new OpenTelemetryOptions { ServiceName = "AydoganERP.Test" };

        var info = provider.GetInfo(env, options);

        Assert.Equal("AydoganERP.Test", info.ServiceName);
        Assert.Equal("Testing", info.Environment);
        Assert.False(string.IsNullOrWhiteSpace(info.Version));
        Assert.True(info.UptimeSeconds >= 0);
        Assert.True(info.Server.ProcessorCount > 0);
        Assert.False(string.IsNullOrWhiteSpace(info.Server.MachineName));
        Assert.False(string.IsNullOrWhiteSpace(info.Server.OsDescription));
        Assert.False(string.IsNullOrWhiteSpace(info.Runtime.FrameworkDescription));
        Assert.True(info.Runtime.WorkingSetMb > 0);
        Assert.True(info.Runtime.ThreadPoolMaxWorkerThreads > 0);
    }

    [Fact]
    public async Task OutboxHealthCheck_ReturnsHealthyWhenNoFailures_AndDegradedWhenFailuresExist()
    {
        var healthyCheck = new OutboxHealthCheck(
        [
            new FakeOutboxSource("finance", pending: 3, failed: 0),
            new FakeOutboxSource("inventory", pending: 1, failed: 0)
        ]);

        var healthy = await healthyCheck.CheckHealthAsync(new HealthCheckContext());
        Assert.Equal(HealthStatus.Healthy, healthy.Status);
        Assert.Equal(4L, healthy.Data["totalPending"]);
        Assert.Equal(0L, healthy.Data["totalFailed"]);

        var degradedCheck = new OutboxHealthCheck(
        [
            new FakeOutboxSource("finance", pending: 2, failed: 1),
            new FakeOutboxSource("inventory", pending: 0, failed: 2)
        ]);

        var degraded = await degradedCheck.CheckHealthAsync(new HealthCheckContext());
        Assert.Equal(HealthStatus.Degraded, degraded.Status);
        Assert.Equal(2L, degraded.Data["totalPending"]);
        Assert.Equal(3L, degraded.Data["totalFailed"]);
        Assert.Equal(1L, degraded.Data["finance.failed"]);
        Assert.Equal(2L, degraded.Data["inventory.failed"]);
    }

    private static void RecordSpan(
        InMemoryTelemetryProcessor processor,
        ActivityKind kind,
        string displayName,
        string? method,
        string? route,
        int? statusCode,
        double durationMs,
        bool isError = false,
        bool useLegacyTags = false)
    {
        using var source = new ActivitySource("AydoganERP.Tests.Telemetry");
        using var listener = new ActivityListener
        {
            ShouldListenTo = s => s.Name == source.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded
        };
        ActivitySource.AddActivityListener(listener);

        using var created = source.StartActivity(displayName, kind);
        Assert.NotNull(created);
        created.SetStartTime(DateTime.UtcNow.AddMilliseconds(-durationMs));
        if (method is not null)
        {
            created.SetTag(useLegacyTags ? "http.method" : "http.request.method", method);
        }
        if (route is not null)
        {
            created.SetTag("http.route", route);
        }
        if (statusCode.HasValue)
        {
            created.SetTag(useLegacyTags ? "http.status_code" : "http.response.status_code", statusCode.Value);
        }
        if (isError)
        {
            created.SetStatus(ActivityStatusCode.Error, "Simulated error");
        }
        created.SetEndTime(created.StartTimeUtc.AddMilliseconds(durationMs));

        processor.OnStart(created);
        processor.OnEnd(created);
    }

    private sealed class FakeOutboxSource(string name, long pending, long failed) : IOutboxSource
    {
        public string Name => name;
        public Task<OutboxSourceSummary> GetSummaryAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new OutboxSourceSummary(name, pending, failed));
        public Task<IReadOnlyList<DeadLetterOutboxDto>> GetDeadLettersAsync(int limit, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DeadLetterOutboxDto>>([]);
        public Task<bool> RequeueAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
    }

    private sealed class FakeHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "AydoganERP.WebAPI";
        public string ContentRootPath { get; set; } = "/";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
