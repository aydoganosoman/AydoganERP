namespace AydoganERP.WebAPI.Observability;

public sealed class OpenTelemetryOptions
{
    public const string SectionName = "OpenTelemetry";

    public string ServiceName { get; set; } = "AydoganERP.WebAPI";
    public string? OtlpEndpoint { get; set; }
    public string? OtlpHeaders { get; set; }
    public string? GrafanaUrl { get; set; }
}
