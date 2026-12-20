using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Xml.Linq;
using System.Xml.Schema;

namespace AydoganERP.Tests.EInvoice.Bien;

/// <summary>
/// Stands in for Bien's SOAP service. Every request body is checked against the schemas of Bien's published
/// service description, so an element out of order fails the test as it would be dropped by Bien. What it does
/// with a document depends on the buyer's name: "REDDET" refuses it, "MESGUL" answers 503, "KAYIP" stores it but
/// answers 503 as if the answer was lost, "BASKA" answers with another ETTN.
/// </summary>
public sealed class FakeBienServer : HttpMessageHandler
{
    public const string Username = "entegrator";
    public const string Password = "Fake-Bien-Pass-1";
    public const string KnownTaxpayer = "1111111111";

    private static readonly XNamespace Soap = "http://schemas.xmlsoap.org/soap/envelope/";
    private static readonly XNamespace Tns = "http://tempuri.org/";
    private static readonly XNamespace Wsse = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    private static readonly Lazy<XmlSchemaSet> Schemas = new(() => LoadSchemas("BienIntegration.wsdl"));
    private static readonly Lazy<XmlSchemaSet> DespatchSchemas = new(() => LoadSchemas("BienDespatchIntegration.wsdl"));
    private static readonly XNamespace DespatchAdvice = "urn:oasis:names:specification:ubl:schema:xsd:DespatchAdvice-2";

    /// <summary>DespatchInfo elements as received by the DespatchIntegration service.</summary>
    public ConcurrentQueue<XElement> SentDespatches { get; } = new();

    public static XElement DespatchUbl(XElement despatchInfo) => despatchInfo.Element(DespatchAdvice + "DespatchAdvice")!;

    private readonly ConcurrentDictionary<Guid, string> _statuses = new();

    /// <summary>InvoiceInfo elements as received.</summary>
    public ConcurrentQueue<XElement> SentInvoices { get; } = new();
    public ConcurrentQueue<Uri> Requests { get; } = new();
    public ConcurrentQueue<XDocument> Envelopes { get; } = new();

    /// <summary>E-archive cancellations as received: the invoice id and the cancel date as written.</summary>
    public ConcurrentQueue<(string InvoiceId, string CancelDate)> Cancellations { get; } = new();

    /// <summary>Schema errors of the requests received; a test that sends something asserts it stays empty.</summary>
    public ConcurrentQueue<string> SchemaErrors { get; } = new();

    /// <summary>Received invoices, by username; statuses are Bien's InvoiceStatus words.</summary>
    public FakeInbox Inbox { get; } = new();

    /// <summary>Received despatches, by username; statuses are Bien's DespatchStatus words.</summary>
    public FakeInbox Despatches { get; } = new();

    /// <summary>ReceiptAdviceInfo elements as received.</summary>
    public ConcurrentQueue<XElement> ReceiptAdvices { get; } = new();

    public void SetStatus(Guid ettn, string status) => _statuses[ettn] = status;

    /// <summary>Receipt advices (UBL-TR) receivers sent for our despatches, by the despatch's ETTN.</summary>
    public ConcurrentDictionary<Guid, byte[]> DespatchAnswers { get; } = new();

    public int SendCount(Guid ettn) => SentInvoices.Count(i => Ettn(i) == ettn);

    public static XElement Ubl(XElement invoiceInfo) => invoiceInfo.Element(Tns + "Invoice")!;

    public static byte[] Pdf(Guid ettn) => Encoding.UTF8.GetBytes($"%PDF-1.4 bien {ettn}");

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Enqueue(request.RequestUri!);
        var envelope = XDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
        Envelopes.Enqueue(envelope);

        // Any username works with the password, so tests can each have an inbox of their own.
        var token = envelope.Descendants(Wsse + "UsernameToken").SingleOrDefault();
        var username = token?.Element(Wsse + "Username")?.Value;
        if (string.IsNullOrEmpty(username) || token!.Element(Wsse + "Password")?.Value != Password)
        {
            // What Bien's test service answers.
            return Fault("s:Client", $"Bu sisteme erişmek için gerekli yetkiniz yok, Kullanıcı: {token?.Element(Wsse + "Username")?.Value}, Ip: 203.0.113.7");
        }

