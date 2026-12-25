using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace BuildingBlocks.Infrastructure.Idempotency;

public sealed class EfIdempotencyStore : IIdempotencyStore
{
    private readonly IdempotencyDbContext _db;
    private readonly IdempotencyOptions _options;

    public EfIdempotencyStore(IdempotencyDbContext db, IOptions<IdempotencyOptions> options)
    {
        _db = db;
        _options = options.Value;
    }

    public async Task<IdempotencyClaimResult> TryClaimAsync(
        string scopeKey,
        string method,
        string path,
        string idempotencyKey,
        string requestHash,
        CancellationToken ct = default)
    {
        var normalizedMethod = method.ToUpperInvariant();
        var lockTimeout = TimeSpan.FromSeconds(Math.Max(5, _options.LockTimeoutSeconds));
        var retention = TimeSpan.FromHours(Math.Max(1, _options.RetentionHours));

        for (var attempt = 0; attempt < 2; attempt++)
        {
            var nowUtc = DateTime.UtcNow;
            var candidate = IdempotencyRecord.CreateInProgress(
                scopeKey,
                normalizedMethod,
                path,
                idempotencyKey,
                requestHash,
                nowUtc,
                lockTimeout,
                retention);

            _db.IdempotencyRecords.Add(candidate);
            try
            {
                await _db.SaveChangesAsync(ct);
                return new IdempotencyClaimResult(IdempotencyClaimOutcome.Claimed, RecordId: candidate.Id);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                _db.Entry(candidate).State = EntityState.Detached;
            }

            var existing = await _db.IdempotencyRecords
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    r => r.ScopeKey == scopeKey
                        && r.Method == normalizedMethod
                        && r.Path == path
                        && r.IdempotencyKey == idempotencyKey,
                    ct);

            if (existing is null)
            {
                continue;
            }

            var reclaimNow = DateTime.UtcNow;
            if (attempt == 0 && (existing.IsExpired(reclaimNow) || existing.IsLockExpired(reclaimNow)))
            {
                var deleted = await _db.IdempotencyRecords
                    .Where(r => r.Id == existing.Id
                        && (r.ExpiresAtUtc <= reclaimNow
                            || (r.Status == IdempotencyStatus.InProgress && r.LockExpiresAtUtc <= reclaimNow)))
                    .ExecuteDeleteAsync(ct);

                if (deleted > 0)
                {
                    continue;
                }

                // Another request reclaimed or completed the row concurrently; inspect the fresh state on the next pass.
                continue;
            }

            if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
            {
                return new IdempotencyClaimResult(IdempotencyClaimOutcome.RequestMismatch);
            }

            if (existing.Status == IdempotencyStatus.Completed)
            {
                return new IdempotencyClaimResult(
                    IdempotencyClaimOutcome.Replayed,
                    RecordId: existing.Id,
                    ResponseStatusCode: existing.ResponseStatusCode,
                    ResponseContentType: existing.ResponseContentType,
                    ResponseBody: existing.ResponseBody);
            }

            return new IdempotencyClaimResult(IdempotencyClaimOutcome.InProgress);
        }

        return new IdempotencyClaimResult(IdempotencyClaimOutcome.InProgress);
    }

    public Task CompleteAsync(
        Guid recordId,
        int statusCode,
        string? contentType,
        string? body,
        CancellationToken ct = default)
    {
        var truncatedContentType = contentType is { Length: > 100 } ? contentType[..100] : contentType;
        return _db.IdempotencyRecords
            .Where(r => r.Id == recordId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(r => r.Status, IdempotencyStatus.Completed)
                    .SetProperty(r => r.ResponseStatusCode, statusCode)
                    .SetProperty(r => r.ResponseContentType, truncatedContentType)
                    .SetProperty(r => r.ResponseBody, body),
                ct);
    }

    public Task ReleaseAsync(Guid recordId, CancellationToken ct = default) =>
        _db.IdempotencyRecords
            .Where(r => r.Id == recordId)
            .ExecuteDeleteAsync(ct);

    public async Task<int> CleanupExpiredAsync(int batchSize, CancellationToken ct = default)
    {
        var effectiveBatch = Math.Max(1, batchSize);
        var nowUtc = DateTime.UtcNow;
        var entity = _db.Model.FindEntityType(typeof(IdempotencyRecord))!;
        var table = $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";

#pragma warning disable EF1002 // Table name comes from the EF model, not user input.
        return await _db.Database.ExecuteSqlRawAsync(
            $$"""
            DELETE FROM {{table}}
            WHERE ctid IN (
                SELECT ctid FROM {{table}}
                WHERE "ExpiresAtUtc" <= {0}
                LIMIT {1}
            )
            """,
            [nowUtc, effectiveBatch],
            ct);
#pragma warning restore EF1002
    }
}
