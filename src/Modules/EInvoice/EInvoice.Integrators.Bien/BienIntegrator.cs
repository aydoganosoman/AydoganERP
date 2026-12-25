using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using EInvoice.Abstractions;
using EInvoice.Ubl;
using Finance.Contracts;
using Microsoft.Extensions.Options;
using TenantManagement.Contracts;
using EInvoice.Abstractions.Enums;
using Finance.Contracts.Enums;
using static EInvoice.Integrators.Bien.BienSoapClient;

namespace EInvoice.Integrators.Bien;

public class BienOptions
{
    public const string Section = "EInvoice:Integrators:Bien";

    public string ProductionUrl { get; set; } = "https://connect.bienteknoloji.com.tr/Services/Integration";
    public string TestUrl { get; set; } = "https://connect-test.bienteknoloji.com.tr/Services/Integration";
}

/// <summary>
/// Bien Teknoloji's Integration service. Invoices go as UBL-TR under our own number and ETTN; Bien signs them and
/// routes them to the buyer's inbox or reports them to GİB as e-archive.
/// </summary>
public class BienIntegrator : IEInvoiceIntegrator, IDespatchAnswerReader
{
    public const string Key = "bien";
    public const string HttpClientName = "bien";

    private readonly BienSoapClient _soap;
    private readonly BienOptions _options;
    private readonly TimeProvider _time;

    public BienIntegrator(IHttpClientFactory httpClientFactory, IOptions<BienOptions> options, TimeProvider time)
    {
        _soap = new BienSoapClient(httpClientFactory, time);
        _options = options.Value;
        _time = time;
    }

    public string ProviderKey => Key;

    public async Task<SendResult> SendAsync(EInvoiceCredentials account, InvoiceDocument document, SellerParty seller,
        CancellationToken cancellationToken)
    {
        var invoice = ToInvoiceInfo(document, seller, _time.GetUtcNow().UtcDateTime);
        Task<XElement> Send() => _soap.CallAsync(Endpoint(account), account, "SendInvoice",
            new XElement(Service + "invoices", invoice), cancellationToken);
        var result = await Send();
        if (!Succeeded(result) && await ReopenFailedAsync(account, document.Ettn, cancellationToken))
        {
            result = await Send();
        }

        if (!Succeeded(result))
        {
            throw new IntegratorRejectedException(Clean(Message(result), account) ?? "Bien belgeyi gerekçe belirtmeden reddetti.");
        }

        // The number and ETTN are ours; an integrator that answers with others has not sent this document.
        var identity = result.Element(Service + "Value");
        var id = identity?.Attribute("Id")?.Value;
        if (!Guid.TryParse(id, out var ettn) || ettn != document.Ettn)
        {
            throw new IntegratorRejectedException($"Bien başka bir ETTN ile yanıt verdi ({id ?? "yok"}).");
        }

        var number = identity!.Attribute("Number")?.Value;
        return new SendResult(id, number is { Length: > 0 } && number != document.DocumentNumber
            ? $"Bien belgeye {number} numarasını verdi."
            : Clean(Message(result), account));
    }

    /// <summary>
    /// Bien keeps an invoice that failed there and takes the same ETTN again only as a draft, so a failed one is
    /// moved back to draft for the corrected invoice to replace it. One already a draft, left by an attempt that
    /// got no further, needs no move. Anything else Bien holds is left alone.
    /// </summary>
    private async Task<bool> ReopenFailedAsync(EInvoiceCredentials account, Guid ettn, CancellationToken cancellationToken)
    {
        var query = await _soap.CallAsync(Endpoint(account), account, "QueryOutboxInvoiceStatus",
            new XElement(Service + "invoiceIds", new XElement(Service + "string", ettn.ToString())), cancellationToken);
        var status = Succeeded(query) ? query.Element(Service + "Value")?.Attribute("Status")?.Value : null;
        if (status != "Error")
        {
            return status == "Draft";
        }

        var moved = await _soap.CallAsync(Endpoint(account), account, "MoveToDraftStatus",
            new XElement(Service + "invoiceIds", new XElement(Service + "string", ettn.ToString())), cancellationToken);
        return Succeeded(moved)
            ? true
            : throw new IntegratorRejectedException(Clean(Message(moved), account) ?? "Bien hatalı faturayı taslağa alamadı.");
    }

