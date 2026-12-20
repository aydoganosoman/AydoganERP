namespace BuildingBlocks.Application.Common.Storage;

public sealed record FileUploadRequest(
    StorageArea Area,
    Stream Content,
    string FileName,
    string ContentType,
    long Length,
    string? SubPath = null);

public sealed record StoredFileResult(
    string ObjectKey,
    string OriginalFileName,
    string ContentType,
    long SizeBytes,
    string? ETag);

public sealed class FileDownloadResult : IAsyncDisposable, IDisposable
{
    public FileDownloadResult(
        Stream content,
        string contentType,
        long sizeBytes,
        string? eTag,
        DateTimeOffset? lastModified)
    {
        Content = content;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        ETag = eTag;
        LastModified = lastModified;
    }

    public Stream Content { get; }
    public string ContentType { get; }
    public long SizeBytes { get; }
    public string? ETag { get; }
    public DateTimeOffset? LastModified { get; }

    public void Dispose() => Content.Dispose();

    public ValueTask DisposeAsync() => Content.DisposeAsync();
}
