namespace Identity.Infrastructure.Services;

public sealed class RefreshTokenOptions
{
    public const string SectionName = "Jwt";

    public int RefreshTokenRetentionDays { get; set; } = 30;
    public int RefreshTokenCleanupIntervalHours { get; set; } = 6;
    public int RefreshTokenCleanupBatchSize { get; set; } = 1000;
}
