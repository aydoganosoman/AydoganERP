namespace BuildingBlocks.Infrastructure.Idempotency;

public enum IdempotencyStatus : short
{
    InProgress = 0,
    Completed = 1
}

public sealed class IdempotencyRecord
{
    public Guid Id { get; private set; }
    public string ScopeKey { get; private set; } = string.Empty;
    public string Method { get; private set; } = string.Empty;
    public string Path { get; private set; } = string.Empty;
    public string IdempotencyKey { get; private set; } = string.Empty;
    public string RequestHash { get; private set; } = string.Empty;
    public IdempotencyStatus Status { get; private set; }
    public int? ResponseStatusCode { get; private set; }
    public string? ResponseContentType { get; private set; }
    public string? ResponseBody { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime LockExpiresAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }

    private IdempotencyRecord() { }

    public static IdempotencyRecord CreateInProgress(
        string scopeKey,
        string method,
        string path,
        string idempotencyKey,
        string requestHash,
        DateTime nowUtc,
        TimeSpan lockTimeout,
        TimeSpan retention) =>
        new()
        {
            Id = Guid.NewGuid(),
            ScopeKey = scopeKey,
            Method = method.ToUpperInvariant(),
            Path = path,
            IdempotencyKey = idempotencyKey,
            RequestHash = requestHash,
            Status = IdempotencyStatus.InProgress,
            CreatedAtUtc = nowUtc,
            LockExpiresAtUtc = nowUtc.Add(lockTimeout),
            ExpiresAtUtc = nowUtc.Add(retention)
        };

    public bool IsLockExpired(DateTime nowUtc) =>
        Status == IdempotencyStatus.InProgress && LockExpiresAtUtc <= nowUtc;

    public bool IsExpired(DateTime nowUtc) => ExpiresAtUtc <= nowUtc;

    public void MarkCompleted(int statusCode, string? contentType, string? body)
    {
        Status = IdempotencyStatus.Completed;
        ResponseStatusCode = statusCode;
        ResponseContentType = contentType;
        ResponseBody = body;
    }
}
