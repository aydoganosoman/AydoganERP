using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EInvoice.Abstractions;
using EInvoice.Abstractions.Enums;
using Finance.Contracts;
using Finance.Contracts.Enums;
using Microsoft.Extensions.Options;
using TenantManagement.Contracts;

namespace EInvoice.Integrators.AydoganGateway;

/// <summary>
/// Aydogan SaaS API Gateway REST client. Uses <c>X-Api-Key</c> from <see cref="EInvoiceCredentials.Password"/>;
/// the key is never logged or echoed in exception messages.
/// </summary>
public class AydoganGatewayIntegrator : IEInvoiceIntegrator, IDespatchAnswerReader
{
    public const string Key = "aydogangateway";
    public const string HttpClientName = "aydogangateway";

    private const string ApiKeyHeader = "X-Api-Key";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AydoganGatewayOptions _options;
    private readonly TimeProvider _time;

    public AydoganGatewayIntegrator(
        IHttpClientFactory httpClientFactory,
        IOptions<AydoganGatewayOptions> options,
        TimeProvider time)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _time = time;
    }

    public string ProviderKey => Key;

    public async Task<SendResult> SendAsync(
        EInvoiceCredentials account,
        InvoiceDocument document,
        SellerParty seller,
        CancellationToken cancellationToken)
    {
        var payload = AydoganGatewayMapper.ToInvoicePayload(document, seller);
        var result = await SendResultAsync(
            account,
            () => CreateJsonPost("v1/invoices", payload),
            cancellationToken);

        EnsureEttnMatches(result.ExternalId, document.Ettn, "fatura");
        var documentNo = result.RawResponse?.GetValueOrDefault("documentNo");
        return new SendResult(
            result.ExternalId ?? document.Ettn.ToString(),
            string.IsNullOrWhiteSpace(documentNo) ? null : documentNo);
    }

    public async Task<SendResult> SendDespatchAsync(
        EInvoiceCredentials account,
        DespatchDocument document,
        SellerParty seller,
        CancellationToken cancellationToken)
    {
        var payload = AydoganGatewayMapper.ToDispatchPayload(document, seller);
        var result = await SendResultAsync(
            account,
            () => CreateJsonPost("v1/dispatch-notes", payload),
            cancellationToken);

        EnsureEttnMatches(result.ExternalId, document.Ettn, "irsaliye");
        var documentNo = result.RawResponse?.GetValueOrDefault("documentNo");
        return new SendResult(
            result.ExternalId ?? document.Ettn.ToString(),
            string.IsNullOrWhiteSpace(documentNo) ? null : documentNo);
    }

    public async Task<DocumentStatus?> GetStatusAsync(
        EInvoiceCredentials account,
        Guid ettn,
        EDocumentKind kind,
        CancellationToken cancellationToken)
    {
        var path = kind == EDocumentKind.EDespatch
            ? $"v1/dispatch-notes/{ettn}/status"
            : $"v1/invoices/{ettn}/status";
        var result = await SendJsonAsync<GatewayInvoiceStatusInfo>(
            account,
            () => new HttpRequestMessage(HttpMethod.Get, path),
            allowNotFound: true,
            cancellationToken);

        return result is { Success: true, Data: { } info }
            ? AydoganGatewayMapper.ToDocumentStatus(info)
            : null;
    }

    public Task<DocumentFile> GetPdfAsync(
        EInvoiceCredentials account,
        Guid ettn,
        EDocumentKind kind,
        CancellationToken cancellationToken)
    {
        var path = kind == EDocumentKind.EDespatch
            ? $"v1/dispatch-notes/{ettn}/pdf"
            : $"v1/invoices/{ettn}/pdf";
        return DownloadFileAsync(account, path, "application/pdf", $"{ettn}.pdf", cancellationToken);
    }

    public async Task CancelEArchiveAsync(
        EInvoiceCredentials account,
        Guid ettn,
        DateTime cancelledAtUtc,
        CancellationToken cancellationToken)
    {
        var body = new GatewayEArchiveCancelRequest(
            DateTime.SpecifyKind(cancelledAtUtc + AydoganGatewayMapper.TurkeyOffset, DateTimeKind.Unspecified),
            "PORTAL",
            null);
        var result = await SendJsonAsync<bool>(
            account,
            () => CreateJsonPost($"v1/invoices/{ettn}/cancel", body),
            allowNotFound: false,
            cancellationToken);

        if (result is not { Success: true, Data: true })
        {
            throw new IntegratorRejectedException(
                Sanitize(result?.ErrorMessage, account.Password) ?? "AydoganGateway e-arşiv faturayı iptal etmedi.");
        }
    }

    public async Task<TaxpayerInfo?> FindTaxpayerAsync(
        EInvoiceCredentials account,
        string taxNumber,
        CancellationToken cancellationToken)
    {
        var result = await SendJsonAsync<GatewayGibAccountInfo>(
            account,
            () => new HttpRequestMessage(HttpMethod.Get, $"v1/gib-accounts/{Uri.EscapeDataString(taxNumber.Trim())}"),
            allowNotFound: true,
            cancellationToken);

        return result is { Success: true, Data: { } info }
            ? AydoganGatewayMapper.ToTaxpayerInfo(info, _time.GetUtcNow().UtcDateTime)
            : null;
    }

    public async Task<InboxPage> ListInboxAsync(
        EInvoiceCredentials account,
        InboxQuery query,
        CancellationToken cancellationToken)
    {
        var start = FormatUtc(query.ReceivedFrom);
        var end = FormatUtc(query.ReceivedTo);
        var path = $"v1/incoming-invoices?startDate={Uri.EscapeDataString(start)}&endDate={Uri.EscapeDataString(end)}&onlyNew=false";

        var result = await SendJsonAsync<IReadOnlyList<GatewayIncomingInvoiceSummary>>(
            account,
            () => new HttpRequestMessage(HttpMethod.Get, path),
            allowNotFound: false,
            cancellationToken);

        var now = _time.GetUtcNow().UtcDateTime;
        var items = (result?.Data ?? [])
            .Select(i => AydoganGatewayMapper.ToInboxItem(i, now))
            .OfType<InboxItem>()
            .ToList();

        return new InboxPage(items, NextCursor: null);
    }

    public async Task<InboxStatus?> GetInboxStatusAsync(
        EInvoiceCredentials account,
        Guid ettn,
        CancellationToken cancellationToken)
    {
        var result = await SendJsonAsync<GatewayInvoiceStatusInfo>(
            account,
            () => new HttpRequestMessage(HttpMethod.Get, $"v1/incoming-invoices/{ettn}/status"),
            allowNotFound: true,
            cancellationToken);

        return result is { Success: true, Data: { } info }
            ? AydoganGatewayMapper.ToInboxStatus(
                info.Status,
                info.StatusText,
                !string.IsNullOrWhiteSpace(info.DeclineReason) ? info.DeclineReason : info.EnvelopeStatusText)
            : null;
    }

    public Task<DocumentFile> GetInboxPdfAsync(
        EInvoiceCredentials account,
        Guid ettn,
        CancellationToken cancellationToken) =>
        DownloadFileAsync(account, $"v1/incoming-invoices/{ettn}/pdf", "application/pdf", $"{ettn}.pdf", cancellationToken);

    public Task<DocumentFile> GetInboxUblAsync(
        EInvoiceCredentials account,
        Guid ettn,
        CancellationToken cancellationToken) =>
        DownloadFileAsync(account, $"v1/incoming-invoices/{ettn}/ubl", "application/xml", $"{ettn}.xml", cancellationToken);

    public async Task AnswerInboxAsync(
        EInvoiceCredentials account,
        Guid ettn,
        InboxAnswer answer,
        string? reason,
        CancellationToken cancellationToken)
    {
        Func<HttpRequestMessage> buildRequest = answer == InboxAnswer.Accept
            ? () => new HttpRequestMessage(HttpMethod.Post, $"v1/incoming-invoices/{ettn}/accept")
            : () => CreateJsonPost(
                $"v1/incoming-invoices/{ettn}/reject",
                new GatewayInvoiceRejectRequest(reason?.Trim() ?? string.Empty));

        var result = await SendJsonAsync<bool>(account, buildRequest, allowNotFound: false, cancellationToken);
        if (result is not { Success: true, Data: true })
        {
            throw new IntegratorRejectedException(
                Sanitize(result?.ErrorMessage, account.Password) ?? "AydoganGateway yanıtı kabul etmedi.");
        }
    }

    public async Task MarkInboxTakenAsync(
        EInvoiceCredentials account,
        IReadOnlyCollection<Guid> ettns,
        CancellationToken cancellationToken)
    {
        foreach (var ettn in ettns)
        {
            await SendJsonAsync<bool>(
                account,
                () => new HttpRequestMessage(HttpMethod.Post, $"v1/incoming-invoices/{ettn}/received"),
                allowNotFound: false,
                cancellationToken);
        }
    }

    public async Task<DespatchInboxPage> ListDespatchInboxAsync(
        EInvoiceCredentials account,
        InboxQuery query,
        CancellationToken cancellationToken)
    {
        var queryParts = new List<string>
        {
            $"startDate={Uri.EscapeDataString(FormatUtc(query.ReceivedFrom))}",
            $"endDate={Uri.EscapeDataString(FormatUtc(query.ReceivedTo))}"
        };

        if (!string.IsNullOrWhiteSpace(query.CompanyTaxNumber))
        {
            queryParts.Add($"taxNumber={Uri.EscapeDataString(query.CompanyTaxNumber.Trim())}");
        }

        if (!string.IsNullOrWhiteSpace(query.Cursor))
        {
            queryParts.Add($"cursor={Uri.EscapeDataString(query.Cursor)}");
        }

        var path = $"v1/incoming-dispatch-notes?{string.Join('&', queryParts)}";
        var result = await SendJsonAsync<GatewayIncomingDespatchPage>(
            account,
            () => new HttpRequestMessage(HttpMethod.Get, path),
            allowNotFound: false,
            cancellationToken);

        var now = _time.GetUtcNow().UtcDateTime;
        var items = (result?.Data?.Items ?? [])
            .Select(d => AydoganGatewayMapper.ToDespatchInboxItem(d, now))
            .OfType<DespatchInboxItem>()
            .ToList();

        return new DespatchInboxPage(items, result?.Data?.NextCursor);
    }

    public Task<DocumentFile> GetDespatchInboxPdfAsync(
        EInvoiceCredentials account,
        Guid ettn,
        CancellationToken cancellationToken) =>
        DownloadFileAsync(
            account,
            $"v1/incoming-dispatch-notes/{ettn}/pdf",
            "application/pdf",
            $"{ettn}.pdf",
            cancellationToken);

    public Task<DocumentFile> GetDespatchInboxUblAsync(
        EInvoiceCredentials account,
        Guid ettn,
        CancellationToken cancellationToken) =>
        DownloadFileAsync(
            account,
            $"v1/incoming-dispatch-notes/{ettn}/ubl",
            "application/xml",
            $"{ettn}.xml",
            cancellationToken);

    public async Task<string?> SendReceiptAdviceAsync(
        EInvoiceCredentials account,
        ReceiptAdvice advice,
        CancellationToken cancellationToken)
    {
        var payload = AydoganGatewayMapper.ToReceiptAdviceRequest(advice);
        var result = await SendJsonAsync<string>(
            account,
            () => CreateJsonPost("v1/incoming-dispatch-notes/receipt-advice", payload),
            allowNotFound: false,
            cancellationToken);

        return result?.Data;
    }

    public async Task<IReadOnlyList<DespatchAnswer>> GetDespatchAnswersAsync(
        EInvoiceCredentials account,
        Guid despatchEttn,
        CancellationToken cancellationToken)
    {
        var result = await SendJsonAsync<IReadOnlyList<GatewayDespatchAnswerInfo>>(
            account,
            () => new HttpRequestMessage(HttpMethod.Get, $"v1/dispatch-notes/{despatchEttn}/answers"),
            allowNotFound: true,
            cancellationToken);

        return result is { Success: true, Data: { } answers }
            ? answers.Select(AydoganGatewayMapper.ToDespatchAnswer).ToList()
            : [];
    }

    private async Task<GatewayAdapterResult> SendResultAsync(
        EInvoiceCredentials account,
        Func<HttpRequestMessage> buildRequest,
        CancellationToken cancellationToken)
    {
        using var response = await SendHttpAsync(account, buildRequest, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = TryDeserialize<GatewayAdapterResult>(body);
            ThrowForError(response.StatusCode, error?.ErrorCode, error?.ErrorMessage, account.Password);
        }

        var result = TryDeserialize<GatewayAdapterResult>(body)
            ?? throw new IntegratorUnavailableException("AydoganGateway beklenmeyen bir yanıt döndürdü.");

        if (!result.Success)
        {
            ThrowForError(response.StatusCode, result.ErrorCode, result.ErrorMessage, account.Password);
        }

        return result;
    }

    private async Task<GatewayAdapterResult<T>?> SendJsonAsync<T>(
        EInvoiceCredentials account,
        Func<HttpRequestMessage> buildRequest,
        bool allowNotFound,
        CancellationToken cancellationToken)
    {
        using var response = await SendHttpAsync(account, buildRequest, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = TryDeserialize<GatewayAdapterResult>(body);
            if (allowNotFound && IsNotFound(response.StatusCode, error?.ErrorCode))
            {
                return null;
            }

            ThrowForError(response.StatusCode, error?.ErrorCode, error?.ErrorMessage, account.Password);
        }

        var result = TryDeserialize<GatewayAdapterResult<T>>(body)
            ?? throw new IntegratorUnavailableException("AydoganGateway beklenmeyen bir yanıt döndürdü.");

        if (!result.Success)
        {
            if (allowNotFound && IsNotFound(response.StatusCode, result.ErrorCode))
            {
                return null;
            }

            ThrowForError(response.StatusCode, result.ErrorCode, result.ErrorMessage, account.Password);
        }

        return result;
    }

    private async Task<DocumentFile> DownloadFileAsync(
        EInvoiceCredentials account,
        string path,
        string defaultContentType,
        string fallbackFileName,
        CancellationToken cancellationToken)
    {
        using var response = await SendHttpAsync(
            account,
            () => new HttpRequestMessage(HttpMethod.Get, path),
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var error = TryDeserialize<GatewayAdapterResult>(body);
            ThrowForError(response.StatusCode, error?.ErrorCode, error?.ErrorMessage, account.Password);
        }

        var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        if (content.Length == 0)
        {
            throw new IntegratorRejectedException("AydoganGateway boş belge döndürdü.");
        }

        var contentType = response.Content.Headers.ContentType?.MediaType ?? defaultContentType;
        var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
            ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
            ?? fallbackFileName;

        return new DocumentFile(content, contentType, fileName);
    }

    private async Task<HttpResponseMessage> SendHttpAsync(
        EInvoiceCredentials account,
        Func<HttpRequestMessage> buildRequest,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(account.Password))
        {
            throw new IntegratorRejectedException("AydoganGateway API anahtarı eksik.");
        }

        using var request = buildRequest();
        request.RequestUri = new Uri(BaseUri(account), request.RequestUri!);
        request.Headers.Add(ApiKeyHeader, account.Password);

        var client = _httpClientFactory.CreateClient(HttpClientName);
        try
        {
            return await client.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new IntegratorUnavailableException("AydoganGateway servisine ulaşılamadı.", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new IntegratorUnavailableException("AydoganGateway isteği zaman aşımına uğradı.", ex);
        }
    }

    private Uri BaseUri(EInvoiceCredentials account)
    {
        var raw = account.IsTestMode ? _options.TestUrl : _options.ProductionUrl;
        return new Uri(raw.EndsWith('/') ? raw : raw + "/");
    }

    private static HttpRequestMessage CreateJsonPost<T>(string path, T payload) =>
        new(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(payload, options: Json)
        };

    private static string FormatUtc(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture);

    private static void EnsureEttnMatches(string? externalId, Guid expectedEttn, string kindLabel)
    {
        if (externalId is { Length: > 0 } && Guid.TryParse(externalId, out var returned) && returned != expectedEttn)
        {
            throw new IntegratorRejectedException($"AydoganGateway {kindLabel} için başka bir ETTN ile yanıt verdi ({externalId}).");
        }
    }

    private static bool IsNotFound(HttpStatusCode statusCode, string? errorCode) =>
        statusCode == HttpStatusCode.NotFound
        || string.Equals(errorCode, "NOT_FOUND", StringComparison.OrdinalIgnoreCase);

    private static void ThrowForError(
        HttpStatusCode statusCode,
        string? errorCode,
        string? errorMessage,
        string apiKey)
    {
        var message = Sanitize(errorMessage, apiKey)
            ?? (errorCode is { Length: > 0 } ? $"AydoganGateway hatası ({errorCode})." : $"AydoganGateway HTTP {(int)statusCode} hatası.");

        var normalizedCode = errorCode?.Trim().ToUpperInvariant();
        var isTransient = normalizedCode switch
        {
            "QUOTA_EXCEEDED" or "ADAPTER_EXCEPTION" or "INTERNAL_ERROR" or "REQUEST_CANCELLED" => true,
            "INVALID_REQUEST"
                or "AUTH_FAILED"
                or "TENANT_NOT_RESOLVED"
                or "FORBIDDEN"
                or "NOT_FOUND"
                or "CREDENTIALS_MISSING"
                or "UNKNOWN_ADAPTER"
                or "NOT_SUPPORTED"
                or "INTEGRATOR_ERROR" => false,
            _ => statusCode is HttpStatusCode.TooManyRequests
                or HttpStatusCode.InternalServerError
                or HttpStatusCode.BadGateway
                or HttpStatusCode.ServiceUnavailable
                or HttpStatusCode.GatewayTimeout
        };

        if (isTransient)
        {
            throw new IntegratorUnavailableException(message);
        }

        throw new IntegratorRejectedException(message);
    }

    private static string? Sanitize(string? message, string apiKey)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return null;
        }

        var trimmed = message.Trim();
        return !string.IsNullOrEmpty(apiKey)
            ? trimmed.Replace(apiKey, "***", StringComparison.Ordinal)
            : trimmed;
    }

    private static T? TryDeserialize<T>(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return default;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(body, Json);
        }
        catch (JsonException)
        {
            return default;
        }
    }
}