    /// <summary>
    /// Despatches go to Bien's DespatchIntegration service as UBL-TR DespatchAdvice, under our own number and ETTN.
    /// </summary>
    public async Task<SendResult> SendDespatchAsync(EInvoiceCredentials account, DespatchDocument document, SellerParty seller,
        CancellationToken cancellationToken)
    {
        var info = new XElement(Service + "DespatchInfo",
            new XAttribute("LocalDocumentId", document.DocumentNumber),
            UblDespatchWriter.Write(document, seller),
            new XElement(Service + "TargetCustomer",
                new XAttribute("VknTckn", document.Receiver.TaxNumber),
                new XAttribute("Alias", document.Receiver.PkAlias ?? ""),
                new XAttribute("Title", document.Receiver.Name)));
        var result = await _soap.CallAsync(DespatchEndpoint(account), account, "SendDespatch",
            new XElement(Service + "despatches", info), cancellationToken, DespatchContract);
        if (!Succeeded(result))
        {
            throw new IntegratorRejectedException(Clean(Message(result), account) ?? "Bien irsaliyeyi gerekçe belirtmeden reddetti.");
        }

        var identity = result.Element(Service + "Value");
        var id = identity?.Attribute("Id")?.Value;
        if (!Guid.TryParse(id, out var ettn) || ettn != document.Ettn)
        {
            throw new IntegratorRejectedException($"Bien başka bir ETTN ile yanıt verdi ({id ?? "yok"}).");
        }

        var number = identity!.Attribute("Number")?.Value;
        return new SendResult(id, number is { Length: > 0 } && number != document.DocumentNumber
            ? $"Bien irsaliyeye {number} numarasını verdi."
            : Clean(Message(result), account));
    }

    /// <summary>Bien answers an unknown ETTN with an empty result rather than a fault.</summary>
    public async Task<DocumentStatus?> GetStatusAsync(EInvoiceCredentials account, Guid ettn, EDocumentKind kind,
        CancellationToken cancellationToken)
    {
        if (kind == EDocumentKind.EDespatch)
        {
            var despatch = await _soap.CallAsync(DespatchEndpoint(account), account, "QueryOutboxDespatchStatus",
                new XElement(Service + "despatchIds", new XElement(Service + "string", ettn.ToString())), cancellationToken,
                DespatchContract);
            var value = Succeeded(despatch) ? despatch.Element(Service + "Value") : null;
            return value is null ? null : ToDespatchStatus(value);
        }

        var result = await _soap.CallAsync(Endpoint(account), account, "QueryOutboxInvoiceStatus",
            new XElement(Service + "invoiceIds", new XElement(Service + "string", ettn.ToString())), cancellationToken);
        var status = Succeeded(result) ? result.Element(Service + "Value") : null;
        return status is null ? null : ToStatus(status);
    }

    public async Task<DocumentFile> GetPdfAsync(EInvoiceCredentials account, Guid ettn, EDocumentKind kind,
        CancellationToken cancellationToken)
    {
        var result = kind == EDocumentKind.EDespatch
            ? await _soap.CallAsync(DespatchEndpoint(account), account, "GetOutboxDespatchPdf",
                new XElement(Service + "despatchId", ettn.ToString()), cancellationToken, DespatchContract)
            : await _soap.CallAsync(Endpoint(account), account, "GetOutboxInvoicePdf",
                new XElement(Service + "invoiceId", ettn.ToString()), cancellationToken);
        // The despatch service pages its files: Value/Items/Data, where the invoice one has Value/Data.
        var value = Succeeded(result) ? result.Element(Service + "Value") : null;
        var data = (kind == EDocumentKind.EDespatch ? value?.Element(Service + "Items") : value)?.Element(Service + "Data")?.Value;
        if (string.IsNullOrWhiteSpace(data))
        {
            throw new IntegratorRejectedException(Clean(Message(result), account) ?? "Bien'de bu belgenin PDF'i yok.");
        }

        return new DocumentFile(Convert.FromBase64String(data), "application/pdf", $"{ettn}.pdf");
    }

    public async Task<TaxpayerInfo?> FindTaxpayerAsync(EInvoiceCredentials account, string taxNumber,
        CancellationToken cancellationToken)
    {
        var result = await _soap.CallAsync(Endpoint(account), account, "GetUserAliasses",
            new XElement(Service + "vknTckn", taxNumber), cancellationToken);
        var user = Succeeded(result) ? result.Element(Service + "Value") : null;
        var definition = user?.Element(Service + "Definition");
        if (definition is null)
        {
            return null;
        }

        var now = _time.GetUtcNow().UtcDateTime;
        var aliases = user!.Elements(Service + "ReceiverboxAliases")
            .Where(alias => IsTrue(alias.Attribute("Enabled")) && !IsDeleted(alias.Attribute("SystemDeleteDate")?.Value, now))
            .Select(alias => alias.Attribute("Alias")?.Value)
            .OfType<string>()
            .Where(alias => alias.Length > 0)
            .Distinct()
            .ToList();

        return aliases.Count == 0
            ? null
            : new TaxpayerInfo(definition.Attribute("Identifier")?.Value ?? taxNumber, definition.Attribute("Title")?.Value ?? "",
                aliases);
    }

