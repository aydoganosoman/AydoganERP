using System.Collections.Concurrent;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AydoganERP.Tests.EInvoice;

/// <summary>
/// Stands in for MySoft's API. What it does with a document depends on the buyer's name, so tests that share
/// one server do not disturb each other:
/// "REDDET" refuses it, "MESGUL" answers 503, "KAYIP" stores it but answers 503 as if the answer was lost.
/// </summary>
public sealed class FakeMySoftServer : HttpMessageHandler
{
    public const string Password = "Fake-Pass-1";
    public const string KnownTaxpayer = "1111111111";

    private readonly ConcurrentDictionary<string, string> _statuses = new();

    public ConcurrentQueue<JsonObject> SentDocuments { get; } = new();
    public ConcurrentQueue<Uri> Requests { get; } = new();
    public int Logins;

    /// <summary>Answers 401 to the next API call, as when a token has been revoked.</summary>
    public bool RevokeTokenOnce;

    public void SetStatus(Guid ettn, string statusText) => _statuses[ettn.ToString()] = statusText;

    public int SendCount(Guid ettn) => SentDocuments.Count(d => d["Ettn"]?.GetValue<string>() == ettn.ToString());

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Enqueue(request.RequestUri!);
        var path = request.RequestUri!.AbsolutePath;

        if (path.EndsWith("/oauth/token"))
        {
            var form = await request.Content!.ReadAsStringAsync(cancellationToken);
            Interlocked.Increment(ref Logins);
            return form.Contains("password=" + Uri.EscapeDataString(Password)) && form.Contains("grant_type=password")
                ? Json(new { access_token = "token-" + Logins, token_type = "bearer", expires_in = 3600 })
                : Json(new { error = "invalid_grant" }, HttpStatusCode.BadRequest);
        }

        if (request.Headers.Authorization?.Parameter?.StartsWith("token-") != true)
        {
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);
        }

        if (RevokeTokenOnce)
        {
            RevokeTokenOnce = false;
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);
        }

        var ettn = System.Web.HttpUtility.ParseQueryString(request.RequestUri.Query)["invoiceETTN"];
        switch (path)
        {
            case "/api/InvoiceOutbox/invoiceOutbox":
            {
                var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!.AsObject();
                var buyer = body["InvoiceAccount"]!["AccountName"]!.GetValue<string>();
                if (buyer.Contains("REDDET"))
                {
                    return Result<object?>(null, false, "Alıcı adresi hatalı.", "E101");
                }

                if (buyer.Contains("MESGUL"))
                {
                    return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
                }

                SentDocuments.Enqueue(body);
                var sentEttn = body["Ettn"]!.GetValue<string>();
                _statuses.TryAdd(sentEttn, "GIBE_GONDERILDI");
                return buyer.Contains("KAYIP") && SendCount(Guid.Parse(sentEttn)) == 1
                    ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                    : Result(new { invoiceId = "ms-" + sentEttn[..8], invoiceETTN = sentEttn, docNo = body["DocNo"]!.GetValue<string>() });
            }
            case "/api/InvoiceOutbox/getInvoiceOutboxStatus":
                return ettn != null && _statuses.TryGetValue(ettn, out var status)
                    ? Result(new { id = 1, invoiceETTN = ettn, invoiceStatusText = status, gibEnvelopeStatusCode = 1300,
                        envelopeStatusText = "Başarıyla tamamlandı", declineReason = status == "RED" ? "Fiyat hatalı" : null })
                    : Result<object?>(null, false, "Belge bulunamadı.", "E404");
            case "/api/InvoiceOutbox/getInvoiceOutboxPdfAsZip":
                return ettn != null && _statuses.ContainsKey(ettn)
                    ? Result(ZipWithPdf(ettn))
                    : Result<object?>(null, false, "Belge bulunamadı.", "E404");
            case "/api/GeneralCard/getGibAccountModel":
                var vkn = System.Web.HttpUtility.ParseQueryString(request.RequestUri.Query)["vknTckn"];
                return vkn == KnownTaxpayer
                    ? Result(new
                    {
                        gibAccountName = "Kayıtlı Mükellef A.Ş.",
                        identifierNumber = vkn,
                        gibAccountAliasList = new object[]
                        {
                            new { alias = "urn:mail:defaultpk@kayitli.com", aliasType = 1, gibDocumentType = 1, aliasDeleteDate = (DateTime?)null },
                            new { alias = "urn:mail:eski@kayitli.com", aliasType = 1, gibDocumentType = 1, aliasDeleteDate = (DateTime?)new DateTime(2024, 1, 1) }
                        }
                    })
                    : Result<object?>(null, false, "Mükellef bulunamadı.", "E404");
            default:
                return new HttpResponseMessage(HttpStatusCode.NotFound);
        }
    }

    public static byte[] Pdf(string ettn) => Encoding.ASCII.GetBytes("%PDF-1.4 " + ettn);

    private static byte[] ZipWithPdf(string ettn)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var entry = zip.CreateEntry(ettn + ".pdf").Open();
            entry.Write(Pdf(ettn));
        }

        return buffer.ToArray();
    }

    private static HttpResponseMessage Result<T>(T data, bool succeed = true, string? message = null, string? errorCode = null) =>
        Json(new { data, succeed, message, errorCode, afterValue = 0 });

    private static HttpResponseMessage Json(object body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };
}

/// <summary>Hands out clients over one shared handler, like the real factory does over a pooled one.</summary>
public sealed class FakeHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
{
    public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
}
