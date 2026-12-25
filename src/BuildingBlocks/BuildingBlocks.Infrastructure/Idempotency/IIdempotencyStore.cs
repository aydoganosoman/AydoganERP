namespace BuildingBlocks.Infrastructure.Idempotency;

public enum IdempotencyClaimOutcome
{
    Claimed,
    Replayed,
    InProgress,
    RequestMismatch
}

public sealed record IdempotencyClaimResult(
    IdempotencyClaimOutcome Outcome,
    Guid? RecordId = null,
    int? ResponseStatusCode = null,
    string? ResponseContentType = null,
    string? ResponseBody = null);

public interface IIdempotencyStore
{
    Task<IdempotencyClaimResult> TryClaimAsync(
        string scopeKey,
        string method,
        string path,
        string idempotencyKey,
        string requestHash,
        CancellationToken ct = default);

    Task CompleteAsync(
        Guid recordId,
        int statusCode,
        string? contentType,
        string? body,
        CancellationToken ct = default);

    Task ReleaseAsync(Guid recordId, CancellationToken ct = default);

    Task<int> CleanupExpiredAsync(int batchSize, CancellationToken ct = default);
}