    /// <summary>
    /// Pages by Bien's own page index, over the time Bien received the invoices. In Bien's list InvoiceId is the
    /// document number and DocumentId the ETTN, as its test service shows; every other inbox call takes the ETTN.
    /// </summary>
    public async Task<InboxPage> ListInboxAsync(EInvoiceCredentials account, InboxQuery query, CancellationToken cancellationToken)
    {
        var pageIndex = query.Cursor is { } cursor ? int.Parse(cursor, CultureInfo.InvariantCulture) : 0;
        var result = await _soap.CallAsync(Endpoint(account), account, "GetInboxInvoiceList",
            // The schema asks for every nillable element; an archived invoice is listed too, so IsArchived is nil.
            new XElement(Service + "query",
                new XAttribute(XNamespace.Xmlns + "i", Xsi),
                new XAttribute("PageIndex", pageIndex),
                new XAttribute("PageSize", InboxPageSize),
                new XAttribute("OnlyNewestInvoices", "false"),
                Nil("ExecutionStartDate"),
                Nil("ExecutionEndDate"),
                new XElement(Service + "CreateStartDate", BienTime(query.ReceivedFrom)),
                new XElement(Service + "CreateEndDate", BienTime(query.ReceivedTo)),
                Nil("Status"),
                new XElement(Service + "SortColumn", "CreateDate"),
                new XElement(Service + "SortMode", "Ascending"),
                Nil("IsArchived"),
                new XElement(Service + "IncludeTagList", "false")),
            cancellationToken);
        if (!Succeeded(result))
        {
            throw new IntegratorRejectedException(Clean(Message(result), account) ?? "Bien gelen kutusunu listelemedi.");
        }

        var page = result.Element(Service + "Value");
        var items = page?.Elements(Service + "Items").Select(ToInboxItem).ToList() ?? [];
        var totalPages = int.TryParse(page?.Attribute("TotalPages")?.Value, out var pages) ? pages : 0;
        return new InboxPage(items, pageIndex + 1 < totalPages && items.Count > 0
            ? (pageIndex + 1).ToString(CultureInfo.InvariantCulture)
            : null);
    }

    /// <summary>
    /// Pages the despatch inbox like the invoice one, over the time Bien received them. In this list DespatchId is the
    /// ETTN and DespatchNumber the document number; the despatch calls take the ETTN.
    /// </summary>
    public async Task<DespatchInboxPage> ListDespatchInboxAsync(EInvoiceCredentials account, InboxQuery query,
        CancellationToken cancellationToken)
    {
        var pageIndex = query.Cursor is { } cursor ? int.Parse(cursor, CultureInfo.InvariantCulture) : 0;
        var result = await _soap.CallAsync(DespatchEndpoint(account), account, "GetInboxDespatchList",
            new XElement(Service + "query",
                new XAttribute(XNamespace.Xmlns + "i", Xsi),
                new XAttribute("PageIndex", pageIndex),
                new XAttribute("PageSize", InboxPageSize),
                new XAttribute("OnlyNewestDespatches", "false"),
                Nil("ExecutionStartDate"),
                Nil("ExecutionEndDate"),
                Nil("ActualDespatchStartDate"),
                Nil("ActualDespatchEndDate"),
                new XElement(Service + "CreateStartDate", BienTime(query.ReceivedFrom)),
                new XElement(Service + "CreateEndDate", BienTime(query.ReceivedTo)),
                new XElement(Service + "SortColumn", "CreateDate"),
                new XElement(Service + "SortMode", "Ascending"),
                Nil("IsArchived")),
            cancellationToken, DespatchContract);
        if (!Succeeded(result))
        {
            throw new IntegratorRejectedException(Clean(Message(result), account) ?? "Bien gelen irsaliye kutusunu listelemedi.");
        }

        var page = result.Element(Service + "Value");
        var items = page?.Elements(Service + "Items").Select(ToDespatchInboxItem).ToList() ?? [];
        var totalPages = int.TryParse(page?.Attribute("TotalPages")?.Value, out var pages) ? pages : 0;
        return new DespatchInboxPage(items, pageIndex + 1 < totalPages && items.Count > 0
            ? (pageIndex + 1).ToString(CultureInfo.InvariantCulture)
            : null);
    }

