namespace BuildingBlocks.Infrastructure.Idempotency;

public sealed class IdempotencyOptions
{
    public const string SectionName = "Idempotency";

    public int RetentionHours { get; set; } = 24;
    public int LockTimeoutSeconds { get; set; } = 120;
    public int CleanupIntervalMinutes { get; set; } = 60;
    public int CleanupBatchSize { get; set; } = 1000;
    public int MaxBodyBytes { get; set; } = 1_048_576;
}
