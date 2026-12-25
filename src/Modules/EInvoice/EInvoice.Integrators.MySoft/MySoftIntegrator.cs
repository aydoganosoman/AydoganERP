using System.Globalization;
using System.Collections.Concurrent;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EInvoice.Abstractions;
using Finance.Contracts;
using Microsoft.Extensions.Options;
using TenantManagement.Contracts;
using EInvoice.Abstractions.Enums;
using Finance.Contracts.Enums;

namespace EInvoice.Integrators.MySoft;

public class MySoftOptions
{
    public const string Section = "EInvoice:Integrators:MySoft";

    public string ProductionUrl { get; set; } = "https://edocumentapi.mysoft.com.tr/";
    public string TestUrl { get; set; } = "https://edocumentapi.mytest.tr/";
}

/// <summary>
/// MySoft's e-document REST API. Tokens are cached per account and password until shortly before they expire.
/// Neither the password nor the token is ever put in an exception message or a log.
/// </summary>
public class MySoftIntegrator : IEInvoiceIntegrator
{
    public const string Key = "mysoft";
    public const string HttpClientName = "mysoft";

    private static readonly TimeSpan TokenSafetyMargin = TimeSpan.FromMinutes(1);
    /// <summary>Answers are read without regard to case.</summary>
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Requests keep the API's own property names, as its documentation shows them.</summary>
    private static readonly JsonSerializerOptions RequestJson = new();

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly MySoftOptions _options;
    private readonly TimeProvider _time;
    private readonly ConcurrentDictionary<string, (string Token, DateTimeOffset ExpiresAt)> _tokens = new();

