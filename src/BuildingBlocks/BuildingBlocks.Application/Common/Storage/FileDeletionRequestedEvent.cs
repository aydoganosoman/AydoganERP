namespace BuildingBlocks.Application.Common.Storage;

/// <summary>
/// Published when a stored object should be removed from MinIO asynchronously (e.g. fallback retry after DB commit).
/// </summary>
public sealed record FileDeletionRequestedEvent(string ObjectKey);
