using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using EInvoice.Abstractions;
using EInvoice.Ubl;
using Finance.Contracts;
using Microsoft.Extensions.Options;
using TenantManagement.Contracts;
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
public class BienIntegrator : IEInvoiceIntegrator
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
        var result = await _soap.CallAsync(Endpoint(account), account, "SendInvoice",
            new XElement(Service + "invoices", invoice), cancellationToken);
        if (!Succeeded(result))
        {
            throw new IntegratorRejectedException(Clean(Message(result), account) ?? "Bien refused the document without a reason.");
        }

        // The number and ETTN are ours; an integrator that answers with others has not sent this document.
        var identity = result.Element(Service + "Value");
        var id = identity?.Attribute("Id")?.Value;
        if (!Guid.TryParse(id, out var ettn) || ettn != document.Ettn)
        {
            throw new IntegratorRejectedException($"Bien answered with another ETTN ({id ?? "none"}).");
        }

        var number = identity!.Attribute("Number")?.Value;
        return new SendResult(id, number is { Length: > 0 } && number != document.DocumentNumber
            ? $"Bien numbered the document {number}."
            : Clean(Message(result), account));
    }

    /// <summary>Bien answers an unknown ETTN with an empty result rather than a fault.</summary>
    public async Task<DocumentStatus?> GetStatusAsync(EInvoiceCredentials account, Guid ettn, EDocumentKind kind,
        CancellationToken cancellationToken)
    {
        var result = await _soap.CallAsync(Endpoint(account), account, "QueryOutboxInvoiceStatus",
            new XElement(Service + "invoiceIds", new XElement(Service + "string", ettn.ToString())), cancellationToken);
        var status = Succeeded(result) ? result.Element(Service + "Value") : null;
        return status is null ? null : ToStatus(status);
    }

    public async Task<DocumentFile> GetPdfAsync(EInvoiceCredentials account, Guid ettn, EDocumentKind kind,
        CancellationToken cancellationToken)
    {
        var result = await _soap.CallAsync(Endpoint(account), account, "GetOutboxInvoicePdf",
            new XElement(Service + "invoiceId", ettn.ToString()), cancellationToken);
        var data = Succeeded(result) ? result.Element(Service + "Value")?.Element(Service + "Data")?.Value : null;
        if (string.IsNullOrWhiteSpace(data))
        {
            throw new IntegratorRejectedException(Clean(Message(result), account) ?? "Bien has no PDF for this document.");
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

    private static bool IsTrue(XAttribute? attribute) =>
        string.Equals(attribute?.Value, "true", StringComparison.OrdinalIgnoreCase);

    /// <summary>A live alias has no delete date, or one still ahead.</summary>
    private static bool IsDeleted(string? deleteDate, DateTime now) =>
        DateTime.TryParse(deleteDate, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
            out var deleted) && deleted.Year > 1 && deleted <= now;
}
