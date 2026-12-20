namespace BuildingBlocks.Infrastructure.Outbox;

/// <summary>
/// Retention and batch cleanup settings for processed outbox and inbox rows.
/// Dead-lettered (<c>FailedOn IS NOT NULL</c>) and pending outbox rows are never purged.
/// </summary>
public sealed class MessagingRetentionOptions
{
    public const string SectionName = "MessagingRetention";

    public int OutboxRetentionDays { get; set; } = 30;
    public int InboxRetentionDays { get; set; } = 30;
    public int CleanupIntervalHours { get; set; } = 6;
    public int BatchSize { get; set; } = 1000;
}
