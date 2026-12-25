using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Web;

namespace AydoganERP.Tests.EInvoice.AydoganGateway;

/// <summary>
/// In-memory stand-in for the Aydogan SaaS API Gateway (<c>/v1/*</c>).
/// Validates <c>X-Api-Key</c>, records every request URI and JSON payload, and supports configurable responses.
/// </summary>
public sealed class FakeAydoganGatewayServer : HttpMessageHandler
{
    public const string ValidApiKey = "sg_test_fake_key_123";
    public static readonly byte[] SamplePdf = Encoding.ASCII.GetBytes("%PDF-1.4 sample");
    public static readonly byte[] SampleXml = Encoding.UTF8.GetBytes("<Invoice/>");

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public ConcurrentQueue<(HttpMethod Method, Uri Uri, string? ApiKey, JsonObject? Body)> Requests { get; } = new();
    public ConcurrentDictionary<string, object> StatusesByPath { get; } = new();
    public Func<HttpRequestMessage, HttpResponseMessage?>? OverrideHandler { get; set; }
    public object? TaxpayerResponse { get; set; }
    public object? IncomingInvoicesResponse { get; set; }
    public Dictionary<string, object> IncomingDespatchPagesByCursor { get; } = new();
    public object? DespatchAnswersResponse { get; set; }
    public string? ReturnDocumentNo { get; set; } = "ABC2026000000001";
    public string? ReturnExternalIdOverride { get; set; }
    public string? PdfContentDispositionFileName { get; set; }
    public bool ReturnEmptyPdf { get; set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var apiKey = request.Headers.TryGetValues("X-Api-Key", out var values) ? values.FirstOrDefault() : null;
        JsonObject? body = null;
        if (request.Content is not null)
        {
            var rawBody = await request.Content.ReadAsStringAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(rawBody))
            {
                body = JsonNode.Parse(rawBody)?.AsObject();
            }
        }

        Requests.Enqueue((request.Method, request.RequestUri!, apiKey, body));

        if (OverrideHandler?.Invoke(request) is { } overridden)
        {
            return overridden;
        }

        if (apiKey != ValidApiKey)
        {
            return Json(
                new
                {
                    success = false,
                    errorCode = "AUTH_FAILED",
                    errorMessage = $"Geçersiz API anahtarı: {apiKey}"
                },
                HttpStatusCode.Unauthorized);
        }

        var path = request.RequestUri!.AbsolutePath;
        var query = HttpUtility.ParseQueryString(request.RequestUri.Query);

        if (request.Method == HttpMethod.Post && path is "/v1/invoices" or "/v1/dispatch-notes")
        {
            var externalId = ReturnExternalIdOverride ?? body?["uuid"]?.GetValue<string>() ?? Guid.NewGuid().ToString();
            return Json(
                new
                {
                    success = true,
                    externalId,
                    errorCode = (string?)null,
                    errorMessage = (string?)null,
                    rawResponse = ReturnDocumentNo is null
                        ? null
                        : new Dictionary<string, string> { ["documentNo"] = ReturnDocumentNo }
                });
        }

        if (request.Method == HttpMethod.Get && path.EndsWith("/status", StringComparison.Ordinal))
        {
            if (StatusesByPath.TryGetValue(path, out var statusObj))
            {
                return Json(new { success = true, data = statusObj });
            }

            return Json(new { success = false, errorCode = "NOT_FOUND", errorMessage = "Bulunamadı." }, HttpStatusCode.NotFound);
        }

        if (request.Method == HttpMethod.Get && path.EndsWith("/pdf", StringComparison.Ordinal))
        {
            if (ReturnEmptyPdf)
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent([])
                };
            }

            var content = new ByteArrayContent(SamplePdf);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            if (PdfContentDispositionFileName is not null)
            {
                content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
                {
                    FileName = PdfContentDispositionFileName
                };
            }

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        }

        if (request.Method == HttpMethod.Get && path.EndsWith("/ubl", StringComparison.Ordinal))
        {
            var content = new ByteArrayContent(SampleXml);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/xml");
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        }

        if (request.Method == HttpMethod.Post && path.EndsWith("/cancel", StringComparison.Ordinal))
        {
            return Json(new { success = true, data = true });
        }

        if (request.Method == HttpMethod.Get && path.StartsWith("/v1/gib-accounts/", StringComparison.Ordinal))
        {
            return TaxpayerResponse is not null
                ? Json(new { success = true, data = TaxpayerResponse })
                : Json(new { success = false, errorCode = "NOT_FOUND", errorMessage = "Mükellef bulunamadı." }, HttpStatusCode.NotFound);
        }

        if (request.Method == HttpMethod.Get && path == "/v1/incoming-invoices")
        {
            return Json(new { success = true, data = IncomingInvoicesResponse ?? Array.Empty<object>() });
        }

        if (request.Method == HttpMethod.Post
            && (path.EndsWith("/accept", StringComparison.Ordinal)
                || path.EndsWith("/reject", StringComparison.Ordinal)
                || path.EndsWith("/received", StringComparison.Ordinal)))
        {
            return Json(new { success = true, data = true });
        }

        if (request.Method == HttpMethod.Get && path == "/v1/incoming-dispatch-notes")
        {
            var cursor = query["cursor"] ?? string.Empty;
            if (IncomingDespatchPagesByCursor.TryGetValue(cursor, out var pageObj))
            {
                return Json(new { success = true, data = pageObj });
            }

            return Json(new { success = true, data = new { items = Array.Empty<object>(), nextCursor = (string?)null } });
        }

        if (request.Method == HttpMethod.Post && path == "/v1/incoming-dispatch-notes/receipt-advice")
        {
            return Json(new { success = true, data = "REC-2026-0001" });
        }

        if (request.Method == HttpMethod.Get && path.EndsWith("/answers", StringComparison.Ordinal))
        {
            return DespatchAnswersResponse is not null
                ? Json(new { success = true, data = DespatchAnswersResponse })
                : Json(new { success = false, errorCode = "NOT_FOUND", errorMessage = "Yanıt yok." }, HttpStatusCode.NotFound);
        }

        return Json(
            new { success = false, errorCode = "NOT_FOUND", errorMessage = $"Unmatched route: {request.Method} {path}" },
            HttpStatusCode.NotFound);
    }

    public static HttpResponseMessage Json(object payload, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json")
        };
}
