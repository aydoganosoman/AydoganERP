namespace BuildingBlocks.Infrastructure.Idempotency;

public enum IdempotencyStatus : short
{
    InProgress = 0,
    Completed = 1
}