    public async Task<DocumentFile> GetDespatchInboxPdfAsync(EInvoiceCredentials account, Guid ettn, CancellationToken cancellationToken)
    {
        var result = await _soap.CallAsync(DespatchEndpoint(account), account, "GetInboxDespatchPdf",
            new XElement(Service + "despatchId", ettn.ToString()), cancellationToken, DespatchContract);
        return new DocumentFile(DespatchData(result, account, "Bien'de bu irsaliyenin PDF'i yok."), "application/pdf", $"{ettn}.pdf");
    }

    public async Task<DocumentFile> GetDespatchInboxUblAsync(EInvoiceCredentials account, Guid ettn, CancellationToken cancellationToken)
    {
        var result = await _soap.CallAsync(DespatchEndpoint(account), account, "GetInboxDespatchesData",
            new XElement(Service + "query",
                new XAttribute(XNamespace.Xmlns + "i", Xsi),
                new XAttribute("PageIndex", 0),
                new XAttribute("PageSize", 1),
                new XAttribute("SetTaken", "false"),
                new XAttribute("OnlyNewestDespatches", "false"),
                Nil("ExecutionStartDate"),
                Nil("ExecutionEndDate"),
                Nil("ActualDespatchStartDate"),
                Nil("ActualDespatchEndDate"),
                Nil("CreateStartDate"),
                Nil("CreateEndDate"),
                new XElement(Service + "DespatchIds", ettn.ToString())),
            cancellationToken, DespatchContract);
        return new DocumentFile(DespatchData(result, account, "Bien'de bu irsaliyenin XML'i yok."), "application/xml", $"{ettn}.xml");
    }

    /// <summary>Bien writes the receipt advice's UBL and number itself from what it is told per line.</summary>
    public async Task<string?> SendReceiptAdviceAsync(EInvoiceCredentials account, ReceiptAdvice advice, CancellationToken cancellationToken)
    {
        var info = new XElement(Service + "ReceiptAdviceInfo",
            new XElement(Service + "LocalDocumentId", advice.LocalId.ToString()),
            new XElement(Service + "InboxDespatchId", advice.DespatchEttn.ToString()),
            advice.Note is { } note ? new XElement(Service + "Note", note) : null,
            new XElement(Service + "ActualDeliveryDate", BienTime(advice.DeliveredAtUtc)),
            advice.Lines.Select(line => new XElement(Service + "ReceiptAdviceLineInfos",
                new XElement(Service + "LineId", line.LineId),
                new XElement(Service + "ReceivedQuantity", XmlConvert.ToString(line.ReceivedQuantity)),
                new XElement(Service + "RejectedQuantity", XmlConvert.ToString(line.RejectedQuantity)),
                line.RejectReason is { } reason ? new XElement(Service + "RejectReason", reason) : null,
                new XElement(Service + "ShortQuantity", XmlConvert.ToString(line.ShortQuantity)),
                new XElement(Service + "OversupplyQuantity", XmlConvert.ToString(line.OversupplyQuantity)))),
            new XElement(Service + "IssueDate", BienTime(advice.IssuedAtUtc)));

        var result = await _soap.CallAsync(DespatchEndpoint(account), account, "SendReceiptAdvice",
            new XElement(Service + "receiptAdvices", info), cancellationToken, DespatchContract);
        if (!Succeeded(result))
        {
            throw new IntegratorRejectedException(Clean(Message(result), account) ?? "Bien irsaliye yanıtını reddetti.");
        }

        return advice.LocalId.ToString();
    }

    /// <summary>
    /// The receipt advices Bien received for one of our despatches, by its ETTN (DespatchDocumentIds), each with its
    /// UBL-TR ReceiptAdvice. They are not marked as taken, so reading them again changes nothing at Bien.
    /// </summary>
    public async Task<IReadOnlyList<DespatchAnswer>> GetDespatchAnswersAsync(EInvoiceCredentials account, Guid despatchEttn,
        CancellationToken cancellationToken)
    {
        var result = await _soap.CallAsync(DespatchEndpoint(account), account, "GetInboxReceiptAdvicesData",
            new XElement(Service + "query",
                new XAttribute(XNamespace.Xmlns + "i", Xsi),
                new XAttribute("PageIndex", 0),
                new XAttribute("PageSize", InboxPageSize),
                new XAttribute("OnlyNewestReceiptAdvices", "false"),
                Nil("IssueDateStart"),
                Nil("IssueDateEnd"),
                Nil("CreateDateStart"),
                Nil("CreateDateEnd"),
                new XElement(Service + "DespatchDocumentIds", despatchEttn.ToString()),
                Nil("IsArchived"),
                new XElement(Service + "SetTaken", "false")),
            cancellationToken, DespatchContract);
        if (!Succeeded(result))
        {
            throw new IntegratorRejectedException(Clean(Message(result), account) ?? "Bien irsaliye yanıtlarını vermedi.");
        }

        return (result.Element(Service + "Value")?.Elements(Service + "Items") ?? [])
            .Select(item => item.Element(Service + "Data")?.Value)
            .Where(data => !string.IsNullOrWhiteSpace(data))
            .Select(data => UblReceiptAdviceReader.Read(Convert.FromBase64String(data!)))
            .OrderBy(answer => answer.IssuedAt)
            .ToList();
    }

