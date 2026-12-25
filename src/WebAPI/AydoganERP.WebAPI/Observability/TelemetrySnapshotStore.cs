using System.Collections.Concurrent;
using System.Diagnostics;
using OpenTelemetry;

namespace AydoganERP.WebAPI.Observability;

public sealed record RecentTraceDto(
    string TraceId,
    string SpanId,
    string Operation,
    string Source,
    string Kind,
    string Status,
    double DurationMs,
    DateTime TimestampUtc,
    string? HttpMethod,
    string? HttpRoute,
    int? HttpStatusCode,
    string? ErrorMessage);

public sealed record EndpointStatsDto(
    string Method,
    string Route,
    long Count,
    long ErrorCount,
    double AvgMs,
    double P95Ms,
    double MaxMs,
    DateTime LastSeenUtc,
    DateTime? LastErrorUtc);

public sealed record TelemetrySummaryDto(
    long TotalRequests,
    long ActiveRequests,
    long Status2xx,
    long Status3xx,
    long Status4xx,
    long Status5xx,
    double ErrorRatePercent,
    double AvgDurationMs,
    double P95DurationMs,
    long TotalSpansCaptured,
    DateTime StartedAtUtc);

public sealed record OtlpStatusDto(bool Enabled, string? Endpoint, string? GrafanaUrl);

public sealed record TelemetrySnapshotDto(
    TelemetrySummaryDto Summary,
    IReadOnlyList<EndpointStatsDto> TopEndpoints,
    IReadOnlyList<EndpointStatsDto> SlowestEndpoints,
    IReadOnlyList<RecentTraceDto> RecentTraces,
    OtlpStatusDto Otlp);

public sealed class TelemetrySnapshotStore
{
    private const int MaxTraces = 100;
    private const int MaxDurationSamples = 500;
    private const int MaxEndpointSamples = 200;

    private static readonly string[] IgnoredPrefixes =
    [
        "/health",
        "/api/admin/system/telemetry"
    ];

    private readonly DateTime _startedAtUtc = DateTime.UtcNow;
    private readonly object _lock = new();
    private readonly Queue<RecentTraceDto> _traces = new(MaxTraces);
    private readonly Queue<double> _durations = new(MaxDurationSamples);
    private readonly ConcurrentDictionary<string, EndpointBucket> _endpoints = new(StringComparer.OrdinalIgnoreCase);

    private long _totalRequests;
    private long _activeRequests;
    private long _status2xx;
    private long _status3xx;
    private long _status4xx;
    private long _status5xx;
    private long _totalSpans;

    public void OnActivityStart(Activity activity)
    {
        if (activity.Kind != ActivityKind.Server)
        {
            return;
        }

        if (IsIgnoredPath(GetRouteOrPath(activity)))
        {
            return;
        }

        Interlocked.Increment(ref _activeRequests);
    }