    public MySoftIntegrator(IHttpClientFactory httpClientFactory, IOptions<MySoftOptions> options, TimeProvider time)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _time = time;
    }

    public string ProviderKey => Key;

    public async Task CancelEArchiveAsync(EInvoiceCredentials account, Guid ettn, DateTime cancelledAtUtc,
        CancellationToken cancellationToken)
    {
        // Turkey keeps UTC+3 all year. PORTAL: cancelled by the issuer through the integrator.
        var date = cancelledAtUtc.AddHours(3).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        var path = $"api/InvoiceOutbox/cancelEArchiveInvoice?invoiceETTN={ettn}&cancelDate={Uri.EscapeDataString(date)}&cancelType=PORTAL";
        var result = await SendAsync<bool>(account, () => new HttpRequestMessage(HttpMethod.Get, path), cancellationToken);

        if (!result.Succeed || !result.Data)
        {
            throw new IntegratorRejectedException(Describe(result, "MySoft e-arşiv faturayı iptal etmedi."));
        }
    }

    public async Task<SendResult> SendAsync(EInvoiceCredentials account, InvoiceDocument document, SellerParty seller,
        CancellationToken cancellationToken)
    {
        var request = MySoftMapper.ToRequest(document, account.ConnectorGuid, seller.TaxNumber);
        var result = await SendAsync<MySoftSendResult>(account,
            () => new HttpRequestMessage(HttpMethod.Post, "api/InvoiceOutbox/invoiceOutbox") { Content = JsonContent.Create(request, options: RequestJson) },
            cancellationToken);

        if (!result.Succeed)
        {
            throw new IntegratorRejectedException(Describe(result, "MySoft belgeyi reddetti."));
        }

        // The number and ETTN are ours; an integrator that answers with others has not sent this document.
        if (result.Data?.InvoiceETTN is { } ettn && Guid.TryParse(ettn, out var returned) && returned != document.Ettn)
        {
            throw new IntegratorRejectedException($"MySoft başka bir ETTN ile yanıt verdi ({ettn}).");
        }

        return new SendResult(result.Data?.InvoiceId, result.Message);
    }

    public async Task<SendResult> SendDespatchAsync(EInvoiceCredentials account, DespatchDocument document, SellerParty seller,
        CancellationToken cancellationToken)
    {
        var request = MySoftMapper.ToDespatchRequest(document, account.ConnectorGuid, seller.TaxNumber);
        var result = await SendAsync<MySoftDespatchSendResult>(account,
            () => new HttpRequestMessage(HttpMethod.Post, "api/DespatchOutbox/despatchOutbox") { Content = JsonContent.Create(request, options: RequestJson) },
            cancellationToken);

        if (!result.Succeed)
        {
            throw new IntegratorRejectedException(Describe(result, "MySoft irsaliyeyi reddetti."));
        }

        if (result.Data?.DespatchETTN is { } ettn && Guid.TryParse(ettn, out var returned) && returned != document.Ettn)
        {
            throw new IntegratorRejectedException($"MySoft başka bir ETTN ile yanıt verdi ({ettn}).");
        }

        return new SendResult(result.Data?.DespatchETTN, result.Message);
    }

    public async Task<DocumentStatus?> GetStatusAsync(EInvoiceCredentials account, Guid ettn, EDocumentKind kind,
        CancellationToken cancellationToken)
    {
        if (kind == EDocumentKind.EDespatch)
        {
            var despatch = await SendAsync<MySoftDespatchStatus>(account,
                () => new HttpRequestMessage(HttpMethod.Get, $"api/DespatchOutbox/getDespatchOutboxStatus?despatchETTN={ettn}"),
                cancellationToken);
            return despatch is { Succeed: true, Data: { } despatchStatus } ? MySoftMapper.ToDespatchStatus(despatchStatus) : null;
        }

        var result = await SendAsync<MySoftStatus>(account,
            () => new HttpRequestMessage(HttpMethod.Get, $"api/InvoiceOutbox/getInvoiceOutboxStatus?invoiceETTN={ettn}"),
            cancellationToken);

        return result is { Succeed: true, Data: { } status } ? MySoftMapper.ToStatus(status, kind) : null;
    }

    public async Task<DocumentFile> GetPdfAsync(EInvoiceCredentials account, Guid ettn, EDocumentKind kind,
        CancellationToken cancellationToken)
    {
        var path = kind == EDocumentKind.EDespatch
            ? $"api/DespatchOutbox/getDespatchOutboxPdfAsZip?despatchETTN={ettn}"
            : $"api/InvoiceOutbox/getInvoiceOutboxPdfAsZip?invoiceETTN={ettn}";
        var result = await SendAsync<byte[]>(account, () => new HttpRequestMessage(HttpMethod.Get, path), cancellationToken);

        if (result is not { Succeed: true, Data.Length: > 0 })
        {
            throw new IntegratorRejectedException(Describe(result, "MySoft'ta bu belgenin PDF'i yok."));
        }

        return new DocumentFile(Extract(result.Data, ".pdf", "MySoft'un arşivinde PDF yok."), "application/pdf", $"{ettn}.pdf");
    }

    public async Task<TaxpayerInfo?> FindTaxpayerAsync(EInvoiceCredentials account, string taxNumber, CancellationToken cancellationToken)
    {
        var result = await SendAsync<MySoftGibAccount>(account,
            () => new HttpRequestMessage(HttpMethod.Get, $"api/GeneralCard/getGibAccountModel?vknTckn={Uri.EscapeDataString(taxNumber)}"),
            cancellationToken);

        if (result is not { Succeed: true, Data.IdentifierNumber: not null })
        {
            return null;
        }

        // AliasType 1 is a post box (PK), 2 a sender unit; GibDocumentType 1 is invoices, 2 despatches.
        List<string> PostBoxes(int documentType) => (result.Data.GibAccountAliasList ?? [])
            .Where(a => a.AliasType == 1 && a.GibDocumentType == documentType
                        && a.AliasDeleteDate is null && !string.IsNullOrWhiteSpace(a.Alias))
            .Select(a => a.Alias!)
            .Distinct()
            .ToList();
        return new TaxpayerInfo(result.Data.IdentifierNumber, result.Data.GibAccountName ?? "", PostBoxes(1), PostBoxes(2));
    }

    internal const int InboxPageSize = 100;

    /// <summary>
    /// Pages by MySoft's own ids: each page asks for those after the last id read. MySoft's period is whole days
    /// of receipt; the caller's overlap absorbs the rounding.
    /// </summary>
    public async Task<InboxPage> ListInboxAsync(EInvoiceCredentials account, InboxQuery query, CancellationToken cancellationToken)
    {
        var after = query.Cursor is { } cursor ? long.Parse(cursor, System.Globalization.CultureInfo.InvariantCulture) : 0;
        var request = new MySoftInboxQuery(MySoftMapper.TurkeyDate(query.ReceivedFrom), MySoftMapper.TurkeyDate(query.ReceivedTo),
            null, false, 0, after, InboxPageSize, query.CompanyTaxNumber);
        var result = await SendAsync<List<MySoftInboxItem>>(account,
            () => new HttpRequestMessage(HttpMethod.Post, "api/InvoiceInbox/getInvoiceInboxWithHeaderInfoListForPeriod")
            {
                Content = JsonContent.Create(request, options: RequestJson)
            },
            cancellationToken);

        if (!result.Succeed)
        {
            throw new IntegratorRejectedException(Describe(result, "MySoft gelen kutusunu listelemedi."));
        }

        var rows = result.Data ?? [];
        var items = rows.Select(MySoftMapper.ToInboxItem).ToList();
        return new InboxPage(items, rows.Count >= InboxPageSize
            ? rows.Max(r => r.Id).ToString(System.Globalization.CultureInfo.InvariantCulture)
            : null);
    }

    public async Task<InboxStatus?> GetInboxStatusAsync(EInvoiceCredentials account, Guid ettn, CancellationToken cancellationToken)
    {
        var result = await SendAsync<MySoftInboxStatus>(account,
            () => new HttpRequestMessage(HttpMethod.Get, $"api/InvoiceInbox/getInvoiceInboxStatus?invoiceETTN={ettn}"),
            cancellationToken);

        return result is { Succeed: true, Data: { } status }
            ? MySoftMapper.ToInboxStatus(status.InvoiceStatusText, status.EnvelopeStatusText)
            : null;
    }

    public async Task<DocumentFile> GetInboxPdfAsync(EInvoiceCredentials account, Guid ettn, CancellationToken cancellationToken)
    {
        var result = await SendAsync<byte[]>(account,
            () => new HttpRequestMessage(HttpMethod.Get, $"api/InvoiceInbox/getInvoiceInboxPdfAsZip?invoiceETTN={ettn}"),
            cancellationToken);

        if (result is not { Succeed: true, Data.Length: > 0 })
        {
            throw new IntegratorRejectedException(Describe(result, "MySoft'ta bu faturanın PDF'i yok."));
        }

        return new DocumentFile(Extract(result.Data, ".pdf", "MySoft'un arşivinde PDF yok."), "application/pdf", $"{ettn}.pdf");
    }

    public async Task<DocumentFile> GetInboxUblAsync(EInvoiceCredentials account, Guid ettn, CancellationToken cancellationToken)
    {
        var result = await SendAsync<MySoftInboxUbl>(account,
            () => new HttpRequestMessage(HttpMethod.Get, $"api/InvoiceInbox/getInvoiceInboxUBLXMLWithEnvelopeInfoAsZip?invoiceETTN={ettn}"),
            cancellationToken);

        if (result is not { Succeed: true, Data.InvoiceTypeStrAsZip.Length: > 0 })
        {
            throw new IntegratorRejectedException(Describe(result, "MySoft'ta bu faturanın XML'i yok."));
        }

        return new DocumentFile(Extract(result.Data.InvoiceTypeStrAsZip, ".xml", "MySoft'un arşivinde XML yok."),
            "application/xml", $"{ettn}.xml");
    }

    public async Task AnswerInboxAsync(EInvoiceCredentials account, Guid ettn, InboxAnswer answer, string? reason,
        CancellationToken cancellationToken)
    {
        var path = answer == InboxAnswer.Accept
            ? $"api/InvoiceInbox/acceptInvoice?invoiceETTN={ettn}"
            : $"api/InvoiceInbox/denyInvoice?invoiceETTN={ettn}&rejectReason={Uri.EscapeDataString(reason?.Trim() ?? "")}";
        var result = await SendAsync<bool>(account, () => new HttpRequestMessage(HttpMethod.Get, path), cancellationToken);

        if (!result.Succeed || !result.Data)
        {
            throw new IntegratorRejectedException(Describe(result, "MySoft yanıtı almadı."));
        }
    }

    public async Task<DespatchInboxPage> ListDespatchInboxAsync(EInvoiceCredentials account, InboxQuery query,
        CancellationToken cancellationToken)
    {
        var after = query.Cursor is { } cursor ? long.Parse(cursor, System.Globalization.CultureInfo.InvariantCulture) : 0;
        var request = new MySoftDespatchInboxQuery(MySoftMapper.TurkeyDate(query.ReceivedFrom), MySoftMapper.TurkeyDate(query.ReceivedTo),
            null, false, after, InboxPageSize, query.CompanyTaxNumber);
        var result = await SendAsync<List<MySoftDespatchInboxItem>>(account,
            () => new HttpRequestMessage(HttpMethod.Post, "api/DespatchInbox/getDespatchInboxWithHeaderInfoListForPeriod")
            {
                Content = JsonContent.Create(request, options: RequestJson)
            },
            cancellationToken);
        if (!result.Succeed)
        {
            throw new IntegratorRejectedException(Describe(result, "MySoft gelen irsaliye kutusunu listelemedi."));
        }

        var rows = result.Data ?? [];
        return new DespatchInboxPage(rows.Select(MySoftMapper.ToDespatchInboxItem).ToList(), rows.Count >= InboxPageSize
            ? rows.Max(r => r.Id).ToString(System.Globalization.CultureInfo.InvariantCulture)
            : null);
    }

    public async Task<DocumentFile> GetDespatchInboxPdfAsync(EInvoiceCredentials account, Guid ettn, CancellationToken cancellationToken)
    {
        var result = await SendAsync<byte[]>(account,
            () => new HttpRequestMessage(HttpMethod.Get, $"api/DespatchInbox/getDespatchInboxPdfAsZip?despatchETTN={ettn}"),
            cancellationToken);
        if (result is not { Succeed: true, Data.Length: > 0 })
        {
            throw new IntegratorRejectedException(Describe(result, "MySoft'ta bu irsaliyenin PDF'i yok."));
        }

        return new DocumentFile(Extract(result.Data, ".pdf", "MySoft'un arşivinde PDF yok."), "application/pdf", $"{ettn}.pdf");
    }

    public async Task<DocumentFile> GetDespatchInboxUblAsync(EInvoiceCredentials account, Guid ettn, CancellationToken cancellationToken)
    {
        var result = await SendAsync<MySoftDespatchInboxUbl>(account,
            () => new HttpRequestMessage(HttpMethod.Get, $"api/DespatchInbox/getDespatchInboxUBLXMLWithEnvelopeInfoAsZip?despatchETTN={ettn}"),
            cancellationToken);
        if (result is not { Succeed: true, Data.DespatchAdviceTypeStrAsZip.Length: > 0 })
        {
            throw new IntegratorRejectedException(Describe(result, "MySoft'ta bu irsaliyenin XML'i yok."));
        }

        return new DocumentFile(Extract(result.Data.DespatchAdviceTypeStrAsZip, ".xml", "MySoft'un arşivinde XML yok."),
            "application/xml", $"{ettn}.xml");
    }

    public async Task<string?> SendReceiptAdviceAsync(EInvoiceCredentials account, ReceiptAdvice advice, CancellationToken cancellationToken)
    {
        var request = MySoftMapper.ToReceiptRequest(advice);
        var result = await SendAsync<MySoftReceiptResult>(account,
            () => new HttpRequestMessage(HttpMethod.Post, "api/ReceiptOutbox/receiptOutbox") { Content = JsonContent.Create(request, options: RequestJson) },
            cancellationToken);
        if (!result.Succeed)
        {
            throw new IntegratorRejectedException(Describe(result, "MySoft irsaliye yanıtını reddetti."));
        }

        return result.Data?.DocNo ?? result.Data?.ReceiptETTN;
    }

    /// <summary>MySoft takes one invoice per call.</summary>
    public async Task MarkInboxTakenAsync(EInvoiceCredentials account, IReadOnlyCollection<Guid> ettns,
        CancellationToken cancellationToken)
    {
        foreach (var ettn in ettns)
        {
            var result = await SendAsync<bool>(account,
                () => new HttpRequestMessage(HttpMethod.Get, $"api/InvoiceInbox/invoiceInboxSavedByCustomer?invoiceETTN={ettn}"),
                cancellationToken);
            if (!result.Succeed)
            {
                throw new IntegratorRejectedException(Describe(result, "MySoft faturayı alındı olarak işaretlemedi."));
            }
        }
    }

    /// <summary>Calls the API with a cached token, logging in again once if the token was refused.</summary>
    private async Task<MySoftResult<T>> SendAsync<T>(EInvoiceCredentials account, Func<HttpRequestMessage> createRequest,
        CancellationToken cancellationToken)
    {
        var client = CreateClient(account);
        for (var attempt = 0; ; attempt++)
        {
            var token = await GetTokenAsync(client, account, cancellationToken);
            using var request = createRequest();
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await SendOrThrowAsync(client, request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.Unauthorized && attempt == 0)
            {
                _tokens.TryRemove(TokenKey(client, account), out _);
                continue;
            }

            return await ReadResultAsync<T>(response, cancellationToken);
        }
    }

    /// <summary>
    /// MySoft's own words for a refused login (OAuth's error_description), with the username and password taken out
    /// should it echo them. Null when it gives none.
    /// </summary>
    private static async Task<string?> LoginRefusalAsync(HttpResponseMessage response, EInvoiceCredentials account,
        CancellationToken cancellationToken)
    {
        try
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            string? text;
            try
            {
                using var json = System.Text.Json.JsonDocument.Parse(body);
                text = json.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object ? body
                    : json.RootElement.TryGetProperty("error_description", out var description) ? description.GetString()
                    : json.RootElement.TryGetProperty("error", out var error) ? error.GetString()
                    : json.RootElement.TryGetProperty("message", out var message) ? message.GetString()
                    : json.RootElement.TryGetProperty("Message", out var upper) ? upper.GetString()
                    : body;
            }
            catch (System.Text.Json.JsonException)
            {
                // Not JSON, an error page for instance: its text is still MySoft's answer.
                text = body;
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            foreach (var secret in new[] { account.Password, account.Username }.Where(v => !string.IsNullOrEmpty(v)))
            {
                text = text.Replace(secret, "***", StringComparison.OrdinalIgnoreCase);
            }

            return text.Length > 200 ? text[..200] : text.Trim();
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            return null;
        }
    }

    private async Task<string> GetTokenAsync(HttpClient client, EInvoiceCredentials account, CancellationToken cancellationToken)
    {
        var key = TokenKey(client, account);
        if (_tokens.TryGetValue(key, out var cached) && cached.ExpiresAt > _time.GetUtcNow())
        {
            return cached.Token;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "oauth/token")
        {
            // MySoft closed the password grant ("grant_type = password kullanıma kapatılmıştır"); the account's
            // username and password go as the client's id and secret.
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = account.Username,
                ["client_secret"] = account.Password
            })
        };

        using var response = await SendOrThrowAsync(client, request, cancellationToken);
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            var reason = await LoginRefusalAsync(response, account, cancellationToken);
            throw new IntegratorRejectedException("MySoft firmanın e-fatura kullanıcı adını ya da şifresini reddetti"
                                                  + (reason is null ? "." : $": {reason}"));
        }

        if (!response.IsSuccessStatusCode)
        {
            var reason = await LoginRefusalAsync(response, account, cancellationToken);
            throw new IntegratorUnavailableException($"MySoft girişi {(int)response.StatusCode} koduyla yanıt verdi"
                                                     + (reason is null ? "." : $": {reason}"));
        }

        var token = await response.Content.ReadFromJsonAsync<MySoftToken>(Json, cancellationToken);
        if (string.IsNullOrEmpty(token?.AccessToken))
        {
            throw new IntegratorUnavailableException("MySoft girişi anahtar (token) olmadan yanıt verdi.");
        }

        var expiresAt = _time.GetUtcNow() + TimeSpan.FromSeconds(Math.Max(token.ExpiresIn, 0)) - TokenSafetyMargin;
        _tokens[key] = (token.AccessToken, expiresAt);
        return token.AccessToken;
    }

    private static async Task<HttpResponseMessage> SendOrThrowAsync(HttpClient client, HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        try
        {
            return await client.SendAsync(request, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException
                                          && !cancellationToken.IsCancellationRequested)
        {
            throw new IntegratorUnavailableException("MySoft'a ulaşılamadı.", exception);
        }
    }

    /// <summary>MySoft wraps answers, including refusals, in its result envelope; server errors have none.</summary>
    private static async Task<MySoftResult<T>> ReadResultAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if ((int)response.StatusCode >= 500 || response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            throw new IntegratorUnavailableException($"MySoft {(int)response.StatusCode} koduyla yanıt verdi.");
        }

        try
        {
            return await response.Content.ReadFromJsonAsync<MySoftResult<T>>(Json, cancellationToken)
                   ?? throw new JsonException("Empty answer.");
        }
        catch (JsonException exception)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new IntegratorRejectedException($"MySoft {(int)response.StatusCode} koduyla yanıt verdi.");
            }

            throw new IntegratorUnavailableException("MySoft'un yanıtı okunamadı.", exception);
        }
    }

    /// <summary>The PDF comes zipped; an unzipped answer is taken as it is.</summary>
    /// <summary>Largest file taken out of an archive; a real invoice is far smaller.</summary>
    private const int MaxExtractedBytes = 20 * 1024 * 1024;

    /// <summary>MySoft zips its files; one that is not a zip is taken as the file itself.</summary>
    private static byte[] Extract(byte[] content, string extension, string missing)
    {
        if (content.Length < 4 || content[0] != 'P' || content[1] != 'K')
        {
            return content;
        }

        using var archive = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read);
        var entry = archive.Entries.FirstOrDefault(e => e.FullName.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            ?? throw new IntegratorRejectedException(missing);
        using var stream = entry.Open();
        using var file = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            if (file.Length + read > MaxExtractedBytes)
            {
                throw new IntegratorRejectedException("MySoft'un arşivindeki dosya bir fatura olamayacak kadar büyük.");
            }
            file.Write(buffer, 0, read);
        }
        return file.ToArray();
    }

    private HttpClient CreateClient(EInvoiceCredentials account)
    {
        var client = _httpClientFactory.CreateClient(HttpClientName);
        client.BaseAddress = new Uri(account.IsTestMode ? _options.TestUrl : _options.ProductionUrl);
        return client;
    }

    /// <summary>
    /// A token is only reused by a caller that could have obtained it: the key holds the password's hash,
    /// so a wrong password never rides on another company's login.
    /// </summary>
    private static string TokenKey(HttpClient client, EInvoiceCredentials account)
    {
        var secret = SHA256.HashData(Encoding.UTF8.GetBytes(account.Username + "\n" + account.Password));
        return $"{client.BaseAddress}|{account.Username}|{Convert.ToHexString(secret)}";
    }

    private static string Describe<T>(MySoftResult<T> result, string fallback) =>
        string.IsNullOrWhiteSpace(result.Message)
            ? fallback
            : string.IsNullOrWhiteSpace(result.ErrorCode) ? result.Message : $"{result.Message} ({result.ErrorCode})";
}