    /// <summary>
    /// Asks Bien to check an invoice's UBL against GİB's schema and rules without sending it. Returns Bien's
    /// objection, or null when it finds none.
    /// </summary>
    public async Task<string?> ValidateInvoiceAsync(EInvoiceCredentials account, InvoiceDocument document, SellerParty seller,
        CancellationToken cancellationToken)
    {
        var ubl = UblInvoiceWriter.Write(document, seller);
        var result = await _soap.CallAsync(Endpoint(account), account, "ValidateInvoice",
            new XElement(Service + "invoice", ubl.Attributes(), ubl.Elements()), cancellationToken);
        return Succeeded(result) && IsTrue(result.Attribute("Value"))
            ? null
            : Clean(Message(result), account) ?? "Bien faturayı geçersiz buldu.";
    }

    /// <summary>Like <see cref="ValidateInvoiceAsync"/>, for a despatch advice.</summary>
    public async Task<string?> ValidateDespatchAsync(EInvoiceCredentials account, DespatchDocument document, SellerParty seller,
        CancellationToken cancellationToken)
    {
        var ubl = UblDespatchWriter.Write(document, seller);
        var result = await _soap.CallAsync(DespatchEndpoint(account), account, "ValidateDespath",
            new XElement(Service + "despatch", ubl.Attributes(), ubl.Elements()), cancellationToken, DespatchContract);
        return Succeeded(result) && IsTrue(result.Attribute("Value"))
            ? null
            : Clean(Message(result), account) ?? "Bien irsaliyeyi geçersiz buldu.";
    }

    /// <summary>The despatch service's files come paged: Value/Items/Data.</summary>
    private static byte[] DespatchData(XElement result, EInvoiceCredentials account, string missing)
    {
        var data = Succeeded(result)
            ? result.Element(Service + "Value")?.Element(Service + "Items")?.Element(Service + "Data")?.Value
            : null;
        if (string.IsNullOrWhiteSpace(data))
        {
            throw new IntegratorRejectedException(Clean(Message(result), account) ?? missing);
        }

        return Convert.FromBase64String(data);
    }