        var call = envelope.Root!.Element(Soap + "Body")!.Elements().Single();
        var despatch = request.RequestUri!.AbsolutePath.EndsWith("/DespatchIntegration", StringComparison.Ordinal);
        Validate(call, despatch);
        var action = request.Headers.GetValues("SOAPAction").Single();
        var contract = despatch ? "IDespatchIntegration" : "IIntegration";
        if (action != $"\"http://tempuri.org/{contract}/{call.Name.LocalName}\"")
        {
            return Fault("s:Client", $"The SOAPAction {action} does not match the body.");
        }

        if (despatch)
        {
            return call.Name.LocalName switch
            {
                "SendDespatch" => SendDespatch(call),
                "QueryOutboxDespatchStatus" => DespatchStatus(call),
                "GetOutboxDespatchPdf" => DespatchPdf(call),
                "GetInboxDespatchList" => DespatchInboxList(username, call),
                "GetInboxDespatchPdf" => DespatchInboxFile(username, call.Element(Tns + "despatchId")!.Value, "GetInboxDespatchPdf", pdf: true),
                "GetInboxDespatchesData" => DespatchInboxFile(username,
                    call.Element(Tns + "query")!.Element(Tns + "DespatchIds")!.Value, "GetInboxDespatchesData", pdf: false),
                "SendReceiptAdvice" => ReceiptAdvice(username, call),
                "GetInboxReceiptAdvicesData" => ReceiptAdvicesOf(call),
                "ValidateDespath" => Result("ValidateDespath", true, null, flag: true),
                _ => Fault("s:Client", "Unknown operation.")
            };
        }

