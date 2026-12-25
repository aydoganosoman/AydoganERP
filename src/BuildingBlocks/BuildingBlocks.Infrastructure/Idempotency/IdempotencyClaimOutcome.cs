namespace BuildingBlocks.Infrastructure.Idempotency;

public enum IdempotencyClaimOutcome
{
    Claimed,
    Replayed,
    InProgress,
    RequestMismatch
}