    internal static DespatchInboxItem ToDespatchInboxItem(XElement item)
    {
        string? Text(string name) => item.Element(Service + name)?.Value is { Length: > 0 } value ? value.Trim() : null;

        var ettn = Guid.Parse(Text("DespatchId") ?? throw new IntegratorUnavailableException("Bien ETTN'si olmayan bir irsaliye listeledi."));
        var issued = DateTime.TryParse(Text("IssueDate"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var issue)
            ? DateOnly.FromDateTime(issue)
            : DateOnly.MinValue;
        var received = DateTime.TryParse(Text("CreateDateUtc"), CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var created)
            ? created
            : DateTime.SpecifyKind(issue, DateTimeKind.Utc);

        var status = Text("StatusEnum") ?? "";
        var state = status switch
        {
            "Approved" or "PartialApproved" => DespatchInboxState.Answered,
            "Canceled" or "Deleted" => DespatchInboxState.Cancelled,
            _ => DespatchInboxState.AwaitingReceipt
        };
        var code = Text("StatusCode");
        return new DespatchInboxItem(ettn, Text("DespatchNumber") ?? "", issued, received, Text("TargetTcknVkn") ?? "",
            Text("TargetTitle") ?? "", state, code is null or "0" ? status : $"{status} ({code})");
    }

    public async Task<InboxStatus?> GetInboxStatusAsync(EInvoiceCredentials account, Guid ettn, CancellationToken cancellationToken)
    {
        var result = await _soap.CallAsync(Endpoint(account), account, "QueryInboxInvoiceStatus",
            new XElement(Service + "invoiceIds", new XElement(Service + "string", ettn.ToString())), cancellationToken);
        var status = Succeeded(result) ? result.Element(Service + "Value") : null;
        return status is null
            ? null
            : ToInboxStatus(status.Attribute("Status")?.Value, status.Attribute("StatusCode")?.Value, status.Attribute("Message")?.Value);
    }

    public async Task<DocumentFile> GetInboxPdfAsync(EInvoiceCredentials account, Guid ettn, CancellationToken cancellationToken)
    {
        var result = await _soap.CallAsync(Endpoint(account), account, "GetInboxInvoicePdf",
            new XElement(Service + "invoiceId", ettn.ToString()), cancellationToken);
        var data = Succeeded(result) ? result.Element(Service + "Value")?.Element(Service + "Data")?.Value : null;
        if (string.IsNullOrWhiteSpace(data))
        {
            throw new IntegratorRejectedException(Clean(Message(result), account) ?? "Bien'de bu faturanın PDF'i yok.");
        }

        return new DocumentFile(Convert.FromBase64String(data), "application/pdf", $"{ettn}.pdf");
    }

    /// <summary>Bien gives the invoice's XML as it arrived, by its ETTN.</summary>
    public async Task<DocumentFile> GetInboxUblAsync(EInvoiceCredentials account, Guid ettn, CancellationToken cancellationToken)
    {
        var result = await _soap.CallAsync(Endpoint(account), account, "GetInboxInvoiceData",
            new XElement(Service + "invoiceId", ettn.ToString()), cancellationToken);
        var data = Succeeded(result) ? result.Element(Service + "Value")?.Element(Service + "Data")?.Value : null;
        if (string.IsNullOrWhiteSpace(data))
        {
            throw new IntegratorRejectedException(Clean(Message(result), account) ?? "Bien'de bu faturanın XML'i yok.");
        }

        return new DocumentFile(Convert.FromBase64String(data), "application/xml", $"{ettn}.xml");
    }

    public async Task AnswerInboxAsync(EInvoiceCredentials account, Guid ettn, InboxAnswer answer, string? reason,
        CancellationToken cancellationToken)
    {
        var result = await _soap.CallAsync(Endpoint(account), account, "SendDocumentResponse",
            new XElement(Service + "responses",
                new XElement(Service + "DocumentResponseInfo",
                    new XElement(Service + "InvoiceId", ettn.ToString()),
                    new XElement(Service + "ResponseStatus", answer == InboxAnswer.Accept ? "Approved" : "Declined"),
                    string.IsNullOrWhiteSpace(reason) ? null : new XElement(Service + "Reason", reason.Trim()))),
            cancellationToken);
        if (!Succeeded(result) || !IsTrue(result.Attribute("Value")))
        {
            throw new IntegratorRejectedException(Clean(Message(result), account) ?? "Bien yanıtı almadı.");
        }
    }

    public async Task MarkInboxTakenAsync(EInvoiceCredentials account, IReadOnlyCollection<Guid> ettns,
        CancellationToken cancellationToken)
    {
        if (ettns.Count == 0)
        {
            return;
        }

        var result = await _soap.CallAsync(Endpoint(account), account, "SetInvoicesTaken",
            new XElement(Service + "invoices", ettns.Select(e => new XElement(Service + "string", e.ToString()))),
            cancellationToken);
        if (!Succeeded(result))
        {
            throw new IntegratorRejectedException(Clean(Message(result), account) ?? "Bien faturaları alındı olarak işaretlemedi.");
        }
    }

    /// <summary>Bien takes the ETTN as the invoice's id here, and the cancel time as Turkey's time.</summary>
    public async Task CancelEArchiveAsync(EInvoiceCredentials account, Guid ettn, DateTime cancelledAtUtc,
        CancellationToken cancellationToken)
    {
        var result = await _soap.CallAsync(Endpoint(account), account, "CancelEArchiveInvoice",
            new XElement(Service + "request",
                new XAttribute("InvoiceId", ettn.ToString()),
                new XAttribute("CancelDate", BienTime(cancelledAtUtc))),
            cancellationToken);
        if (!Succeeded(result) || string.Equals(result.Attribute("Value")?.Value, "false", StringComparison.OrdinalIgnoreCase))
        {
            throw new IntegratorRejectedException(Clean(Message(result), account) ?? "Bien e-arşiv faturayı iptal etmedi.");
        }
    }

    internal const int InboxPageSize = 100;

    private static readonly XNamespace Xsi = "http://www.w3.org/2001/XMLSchema-instance";

    private static XElement Nil(string name) => new(Service + name, new XAttribute(Xsi + "nil", "true"));

    /// <summary>One item of Bien's inbox list. Its CreateDateUtc is in UTC; ExecutionDate is the issue time in Turkey.</summary>
    internal static InboxItem ToInboxItem(XElement item)
    {
        string? Text(string name) => item.Element(Service + name)?.Value is { Length: > 0 } value ? value.Trim() : null;
        decimal Amount(string name) =>
            decimal.TryParse(Text(name), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) ? amount : 0m;

        var ettn = Guid.Parse(Text("DocumentId") ?? throw new IntegratorUnavailableException("Bien ETTN'si olmayan bir fatura listeledi."));
        var issued = DateTime.TryParse(Text("ExecutionDate"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var execution)
            ? DateOnly.FromDateTime(execution)
            : DateOnly.MinValue;
        var received = DateTime.TryParse(Text("CreateDateUtc"), CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var created)
            ? created
            : DateTime.SpecifyKind(execution, DateTimeKind.Utc);

        return new InboxItem(
            ettn,
            Text("InvoiceId") ?? "",
            ToProfile(Text("Type")),
            ToInvoiceTypeCode(Text("InvoiceTipType")),
            issued,
            received,
            Text("TargetTcknVkn") ?? "",
            Text("TargetTitle") ?? "",
            Text("DocumentCurrencyCode") ?? "TRY",
            Amount("ExchangeRate") is > 0 and var rate ? rate : null,
            Amount("TaxExclusiveAmount"),
            Amount("TaxTotal"),
            Amount("PayableAmount"),
            ToInboxStatus(Text("Status"), Text("StatusCode"), Text("Message")));
    }

    /// <summary>Bien's InvoiceStatus values, as they stand for an invoice this company received.</summary>
    internal static InboxStatus ToInboxStatus(string? status, string? code, string? message)
    {
        var name = status ?? "";
        var state = name switch
        {
            "WaitingForAprovement" => InboxState.AwaitingAnswer,
            "Approved" => InboxState.Accepted,
            "Declined" or "Return" => InboxState.Rejected,
            "Canceled" or "EArchivedCanceled" => InboxState.Cancelled,
            _ => InboxState.Received
        };

        return new InboxStatus(state, code is null or "0" ? name : $"{name} ({code})",
            string.IsNullOrWhiteSpace(message) ? null : message.Trim());
    }

    /// <summary>Bien's InvoiceTypes are GİB's profiles under other names.</summary>
    private static string ToProfile(string? type) => type switch
    {
        "BaseInvoice" => "TEMELFATURA",
        "ComercialInvoice" => "TICARIFATURA",
        "InvoiceWithPassanger" => "YOLCUBERABERFATURA",
        "Export" => "IHRACAT",
        "eArchive" => "EARSIVFATURA",
        "Hks" => "HKS",
        "PublicAdministration" => "KAMU",
        "Energy" => "ENERJI",
        "MedicineAndMedicalDevices" => "ILAC_TIBBICIHAZ",
        "InvestmentIncentive" => "YATIRIMTESVIK",
        "IdisSystem" => "IDIS",
        _ => type ?? "TEMELFATURA"
    };

    /// <summary>Bien's InvoiceTipType values are GİB's invoice types under other names.</summary>
    private static string? ToInvoiceTypeCode(string? type) => type switch
    {
        null => null,
        "Sales" => "SATIS",
        "Return" => "IADE",
        "Tax" => "TEVKIFAT",
        "Exception" => "ISTISNA",
        "TaxBase" => "OZELMATRAH",
        "ExportSaved" => "IHRACKAYITLI",
        "Sgk" => "SGK",
        "Broker" => "KOMISYONCU",
        "HksSales" => "HKSSATIS",
        "HksBroker" => "HKSKOMISYONCU",
        "WithholdingReturn" => "TEVKIFATIADE",
        "Accomodation" => "KONAKLAMAVERGISI",
        "Charge" => "SARJ",
        "ChargeInstant" => "SARJANLIK",
        "TechSupport" => "TEKNOLOJIDESTEK",
        _ => type
    };

    /// <summary>Bien reads its query dates without a zone, as Turkey's time.</summary>
    private static string BienTime(DateTime utc) =>
        (DateTime.SpecifyKind(utc, DateTimeKind.Utc) + TurkeyOffset).ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);

    private static readonly TimeSpan TurkeyOffset = TimeSpan.FromHours(3);

    /// <summary>
    /// The scenario is chosen by us, not left to Bien: the document's series and number already belong to
    /// e-invoice or e-archive. E-archive goes to no inbox, so it carries no alias. Bien's own e-mails stay off.
    /// </summary>
    internal static XElement ToInvoiceInfo(InvoiceDocument document, SellerParty seller, DateTime nowUtc)
    {
        var ubl = UblInvoiceWriter.Write(document, seller);
        var eInvoice = document.DocumentKind == EDocumentKind.EInvoice;
        var buyer = document.Buyer;

        return new XElement(Service + "InvoiceInfo",
            new XAttribute("LocalDocumentId", document.DocumentNumber),
            new XElement(Service + "Invoice", ubl.Attributes(), ubl.Elements()),
            new XElement(Service + "TargetCustomer",
                new XAttribute("VknTckn", buyer.TaxNumber),
                eInvoice && !string.IsNullOrWhiteSpace(buyer.PkAlias) ? new XAttribute("Alias", buyer.PkAlias) : null,
                new XAttribute("Title", buyer.Name)),
            eInvoice ? null : new XElement(Service + "EArchiveInvoiceInfo", new XAttribute("DeliveryType", "Electronic")),
            new XElement(Service + "Scenario", eInvoice ? "eInvoice" : "eArchive"),
            new XElement(Service + "Notification",
                new XElement(Service + "Mailing", new XAttribute("EnableNotification", "false"))),
            new XElement(Service + "CreateDateUtc", XmlConvert.ToString(nowUtc, XmlDateTimeSerializationMode.Utc)));
    }

    /// <summary>Bien's InvoiceStatus values, from its service description.</summary>
    internal static DocumentStatus ToStatus(XElement status)
    {
        var name = status.Attribute("Status")?.Value ?? "";
        var state = name switch
        {
            "SentToGib" or "WaitingForAprovement" => DocumentState.Delivered,
            "Approved" => DocumentState.Accepted,
            "Declined" or "Return" => DocumentState.Rejected,
            "Error" => DocumentState.Failed,
            "Canceled" or "EArchivedCanceled" => DocumentState.Cancelled,
            _ => DocumentState.Processing
        };

        var code = status.Attribute("StatusCode")?.Value;
        var message = status.Attribute("Message")?.Value;
        return new DocumentStatus(state, code is null or "0" ? name : $"{name} ({code})",
            string.IsNullOrWhiteSpace(message) ? null : message.Trim());
    }

    /// <summary>Bien's DespatchStatus values; a receipt advice from the receiver reads as accepted.</summary>
    internal static DocumentStatus ToDespatchStatus(XElement status)
    {
        var name = status.Attribute("StatusEnum")?.Value ?? "";
        var state = name switch
        {
            "SentToGib" or "WaitingForApprovement" => DocumentState.Delivered,
            "Approved" or "PartialApproved" => DocumentState.Accepted,
            "Error" => DocumentState.Failed,
            "Canceled" or "Deleted" => DocumentState.Cancelled,
            _ => DocumentState.Processing
        };

        var code = status.Attribute("StatusCode")?.Value;
        var message = status.Attribute("Message")?.Value;
        return new DocumentStatus(state, code is null or "0" ? name : $"{name} ({code})",
            string.IsNullOrWhiteSpace(message) ? null : message.Trim());
    }

    /// <summary>Bien ends its messages with "." and the username, which says nothing to the person reading them.</summary>
    private static string? Clean(string? message, EInvoiceCredentials account)
    {
        var text = message?.Trim();
        var suffix = "." + account.Username;
        if (text is not null && text.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
        {
            text = text[..^suffix.Length].TrimEnd();
        }

        return string.IsNullOrEmpty(text) ? null : text;
    }

    private Uri Endpoint(EInvoiceCredentials account) => new(account.IsTestMode ? _options.TestUrl : _options.ProductionUrl);

    private const string DespatchContract = "IDespatchIntegration";

    /// <summary>The despatch service lives beside the invoice one: .../Services/Integration → .../Services/DespatchIntegration.</summary>
    private Uri DespatchEndpoint(EInvoiceCredentials account)
    {
        var url = (account.IsTestMode ? _options.TestUrl : _options.ProductionUrl).TrimEnd('/');
        return new Uri(url[..(url.LastIndexOf('/') + 1)] + "DespatchIntegration");
    }

    private static bool IsTrue(XAttribute? attribute) =>
        string.Equals(attribute?.Value, "true", StringComparison.OrdinalIgnoreCase);

    /// <summary>A live alias has no delete date, or one still ahead.</summary>
    private static bool IsDeleted(string? deleteDate, DateTime now) =>
        DateTime.TryParse(deleteDate, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
            out var deleted) && deleted.Year > 1 && deleted <= now;
}
