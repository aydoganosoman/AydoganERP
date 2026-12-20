using System.Net.Mime;
using BuildingBlocks.Application.Common.Storage;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace BuildingBlocks.Infrastructure.Storage;

/// <summary>
/// Converts a <see cref="FileDownloadResult"/> into a secure, cache-friendly HTTP response streamed via WebAPI.
/// </summary>
public static class StoredFileHttpResults
{
    public static IResult FromDownload(
        HttpContext httpContext,
        FileDownloadResult? file,
        string? fileName = null,
        bool inline = true,
        int maxAgeSeconds = 300)
    {
        if (file is null)
        {
            return Results.NotFound();
        }

        var normalizedETag = NormalizeETag(file.ETag);
        if (normalizedETag is not null && MatchesIfNoneMatch(httpContext.Request, normalizedETag))
        {
            file.Dispose();
            httpContext.Response.Headers[HeaderNames.ETag] = normalizedETag;
            httpContext.Response.Headers[HeaderNames.CacheControl] = $"private, max-age={maxAgeSeconds}";
            return Results.StatusCode(StatusCodes.Status304NotModified);
        }

        httpContext.Response.Headers["X-Content-Type-Options"] = "nosniff";
        httpContext.Response.Headers[HeaderNames.CacheControl] = $"private, max-age={maxAgeSeconds}";

        if (normalizedETag is not null)
        {
            httpContext.Response.Headers[HeaderNames.ETag] = normalizedETag;
        }

        if (!string.IsNullOrWhiteSpace(fileName))
        {
            var disposition = new ContentDispositionHeaderValue(inline ? DispositionTypeNames.Inline : DispositionTypeNames.Attachment);
            disposition.SetHttpFileName(Path.GetFileName(fileName));
            httpContext.Response.Headers[HeaderNames.ContentDisposition] = disposition.ToString();
        }

        return Results.File(
            fileStream: file.Content,
            contentType: file.ContentType,
            lastModified: file.LastModified,
            entityTag: null,
            enableRangeProcessing: false);
    }

    private static string? NormalizeETag(string? rawETag)
    {
        if (string.IsNullOrWhiteSpace(rawETag))
        {
            return null;
        }

        var trimmed = rawETag.Trim().Trim('"');
        return trimmed.Length == 0 ? null : $"\"{trimmed}\"";
    }

    private static bool MatchesIfNoneMatch(HttpRequest request, string normalizedETag)
    {
        if (!request.Headers.TryGetValue(HeaderNames.IfNoneMatch, out var values))
        {
            return false;
        }

        foreach (var value in values)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            if (value.Trim() == "*" ||
                value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                     .Any(v => string.Equals(v, normalizedETag, StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }
}