    public void OnActivityEnd(Activity activity)
    {
        var method = GetStringTag(activity, "http.request.method", "http.method");
        var route = GetRouteOrPath(activity);
        var isServer = activity.Kind == ActivityKind.Server;
        var isIgnored = isServer && IsIgnoredPath(route);

        if (isServer && !isIgnored)
        {
            var currentActive = Interlocked.Decrement(ref _activeRequests);
            if (currentActive < 0)
            {
                Interlocked.Exchange(ref _activeRequests, 0);
            }
        }

        if (isIgnored)
        {
            return;
        }

        var statusCode = GetIntTag(activity, "http.response.status_code", "http.status_code");
        var durationMs = Math.Round(activity.Duration.TotalMilliseconds, 2);
        var timestampUtc = activity.StartTimeUtc == default
            ? DateTime.UtcNow
            : DateTime.SpecifyKind(activity.StartTimeUtc, DateTimeKind.Utc);
        var isError = activity.Status == ActivityStatusCode.Error || statusCode is >= 500;
        var status = isError ? "Error" : activity.Status == ActivityStatusCode.Ok ? "Ok" : "Unset";

        var errorMessage = activity.Status == ActivityStatusCode.Error
            ? activity.StatusDescription ?? GetStringTag(activity, "exception.message", "error.type")
            : null;

        var trace = new RecentTraceDto(
            activity.TraceId.ToString(),
            activity.SpanId.ToString(),
            activity.DisplayName,
            activity.Source.Name,
            activity.Kind.ToString(),
            status,
            durationMs,
            timestampUtc,
            method,
            route,
            statusCode,
            errorMessage);

        Interlocked.Increment(ref _totalSpans);

        lock (_lock)
        {
            if (_traces.Count >= MaxTraces)
            {
                _traces.Dequeue();
            }
            _traces.Enqueue(trace);

            if (isServer && method is not null)
            {
                _totalRequests++;
                switch (statusCode)
                {
                    case >= 200 and < 300:
                        _status2xx++;
                        break;
                    case >= 300 and < 400:
                        _status3xx++;
                        break;
                    case >= 400 and < 500:
                        _status4xx++;
                        break;
                    case >= 500:
                        _status5xx++;
                        break;
                }

                if (_durations.Count >= MaxDurationSamples)
                {
                    _durations.Dequeue();
                }
                _durations.Enqueue(durationMs);
            }
        }

        if (isServer && method is not null)
        {
            var normalizedRoute = NormalizeRoute(route);
            var key = $"{method.ToUpperInvariant()} {normalizedRoute}";
            var bucket = _endpoints.GetOrAdd(key, _ => new EndpointBucket(method.ToUpperInvariant(), normalizedRoute));
            bucket.Record(durationMs, isError || statusCode is >= 500, timestampUtc);
        }
    }

    public TelemetrySnapshotDto GetSnapshot(int traceLimit, int endpointLimit, OpenTelemetryOptions options)
    {
        var clampedTraces = Math.Clamp(traceLimit, 1, MaxTraces);
        var clampedEndpoints = Math.Clamp(endpointLimit, 1, 50);

        List<RecentTraceDto> traces;
        double[] durationSamples;
        long totalRequests, status2xx, status3xx, status4xx, status5xx;

        lock (_lock)
        {
            traces = _traces.Reverse().Take(clampedTraces).ToList();
            durationSamples = _durations.ToArray();
            totalRequests = _totalRequests;
            status2xx = _status2xx;
            status3xx = _status3xx;
            status4xx = _status4xx;
            status5xx = _status5xx;
        }

        var (avgMs, p95Ms) = ComputeStats(durationSamples);
        var errorCount = status5xx;
        var errorRate = totalRequests > 0 ? Math.Round((double)errorCount / totalRequests * 100, 2) : 0;

        var endpoints = _endpoints.Values.Select(b => b.ToDto()).ToList();
        var topEndpoints = endpoints
            .OrderByDescending(e => e.Count)
            .ThenByDescending(e => e.AvgMs)
            .Take(clampedEndpoints)
            .ToList();
        var slowestEndpoints = endpoints
            .OrderByDescending(e => e.P95Ms)
            .ThenByDescending(e => e.AvgMs)
            .Take(clampedEndpoints)
            .ToList();

        var summary = new TelemetrySummaryDto(
            totalRequests,
            Interlocked.Read(ref _activeRequests),
            status2xx,
            status3xx,
            status4xx,
            status5xx,
            errorRate,
            avgMs,
            p95Ms,
            Interlocked.Read(ref _totalSpans),
            _startedAtUtc);

        var otlp = new OtlpStatusDto(
            !string.IsNullOrWhiteSpace(options.OtlpEndpoint),
            string.IsNullOrWhiteSpace(options.OtlpEndpoint) ? null : options.OtlpEndpoint,
            string.IsNullOrWhiteSpace(options.GrafanaUrl) ? null : options.GrafanaUrl);

        return new TelemetrySnapshotDto(summary, topEndpoints, slowestEndpoints, traces, otlp);
    }