        return call.Name.LocalName switch
        {
            "SendInvoice" => Send(call),
            "MoveToDraftStatus" => MoveToDraft(call),
            "ValidateInvoice" => Result("ValidateInvoice", true, null, flag: true),
            "QueryOutboxInvoiceStatus" => Status(call),
            "GetOutboxInvoicePdf" => PdfOf(call),
            "GetUserAliasses" => Aliases(call),
            "GetInboxInvoiceList" => InboxList(username, call),
            "QueryInboxInvoiceStatus" => InboxStatus(username, call),
            "GetInboxInvoicePdf" => InboxPdf(username, call),
            "GetInboxInvoiceData" => InboxXml(username, call),
            "SendDocumentResponse" => Answer(username, call),
            "SetInvoicesTaken" => Taken(username, call),
            "CancelEArchiveInvoice" => Cancel(call),
            _ => Fault("s:Client", "Unknown operation.")
        };
    }

    private HttpResponseMessage Send(XElement call)
    {
        var info = call.Element(Tns + "invoices")!.Element(Tns + "InvoiceInfo")!;
        var ubl = Ubl(info);
        var buyer = ubl.Element(Cac + "AccountingCustomerParty")!.Element(Cac + "Party")!;
        var name = buyer.Element(Cac + "PartyName")?.Element(Cbc + "Name")?.Value
                   ?? buyer.Element(Cac + "Person")!.Element(Cbc + "FirstName")!.Value;
        var ettn = Ettn(info);

        if (name.Contains("REDDET"))
        {
            return Result("SendInvoice", false, "Alıcı etiketi bulunamadı..ENTEGRATOR");
        }
        if (name.Contains("MESGUL"))
        {
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { Content = new StringContent("<html>busy</html>") };
        }

        // Bien takes an ETTN it already holds only as a draft.
        if (_statuses.TryGetValue(ettn, out var held) && held != "Draft")
        {
            return Result("SendInvoice", false,
                $"Sadece Taslak durumundaki bir fatura üzerinde değişiklik işlemi yapabilirsiniz, aynı UUID'ye sahip ve taslak durumunda olmayan bir fatura zaten sistemde mevcut. UUID: '{ettn}'");
        }

        SentInvoices.Enqueue(info);
        _statuses[ettn] = "Queued";
        if (name.Contains("KAYIP"))
        {
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        }

        var id = name.Contains("BASKA") ? Guid.NewGuid() : ettn;
        return Result("SendInvoice", true, null, new XElement(Tns + "Value",
            new XAttribute("Id", id), new XAttribute("Number", ubl.Element(Cbc + "ID")!.Value),
            new XAttribute("InvoiceScenario", "eInvoice")));
    }

    private HttpResponseMessage MoveToDraft(XElement call)
    {
        var ettn = Guid.Parse(call.Element(Tns + "invoiceIds")!.Element(Tns + "string")!.Value);
        var moved = _statuses.TryUpdate(ettn, "Draft", "Error");
        return Result("MoveToDraftStatus", moved, moved ? null : "Fatura taslağa alınamaz.", flag: moved);
    }

    private HttpResponseMessage SendDespatch(XElement call)
    {
        var info = call.Element(Tns + "despatches")!.Element(Tns + "DespatchInfo")!;
        var ubl = DespatchUbl(info);
        var ettn = Guid.Parse(ubl.Element(Cbc + "UUID")!.Value);
        var receiver = info.Element(Tns + "TargetCustomer")!.Attribute("Title")!.Value;
        if (receiver.Contains("REDDET"))
        {
            return Result("SendDespatch", false, "Alıcı irsaliye etiketi bulunamadı..ENTEGRATOR");
        }

        SentDespatches.Enqueue(info);
        _statuses.TryAdd(ettn, "Queued");
        return Result("SendDespatch", true, null, new XElement(Tns + "Value",
            new XAttribute("Id", ettn), new XAttribute("Number", ubl.Element(Cbc + "ID")!.Value)));
    }

    private HttpResponseMessage DespatchStatus(XElement call)
    {
        var ettn = Guid.Parse(call.Element(Tns + "despatchIds")!.Element(Tns + "string")!.Value);
        return _statuses.TryGetValue(ettn, out var status)
            ? Result("QueryOutboxDespatchStatus", true, null, new XElement(Tns + "Value",
                new XAttribute("DespatchId", ettn), new XAttribute("Message", status == "Error" ? "Şema hatası." : ""),
                new XAttribute("StatusCode", status == "Error" ? "1160" : "0"), new XAttribute("StatusEnum", status)))
            : Result("QueryOutboxDespatchStatus", true, null);
    }

    private HttpResponseMessage DespatchPdf(XElement call)
    {
        var ettn = Guid.Parse(call.Element(Tns + "despatchId")!.Value);
        return _statuses.ContainsKey(ettn)
            ? Result("GetOutboxDespatchPdf", true, null, new XElement(Tns + "Value",
                new XAttribute("PageIndex", 0), new XAttribute("PageSize", 1), new XAttribute("TotalCount", 1),
                new XAttribute("TotalPages", 1),
                new XElement(Tns + "Items", new XAttribute("DespatchId", ettn),
                    new XElement(Tns + "Data", Convert.ToBase64String(Pdf(ettn))))))
            : Result("GetOutboxDespatchPdf", false, $"İrsaliye bulunamadı. Id:{ettn}.ENTEGRATOR");
    }

    private HttpResponseMessage Status(XElement call)
    {
        var ettn = Guid.Parse(call.Element(Tns + "invoiceIds")!.Element(Tns + "string")!.Value);
        return _statuses.TryGetValue(ettn, out var status)
            ? Result("QueryOutboxInvoiceStatus", true, null, new XElement(Tns + "Value",
                new XAttribute("Status", status), new XAttribute("StatusCode", status == "Declined" ? "1220" : "0"),
                new XAttribute("InvoiceId", ettn), new XAttribute("Message", status == "Declined" ? "Mal eksik." : "")))
            : Result("QueryOutboxInvoiceStatus", true, null);
    }

    private HttpResponseMessage PdfOf(XElement call)
    {
        var ettn = Guid.Parse(call.Element(Tns + "invoiceId")!.Value);
        return _statuses.ContainsKey(ettn)
            ? Result("GetOutboxInvoicePdf", true, null, new XElement(Tns + "Value",
                new XAttribute("InvoiceId", ettn), new XElement(Tns + "Data", Convert.ToBase64String(Pdf(ettn)))))
            : Result("GetOutboxInvoicePdf", false, $"İlgili fatura bulunamadı. Fatura Id:{ettn}.ENTEGRATOR");
    }

    private static HttpResponseMessage Aliases(XElement call)
    {
        if (call.Element(Tns + "vknTckn")!.Value != KnownTaxpayer)
        {
            return Result("GetUserAliasses", true, null);
        }

        static XElement Alias(string name, string type, bool enabled, string deleted) => new(Tns + type,
            new XAttribute("Alias", name), new XAttribute("Type", 1), new XAttribute("Enabled", enabled ? "true" : "false"),
            new XAttribute("SystemCreateDate", "2020-01-01T00:00:00"), new XAttribute("SystemDeleteDate", deleted));

        return Result("GetUserAliasses", true, null, new XElement(Tns + "Value",
            new XElement(Tns + "Definition", new XAttribute("Identifier", KnownTaxpayer), new XAttribute("Title", "Kayıtlı Mükellef A.Ş."),
                new XAttribute("Type", "Ozel"), new XAttribute("CreateDateUtc", "2020-01-01T00:00:00Z")),
            Alias("urn:mail:defaultpk@kayitli.com", "ReceiverboxAliases", true, ""),
            Alias("urn:mail:eski@kayitli.com", "ReceiverboxAliases", true, "2021-01-01T00:00:00"),
            Alias("urn:mail:kapali@kayitli.com", "ReceiverboxAliases", false, ""),
            Alias("urn:mail:defaultgb@kayitli.com", "SenderboxAliases", true, "")));
    }

    /// <summary>Bien reads the query's dates as Turkey's time; items come in the order and shape its test service lists them.</summary>
    private HttpResponseMessage InboxList(string username, XElement call)
    {
        var query = call.Element(Tns + "query")!;
        var from = TurkeyTimeToUtc(query.Element(Tns + "CreateStartDate")!.Value);
        var to = TurkeyTimeToUtc(query.Element(Tns + "CreateEndDate")!.Value);
        var pageIndex = int.Parse(query.Attribute("PageIndex")!.Value);
        var pageSize = int.Parse(query.Attribute("PageSize")!.Value);

        var matching = Inbox.Of(username).Where(i => i.ReceivedAt >= from && i.ReceivedAt <= to).OrderBy(i => i.ReceivedAt).ToList();
        var totalPages = (matching.Count + pageSize - 1) / pageSize;
        var page = matching.Skip(pageIndex * pageSize).Take(pageSize);

        static XElement E(string name, object value) => new(Tns + name, value);
        return Result("GetInboxInvoiceList", true, null, new XElement(Tns + "Value",
            new XAttribute("PageIndex", pageIndex), new XAttribute("PageSize", pageSize),
            new XAttribute("TotalCount", matching.Count), new XAttribute("TotalPages", totalPages),
            page.Select(i => new XElement(Tns + "Items",
                E("InvoiceId", i.Number), E("DocumentId", i.Ettn), E("Type", i.Profile == "TICARIFATURA" ? "ComercialInvoice" : "BaseInvoice"),
                E("TypeCode", 1), E("TargetTcknVkn", i.SenderTaxNumber), E("TargetTitle", i.SenderName),
                E("EnvelopeIdentifier", Guid.NewGuid()), E("Status", i.Status), E("StatusCode", 1000),
                E("EnvelopeStatus", "CompletedSuccessfully"), E("EnvelopeStatusCode", 1300),
                E("CreateDateUtc", i.ReceivedAt.ToString("yyyy-MM-dd'T'HH:mm:ss.ff")),
                E("ExecutionDate", i.IssueDate.ToString("yyyy-MM-dd") + "T16:34:00"),
                E("PayableAmount", i.PayableAmount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)),
                E("TaxTotal", i.TaxTotal.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)),
                E("TaxExclusiveAmount", i.TaxExclusiveAmount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)),
                E("DocumentCurrencyCode", i.Currency), E("ExchangeRate", "0.0000"),
                E("IsArchived", "false"), E("InvoiceTipType", "Sales"), E("InvoiceTipTypeCode", 0),
                E("IsNew", i.Taken ? "false" : "true"), E("IsSeen", "false")))));
    }

    private HttpResponseMessage DespatchInboxList(string username, XElement call)
    {
        var query = call.Element(Tns + "query")!;
        var from = TurkeyTimeToUtc(query.Element(Tns + "CreateStartDate")!.Value);
        var to = TurkeyTimeToUtc(query.Element(Tns + "CreateEndDate")!.Value);
        var pageIndex = int.Parse(query.Attribute("PageIndex")!.Value);
        var pageSize = int.Parse(query.Attribute("PageSize")!.Value);
        var matching = Despatches.Of(username).Where(d => d.ReceivedAt >= from && d.ReceivedAt <= to).OrderBy(d => d.ReceivedAt).ToList();

        static XElement E(string name, object value) => new(Tns + name, value);
        return Result("GetInboxDespatchList", true, null, new XElement(Tns + "Value",
            new XAttribute("PageIndex", pageIndex), new XAttribute("PageSize", pageSize),
            new XAttribute("TotalCount", matching.Count), new XAttribute("TotalPages", (matching.Count + pageSize - 1) / pageSize),
            matching.Skip(pageIndex * pageSize).Take(pageSize).Select(d => new XElement(Tns + "Items",
                E("EnvelopeIdentifier", Guid.NewGuid()), E("DespatchId", d.Ettn), E("DespatchNumber", d.Number),
                E("CreateDateUtc", d.ReceivedAt.ToString("yyyy-MM-dd'T'HH:mm:ss.ff")),
                E("IssueDate", d.IssueDate.ToString("yyyy-MM-dd") + "T00:00:00"), E("StatusEnum", d.Status), E("StatusCode", 0),
                E("TargetTitle", d.SenderName), E("TargetTcknVkn", d.SenderTaxNumber)))));
    }

    private HttpResponseMessage DespatchInboxFile(string username, string id, string operation, bool pdf)
    {
        var despatch = Guid.TryParse(id, out var ettn) ? Despatches.Find(username, ettn) : null;
        var data = pdf ? (despatch is null ? null : Pdf(ettn)) : despatch?.Xml;
        return data is null
            ? Result(operation, false, $"İrsaliye bulunamadı. Id:{id}.ENTEGRATOR")
            : Result(operation, true, null, new XElement(Tns + "Value",
                new XAttribute("PageIndex", 0), new XAttribute("PageSize", 1), new XAttribute("TotalCount", 1), new XAttribute("TotalPages", 1),
                new XElement(Tns + "Items", new XAttribute("DespatchId", ettn), new XElement(Tns + "Data", Convert.ToBase64String(data)))));
    }

    private HttpResponseMessage ReceiptAdvicesOf(XElement call)
    {
        var ids = call.Element(Tns + "query")!.Elements(Tns + "DespatchDocumentIds").Select(e => Guid.Parse(e.Value)).ToList();
        var answers = ids.Where(DespatchAnswers.ContainsKey).Select(id => (Id: id, Data: DespatchAnswers[id])).ToList();
        return Result("GetInboxReceiptAdvicesData", true, null, new XElement(Tns + "Value",
            new XAttribute("PageIndex", 0), new XAttribute("PageSize", 100), new XAttribute("TotalCount", answers.Count),
            new XAttribute("TotalPages", answers.Count == 0 ? 0 : 1),
            answers.Select(a => new XElement(Tns + "Items",
                new XElement(Tns + "Item", new XElement(Tns + "DespatchDocumentId", a.Id)),
                new XElement(Tns + "Data", Convert.ToBase64String(a.Data))))));
    }

    private HttpResponseMessage ReceiptAdvice(string username, XElement call)
    {
        var info = call.Element(Tns + "receiptAdvices")!.Element(Tns + "ReceiptAdviceInfo")!;
        var despatch = Despatches.Find(username, Guid.Parse(info.Element(Tns + "InboxDespatchId")!.Value));
        if (despatch is null || despatch.Answer is not null)
        {
            return Result("SendReceiptAdvice", false, "İrsaliye yanıtlanamaz.ENTEGRATOR", flag: false);
        }

        ReceiptAdvices.Enqueue(info);
        despatch.Answer = "receipt";
        despatch.Status = "Approved";
        return Result("SendReceiptAdvice", true, null, flag: true);
    }

    private HttpResponseMessage InboxStatus(string username, XElement call)
    {
        var ettn = Guid.Parse(call.Element(Tns + "invoiceIds")!.Element(Tns + "string")!.Value);
        return Inbox.Find(username, ettn) is { } invoice
            ? Result("QueryInboxInvoiceStatus", true, null, new XElement(Tns + "Value",
                new XAttribute("Status", invoice.Status), new XAttribute("StatusCode", "1000"), new XAttribute("InvoiceId", ettn)))
            : Result("QueryInboxInvoiceStatus", true, null);
    }

    private HttpResponseMessage InboxPdf(string username, XElement call)
    {
        var ettn = Guid.Parse(call.Element(Tns + "invoiceId")!.Value);
        return Inbox.Find(username, ettn) is not null
            ? Result("GetInboxInvoicePdf", true, null, new XElement(Tns + "Value",
                new XAttribute("InvoiceId", ettn), new XElement(Tns + "Data", Convert.ToBase64String(Pdf(ettn)))))
            : Result("GetInboxInvoicePdf", false, $"İlgili fatura bulunamadı. Fatura Id:{ettn}.{username.ToUpperInvariant()}\r\n");
    }

    private HttpResponseMessage InboxXml(string username, XElement call)
    {
        var ettn = Guid.Parse(call.Element(Tns + "invoiceId")!.Value);
        return Inbox.Find(username, ettn) is { Xml: { } xml }
            ? Result("GetInboxInvoiceData", true, null, new XElement(Tns + "Value",
                new XAttribute("InvoiceId", ettn), new XElement(Tns + "Data", Convert.ToBase64String(xml))))
            : Result("GetInboxInvoiceData", false, $"İlgili fatura bulunamadı. Fatura Id:{ettn}.{username.ToUpperInvariant()}\r\n");
    }

    private HttpResponseMessage Answer(string username, XElement call)
    {
        var response = call.Element(Tns + "responses")!.Element(Tns + "DocumentResponseInfo")!;
        var invoice = Inbox.Find(username, Guid.Parse(response.Element(Tns + "InvoiceId")!.Value));
        if (invoice is null || invoice.Status != "WaitingForAprovement")
        {
            return Result("SendDocumentResponse", false, $"Fatura yanıt verilebilir durumda değil..{username.ToUpperInvariant()}",
                flag: false);
        }

        invoice.Answer = response.Element(Tns + "ResponseStatus")!.Value;
        invoice.Reason = response.Element(Tns + "Reason")?.Value;
        invoice.Status = invoice.Answer;
        return Result("SendDocumentResponse", true, null, flag: true);
    }

    private HttpResponseMessage Taken(string username, XElement call)
    {
        foreach (var id in call.Element(Tns + "invoices")!.Elements(Tns + "string"))
        {
            if (Inbox.Find(username, Guid.Parse(id.Value)) is { } invoice)
            {
                invoice.Taken = true;
            }
        }

        return Result("SetInvoicesTaken", true, null, flag: true);
    }

    /// <summary>Only a sent e-archive invoice that stands can be cancelled; Bien knows it by its ETTN.</summary>
    private HttpResponseMessage Cancel(XElement call)
    {
        var request = call.Element(Tns + "request")!;
        var id = request.Attribute("InvoiceId")!.Value;
        Cancellations.Enqueue((id, request.Attribute("CancelDate")!.Value));

        var sent = SentInvoices.FirstOrDefault(i => Ettn(i).ToString() == id);
        if (sent is null || sent.Element(Tns + "Scenario")!.Value != "eArchive")
        {
            return Result("CancelEArchiveInvoice", false, $"İptal edilecek e-arşiv fatura bulunamadı.{Username}");
        }

        _statuses[Ettn(sent)] = "EArchivedCanceled";
        return Result("CancelEArchiveInvoice", true, null, flag: true);
    }

    private static DateTime TurkeyTimeToUtc(string value) =>
        DateTime.SpecifyKind(DateTime.Parse(value, System.Globalization.CultureInfo.InvariantCulture) - TimeSpan.FromHours(3), DateTimeKind.Utc);

    private static Guid Ettn(XElement info) => Guid.Parse(Ubl(info).Element(Cbc + "UUID")!.Value);

    private static HttpResponseMessage Result(string operation, bool succeeded, string? message, XElement? value = null,
        bool? flag = null) =>
        Xml(HttpStatusCode.OK, new XElement(Tns + operation + "Response",
            new XElement(Tns + operation + "Result",
                new XAttribute("IsSucceded", succeeded ? "true" : "false"),
                message is null ? null : new XAttribute("Message", message),
                flag is null ? null : new XAttribute("Value", flag.Value ? "true" : "false"),
                value)));

    private static HttpResponseMessage Fault(string code, string reason) =>
        Xml(HttpStatusCode.InternalServerError, new XElement(Soap + "Fault",
            new XElement("faultcode", new XAttribute(XNamespace.Xmlns + "a", "http://schemas.xmlsoap.org/ws/2005/02/sc"), code),
            new XElement("faultstring", new XAttribute(XNamespace.Xml + "lang", "en-US"), reason)));

    private static HttpResponseMessage Xml(HttpStatusCode status, XElement body) => new(status)
    {
        Content = new StringContent(
            new XElement(Soap + "Envelope", new XAttribute(XNamespace.Xmlns + "s", Soap), new XElement(Soap + "Body", body))
                .ToString(SaveOptions.DisableFormatting), Encoding.UTF8, "text/xml")
    };

    private void Validate(XElement call, bool despatch)
    {
        new XDocument(new XElement(call)).Validate(despatch ? DespatchSchemas.Value : Schemas.Value,
            (_, e) => SchemaErrors.Enqueue($"{call.Name.LocalName}: {e.Message}"));
    }

    /// <summary>The service description's schemas, each given the namespace declarations it inherits.</summary>
    private static XmlSchemaSet LoadSchemas(string file)
    {
        var wsdl = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "EInvoice", "Bien", file));
        XNamespace xs = "http://www.w3.org/2001/XMLSchema";
        var set = new XmlSchemaSet();
        foreach (var schema in wsdl.Descendants(xs + "schema"))
        {
            var copy = new XElement(schema);
            // Bien's copy of the signature schemas lets any element (the default) follow optional ones, which .NET
            // rejects as ambiguous; the W3C original says ##other. None of it is used by the requests checked here.
            if (copy.Attribute("targetNamespace")?.Value.Contains("xmldsig") == true)
            {
                foreach (var any in copy.Descendants(xs + "any").Where(a => a.Attribute("namespace") is null))
                {
                    any.SetAttributeValue("namespace", "##other");
                }
            }

            foreach (var declaration in schema.Ancestors().SelectMany(a => a.Attributes()).Where(a => a.IsNamespaceDeclaration))
            {
                if (copy.Attribute(declaration.Name) is null)
                {
                    copy.Add(new XAttribute(declaration.Name, declaration.Value));
                }
            }

            set.Add(XmlSchema.Read(copy.CreateReader(), null)!);
        }

        set.Compile();
        return set;
    }
}
