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
    private readonly ConcurrentDictionary<string, string> _usernames = new();

    /// <summary>Received invoices, by username; statuses are MySoft's words, e.g. YANIT_BEKLENIYOR.</summary>
    public FakeInbox Inbox { get; } = new();

    /// <summary>Received despatches, by username; statuses are MySoft's words.</summary>
    public FakeInbox Despatches { get; } = new();

    /// <summary>Receipt advices as posted to the receipt outbox.</summary>
    public ConcurrentQueue<JsonObject> ReceiptAdvices { get; } = new();

    /// <summary>The inbox list requests received, as sent.</summary>
    public ConcurrentQueue<JsonObject> InboxQueries { get; } = new();

    public ConcurrentQueue<JsonObject> SentDocuments { get; } = new();

    /// <summary>Despatch advices as posted to the despatch outbox.</summary>
    public ConcurrentQueue<JsonObject> SentDespatches { get; } = new();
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
            var login = Interlocked.Increment(ref Logins);
            var fields = System.Web.HttpUtility.ParseQueryString(form);
            if (fields["grant_type"] == "password")
            {
                return Json(new { error = "unsupported_grant_type",
                    error_description = "grant_type = password kullanıma kapatılmıştır. grant_type = client_credentials yapısı kullanılmalıdır." },
                    HttpStatusCode.BadRequest);
            }

            if (fields["grant_type"] != "client_credentials" || fields["client_secret"] != Password)
            {
                return Json(new { error = "invalid_client" }, HttpStatusCode.BadRequest);
            }

            var token = "token-" + login;
            _usernames[token] = fields["client_id"] ?? "";
            return Json(new { access_token = token, token_type = "bearer", expires_in = 3600 });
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
        var username = _usernames.GetValueOrDefault(request.Headers.Authorization.Parameter!) ?? "";
        var received = Guid.TryParse(ettn, out var receivedEttn) ? Inbox.Find(username, receivedEttn) : null;
        switch (path)
        {
            case "/api/InvoiceInbox/getInvoiceInboxWithHeaderInfoListForPeriod":
            {
                var query = JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!.AsObject();
                InboxQueries.Enqueue(query);
                var from = DateOnly.Parse(query["StartDate"]!.GetValue<string>());
                var to = DateOnly.Parse(query["EndDate"]!.GetValue<string>());
                var after = query["AfterValue"]!.GetValue<long>();
                var limit = query["Limit"]!.GetValue<int>();
                var rows = Inbox.Of(username)
                    .Where(i => i.Id > after && DateOnly.FromDateTime(i.ReceivedAt.AddHours(3)) is var day && day >= from && day <= to)
                    .Take(limit)
                    .Select(i => new
                    {
                        id = i.Id, profile = i.Profile, invoiceStatusText = i.Status, invoiceType = "SATIS", ettn = i.Ettn.ToString(),
                        docNo = i.Number, docDate = i.IssueDate.ToString("yyyy-MM-dd") + "T00:00:00", pkAlias = "urn:mail:defaultpk@firma.com",
                        gbAlias = "urn:mail:defaultgb@satici.com", vknTckn = i.SenderTaxNumber, accountName = i.SenderName,
                        lineExtensionAmount = i.TaxExclusiveAmount, taxExclusiveAmount = i.TaxExclusiveAmount,
                        taxInclusiveAmount = i.PayableAmount, payableRoundingAmount = 0m, payableAmount = i.PayableAmount,
                        allowanceTotalAmount = 0m, taxTotalTra = i.TaxTotal, currencyCode = i.Currency, currencyRate = 1m,
                        createDate = i.ReceivedAt.AddHours(3).ToString("yyyy-MM-dd'T'HH:mm:ss"), referanceKey = (string?)null
                    })
                    .ToList();
                return Result(rows);
            }
            case "/api/InvoiceInbox/getInvoiceInboxStatus":
                return received is null
                    ? Result<object?>(null, false, "Belge bulunamadı.", "E404")
                    : Result(new { id = received.Id, invoiceETTN = ettn, docNo = received.Number, invoiceStatusText = received.Status,
                        envelopeStatusCode = 1300, envelopeStatusText = "Başarıyla tamamlandı", eDocumentType = 1 });
            case "/api/InvoiceInbox/getInvoiceInboxPdfAsZip":
                return received is null ? Result<object?>(null, false, "Belge bulunamadı.", "E404") : Result(ZipWithPdf(ettn!));
            case "/api/InvoiceInbox/getInvoiceInboxUBLXMLWithEnvelopeInfoAsZip":
                return received is { Xml: { } xml }
                    ? Result(new { envelopeIdentifier = Guid.NewGuid(), envelopeStatusCode = 1300, invoiceTypeStrAsZip = Zip(ettn + ".xml", xml) })
                    : Result<object?>(null, false, "Belge bulunamadı.", "E404");
            case "/api/InvoiceInbox/acceptInvoice":
            case "/api/InvoiceInbox/denyInvoice":
            {
                if (received is not { Status: "YANIT_BEKLENIYOR" })
                {
                    return Result(false, false, "Fatura yanıt beklemiyor.", "E409");
                }

                var accept = path.EndsWith("acceptInvoice");
                received.Answer = accept ? "KABUL" : "RED";
                received.Reason = System.Web.HttpUtility.ParseQueryString(request.RequestUri.Query)["rejectReason"];
                received.Status = accept ? "KABUL_KUYRUGUNDA" : "RED_KUYRUGUNDA";
                return Result(true);
            }
            case "/api/InvoiceInbox/invoiceInboxSavedByCustomer":
                if (received is not null)
                {
                    received.Taken = true;
                }

                return Result(received is not null);
            case "/api/InvoiceOutbox/cancelEArchiveInvoice":
                var cancelled = System.Web.HttpUtility.ParseQueryString(request.RequestUri.Query)["invoiceETTN"]!;
                var known = _statuses.ContainsKey(cancelled);
                if (known)
                {
                    _statuses[cancelled] = "IPTAL_EDILDI";
                }

                return Result(known, known, known ? null : "Fatura bulunamadı.", known ? null : "E404");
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
                    : Result(new { invoiceId = 7_000_000L + SentDocuments.Count, invoiceETTN = sentEttn, docNo = body["DocNo"]!.GetValue<string>() });
            }
            case "/api/DespatchInbox/getDespatchInboxWithHeaderInfoListForPeriod":
            {
                var query = JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!.AsObject();
                var from = DateOnly.Parse(query["StartDate"]!.GetValue<string>());
                var to = DateOnly.Parse(query["EndDate"]!.GetValue<string>());
                var after = query["AfterValue"]!.GetValue<long>();
                var rows = Despatches.Of(username)
                    .Where(d => d.Id > after && DateOnly.FromDateTime(d.ReceivedAt.AddHours(3)) is var day && day >= from && day <= to)
                    .Take(query["Limit"]!.GetValue<int>())
                    .Select(d => new
                    {
                        id = d.Id, eDespatchType = "SEVK", despatchStatusText = d.Status, ettn = d.Ettn.ToString(), docNo = d.Number,
                        docDate = d.IssueDate.ToString("yyyy-MM-dd") + "T00:00:00", vknTckn = d.SenderTaxNumber, accountName = d.SenderName,
                        createDate = d.ReceivedAt.AddHours(3).ToString("yyyy-MM-dd'T'HH:mm:ss")
                    })
                    .ToList();
                return Result(rows);
            }
            case "/api/DespatchInbox/getDespatchInboxPdfAsZip":
            case "/api/DespatchInbox/getDespatchInboxUBLXMLWithEnvelopeInfoAsZip":
            {
                var despatchEttn = System.Web.HttpUtility.ParseQueryString(request.RequestUri.Query)["despatchETTN"];
                var despatch = Guid.TryParse(despatchEttn, out var id) ? Despatches.Find(username, id) : null;
                if (despatch is null)
                {
                    return Result<object?>(null, false, "Belge bulunamadı.", "E404");
                }

                return path.EndsWith("PdfAsZip")
                    ? Result(ZipWithPdf(despatchEttn!))
                    : Result(new { envelopeIdentifier = Guid.NewGuid(), despatchAdviceTypeStrAsZip = Zip(despatchEttn + ".xml", despatch.Xml!) });
            }
            case "/api/ReceiptOutbox/receiptOutbox":
            {
                var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!.AsObject();
                var despatch = Despatches.Find(username, Guid.Parse(body["DespatchEttn"]!.GetValue<string>()));
                if (despatch is null || despatch.Answer is not null)
                {
                    return Result<object?>(null, false, "İrsaliye yanıtlanamaz.", "E400");
                }

                ReceiptAdvices.Enqueue(body);
                despatch.Answer = "receipt";
                despatch.Status = "YANITLANDI";
                return Result(new { receiptETTN = body["Ettn"]!.GetValue<string>(), docNo = "IYN2026000000001" });
            }
            case "/api/DespatchOutbox/despatchOutbox":
            {
                var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!.AsObject();
                if (body["DeliveryAccount"]!["AccountName"]!.GetValue<string>().Contains("REDDET"))
                {
                    return Result<object?>(null, false, "Alıcı irsaliye adresi hatalı.", "E101");
                }

                SentDespatches.Enqueue(body);
                var sentEttn = body["Ettn"]!.GetValue<string>();
                _statuses.TryAdd(sentEttn, "GIBE_GONDERILDI");
                return Result(new { despatchETTN = sentEttn, docNo = body["DocNo"]!.GetValue<string>() });
            }
            case "/api/DespatchOutbox/getDespatchOutboxStatus":
            {
                var despatchEttn = System.Web.HttpUtility.ParseQueryString(request.RequestUri.Query)["despatchETTN"];
                return despatchEttn != null && _statuses.TryGetValue(despatchEttn, out var despatchStatus)
                    ? Result(new { id = 1, despatchETTN = despatchEttn, despatchStatusText = despatchStatus, envelopeStatusCode = 1300,
                        envelopeStatusText = "Başarıyla tamamlandı" })
                    : Result<object?>(null, false, "Belge bulunamadı.", "E404");
            }
            case "/api/DespatchOutbox/getDespatchOutboxPdfAsZip":
            {
                var despatchEttn = System.Web.HttpUtility.ParseQueryString(request.RequestUri.Query)["despatchETTN"];
                return despatchEttn != null && _statuses.ContainsKey(despatchEttn)
                    ? Result(ZipWithPdf(despatchEttn))
                    : Result<object?>(null, false, "Belge bulunamadı.", "E404");
            }
            case "/api/InvoiceOutbox/getInvoiceOutboxStatus":
                return ettn != null && _statuses.TryGetValue(ettn, out var status)
                    ? Result(new { id = 1, invoiceETTN = ettn, invoiceStatusText = status, envelopeStatusCode = 1300,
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
                            new { alias = "urn:mail:defaultgb@kayitli.com", aliasType = 2, gibDocumentType = 1, aliasDeleteDate = (DateTime?)null },
                            new { alias = "urn:mail:irsaliyepk@kayitli.com", aliasType = 1, gibDocumentType = 2, aliasDeleteDate = (DateTime?)null },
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
        return Zip(ettn + ".pdf", Pdf(ettn));
    }

    private static byte[] Zip(string name, byte[] content)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var entry = zip.CreateEntry(name).Open();
            entry.Write(content);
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
