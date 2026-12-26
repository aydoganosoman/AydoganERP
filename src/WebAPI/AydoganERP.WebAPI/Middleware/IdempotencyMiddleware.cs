using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Idempotency;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AydoganERP.WebAPI.Middleware;

public sealed partial class IdempotencyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IdempotencyOptions _options;

    public IdempotencyMiddleware(RequestDelegate next, IOptions<IdempotencyOptions> options)
    {
        _next = next;
        _options = options.Value;
    }

    public async Task InvokeAsync(
        HttpContext context,
        IIdempotencyStore store,
        ITenantContext tenantContext,
        ICurrentUserService currentUser)
    {
        var method = context.Request.Method;
        if (!HttpMethods.IsPost(method) && !HttpMethods.IsPatch(method))
        {
            await _next(context);
            return;
        }

        var metadata = context.GetEndpoint()?.Metadata.GetMetadata<IIdempotencyMetadata>();
        if (metadata?.Disabled == true)
        {
            await _next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(IdempotencyHeaders.Key, out var headerValues)
            || string.IsNullOrWhiteSpace(headerValues.FirstOrDefault()))
        {
            if (metadata?.Required == true)
            {
                await WriteProblemAsync(
                    context,
                    StatusCodes.Status400BadRequest,
                    "Idempotency-Key başlığı zorunludur.",
                    "Bu uç nokta mükerrer işlem koruması gerektirir. Her kullanıcı aksiyonu için tekil bir UUID (Idempotency-Key) gönderin.");
                return;
            }

            await _next(context);
            return;
        }

        var key = headerValues.First()!.Trim();
        if (!KeyPattern().IsMatch(key))
        {
            await WriteProblemAsync(
                context,
                StatusCodes.Status400BadRequest,
                "Geçersiz Idempotency-Key formatı.",
                "Idempotency-Key yalnızca harf, rakam, '-', '_', '.', ':' karakterlerinden oluşmalı ve en fazla 128 karakter olmalıdır.");
            return;
        }

        var scopeKey = BuildScopeKey(tenantContext, currentUser);
        var normalizedPath = BuildNormalizedPath(context.Request);
        var requestHash = await ComputeRequestHashAsync(context.Request, _options.MaxBodyBytes);

        var claim = await store.TryClaimAsync(scopeKey, method, normalizedPath, key, requestHash, context.RequestAborted);
        switch (claim.Outcome)
        {
            case IdempotencyClaimOutcome.Replayed:
                context.Response.Headers[IdempotencyHeaders.Replayed] = "true";
                context.Response.StatusCode = claim.ResponseStatusCode ?? StatusCodes.Status200OK;
                if (!string.IsNullOrWhiteSpace(claim.ResponseContentType))
                {
                    context.Response.ContentType = claim.ResponseContentType;
                }
                if (!string.IsNullOrEmpty(claim.ResponseBody))
                {
                    await context.Response.WriteAsync(claim.ResponseBody, context.RequestAborted);
                }
                return;

            case IdempotencyClaimOutcome.InProgress:
                context.Response.Headers.RetryAfter = "1";
                await WriteProblemAsync(
                    context,
                    StatusCodes.Status409Conflict,
                    "Bu Idempotency-Key ile gönderilen istek şu anda işleniyor.",
                    "Lütfen kısa bir süre sonra aynı Idempotency-Key ile tekrar deneyin.");
                return;

            case IdempotencyClaimOutcome.RequestMismatch:
                await WriteProblemAsync(
                    context,
                    StatusCodes.Status422UnprocessableEntity,
                    "Aynı Idempotency-Key farklı bir istek içeriğiyle kullanılamaz.",
                    "Yeni bir işlem başlatmak için farklı bir Idempotency-Key üretin.");
                return;
        }

        var recordId = claim.RecordId!.Value;
        var originalBody = context.Response.Body;
        await using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await _next(context);
        }
        catch
        {
            context.Response.Body = originalBody;
            await store.ReleaseAsync(recordId, CancellationToken.None);
            throw;
        }

        context.Response.Body = originalBody;
        buffer.Position = 0;

        var statusCode = context.Response.StatusCode;
        var contentType = context.Response.ContentType;
        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            await store.ReleaseAsync(recordId, CancellationToken.None);
        }
        else if (buffer.Length <= _options.MaxBodyBytes && IsCacheableContentType(contentType))
        {
            using var reader = new StreamReader(buffer, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
            var responseBody = await reader.ReadToEndAsync(CancellationToken.None);
            await store.CompleteAsync(recordId, statusCode, contentType, responseBody, CancellationToken.None);
        }
        else
        {
            await store.ReleaseAsync(recordId, CancellationToken.None);
        }

        buffer.Position = 0;
        await buffer.CopyToAsync(originalBody, context.RequestAborted);
    }

    private static string BuildScopeKey(ITenantContext tenantContext, ICurrentUserService currentUser)
    {
        var tenant = tenantContext.TenantId?.ToString("N") ?? "-";
        var company = tenantContext.CompanyId?.ToString("N") ?? "-";
        var branch = tenantContext.IsAllBranchesScope ? "all" : tenantContext.BranchId?.ToString("N") ?? "-";
        var user = currentUser.UserId?.ToString("N") ?? "-";
        return $"{tenant}:{company}:{branch}:{user}";
    }

    private static string BuildNormalizedPath(HttpRequest request)
    {
        var rawPath = request.Path.Value?.TrimEnd('/');
        var path = string.IsNullOrEmpty(rawPath) ? "/" : rawPath.ToLowerInvariant();
        var full = request.QueryString.HasValue ? $"{path}{request.QueryString.Value}" : path;
        return full.Length > 300 ? full[..300] : full;
    }

    private static async Task<string> ComputeRequestHashAsync(HttpRequest request, int maxBodyBytes)
    {
        var contentType = request.ContentType ?? string.Empty;
        if (contentType.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase)
            || (request.ContentLength.HasValue && request.ContentLength.Value > maxBodyBytes))
        {
            var fingerprint = $"{contentType}|{request.ContentLength ?? -1}";
            return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(fingerprint)));
        }

        request.EnableBuffering();
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buf = new byte[8192];
        int read;
        while ((read = await request.Body.ReadAsync(buf.AsMemory(0, buf.Length))) > 0)
        {
            hash.AppendData(buf, 0, read);
        }
        request.Body.Position = 0;

        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    private static bool IsCacheableContentType(string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType))
        {
            return true;
        }

        return contentType.Contains("json", StringComparison.OrdinalIgnoreCase)
            || contentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase)
            || contentType.Contains("problem+json", StringComparison.OrdinalIgnoreCase);
    }

    private static Task WriteProblemAsync(HttpContext context, int statusCode, string title, string detail)
    {
        context.Response.StatusCode = statusCode;
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail
        };
        return context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", context.RequestAborted);
    }

    [GeneratedRegex("^[A-Za-z0-9\\-_.:]{1,128}$")]
    private static partial Regex KeyPattern();
}
