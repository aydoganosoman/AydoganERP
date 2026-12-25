namespace SystemReference.Infrastructure.Options;

public sealed class ExchangeRatesOptions
{
    public const string SectionName = "ExchangeRates";

    public bool Enabled { get; set; } = true;
    public string TcmbUrl { get; set; } = "https://www.tcmb.gov.tr/kurlar/today.xml";
    public int SyncIntervalMinutes { get; set; } = 240;
    public int HttpTimeoutSeconds { get; set; } = 15;
}