    private static bool IsIgnoredPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        foreach (var prefix in IgnoredPrefixes)
        {
            if (path.Equals(prefix, StringComparison.OrdinalIgnoreCase)
                || path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string? GetRouteOrPath(Activity activity) =>
        GetStringTag(activity, "http.route", "url.path") ?? GetStringTag(activity, "http.target");

    private static string NormalizeRoute(string? route) =>
        string.IsNullOrWhiteSpace(route) ? "unknown" : route.Trim();

    private static string? GetStringTag(Activity activity, params string[] keys)
    {
        foreach (var key in keys)
        {
            var value = activity.GetTagItem(key);
            if (value is string s && !string.IsNullOrWhiteSpace(s))
            {
                return s;
            }
        }

        return null;
    }

    private static int? GetIntTag(Activity activity, params string[] keys)
    {
        foreach (var key in keys)
        {
            var value = activity.GetTagItem(key);
            switch (value)
            {
                case int i:
                    return i;
                case long l when l is >= int.MinValue and <= int.MaxValue:
                    return (int)l;
                case string s when int.TryParse(s, out var parsed):
                    return parsed;
            }
        }

        return null;
    }

    internal static (double AvgMs, double P95Ms) ComputeStats(double[] samples)
    {
        if (samples.Length == 0)
        {
            return (0, 0);
        }

        var sum = 0d;
        foreach (var s in samples)
        {
            sum += s;
        }

        var avg = Math.Round(sum / samples.Length, 2);
        Array.Sort(samples);
        var p95Index = (int)Math.Ceiling(samples.Length * 0.95) - 1;
        p95Index = Math.Clamp(p95Index, 0, samples.Length - 1);
        var p95 = Math.Round(samples[p95Index], 2);

        return (avg, p95);
    }

    private sealed class EndpointBucket
    {
        private readonly string _method;
        private readonly string _route;
        private readonly object _lock = new();
        private readonly Queue<double> _samples = new(MaxEndpointSamples);

        private long _count;
        private long _errorCount;
        private double _maxMs;
        private DateTime _lastSeenUtc;
        private DateTime? _lastErrorUtc;

        public EndpointBucket(string method, string route)
        {
            _method = method;
            _route = route;
        }

        public void Record(double durationMs, bool isError, DateTime timestampUtc)
        {
            lock (_lock)
            {
                _count++;
                if (isError)
                {
                    _errorCount++;
                    _lastErrorUtc = timestampUtc;
                }

                if (durationMs > _maxMs)
                {
                    _maxMs = durationMs;
                }

                _lastSeenUtc = timestampUtc;

                if (_samples.Count >= MaxEndpointSamples)
                {
                    _samples.Dequeue();
                }
                _samples.Enqueue(durationMs);
            }
        }

        public EndpointStatsDto ToDto()
        {
            double[] samples;
            long count, errorCount;
            double maxMs;
            DateTime lastSeen;
            DateTime? lastError;

            lock (_lock)
            {
                samples = _samples.ToArray();
                count = _count;
                errorCount = _errorCount;
                maxMs = Math.Round(_maxMs, 2);
                lastSeen = _lastSeenUtc;
                lastError = _lastErrorUtc;
            }

            var (avgMs, p95Ms) = ComputeStats(samples);
            return new EndpointStatsDto(_method, _route, count, errorCount, avgMs, p95Ms, maxMs, lastSeen, lastError);
        }
    }
}

public sealed class InMemoryTelemetryProcessor : BaseProcessor<Activity>
{
    private readonly TelemetrySnapshotStore _store;

    public InMemoryTelemetryProcessor(TelemetrySnapshotStore store)
    {
        _store = store;
    }

    public override void OnStart(Activity data) => _store.OnActivityStart(data);

    public override void OnEnd(Activity data) => _store.OnActivityEnd(data);
}
