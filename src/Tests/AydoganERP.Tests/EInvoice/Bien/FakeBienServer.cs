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

    private static readonly Lazy<XmlSchemaSet> Schemas = new(LoadSchemas);

    private readonly ConcurrentDictionary<Guid, string> _statuses = new();

    /// <summary>InvoiceInfo elements as received.</summary>
    public ConcurrentQueue<XElement> SentInvoices { get; } = new();
    public ConcurrentQueue<Uri> Requests { get; } = new();
    public ConcurrentQueue<XDocument> Envelopes { get; } = new();

    /// <summary>Schema errors of the requests received; a test that sends something asserts it stays empty.</summary>
    public ConcurrentQueue<string> SchemaErrors { get; } = new();

    public void SetStatus(Guid ettn, string status) => _statuses[ettn] = status;

    public int SendCount(Guid ettn) => SentInvoices.Count(i => Ettn(i) == ettn);

    public static XElement Ubl(XElement invoiceInfo) => invoiceInfo.Element(Tns + "Invoice")!;

    public static byte[] Pdf(Guid ettn) => Encoding.UTF8.GetBytes($"%PDF-1.4 bien {ettn}");

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Enqueue(request.RequestUri!);
        var envelope = XDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
        Envelopes.Enqueue(envelope);

        var token = envelope.Descendants(Wsse + "UsernameToken").SingleOrDefault();
        if (token?.Element(Wsse + "Username")?.Value != Username || token.Element(Wsse + "Password")?.Value != Password)
        {
            // What Bien's test service answers.
            return Fault("s:Client", $"Bu sisteme erişmek için gerekli yetkiniz yok, Kullanıcı: {token?.Element(Wsse + "Username")?.Value}, Ip: 203.0.113.7");
        }

        var call = envelope.Root!.Element(Soap + "Body")!.Elements().Single();
        Validate(call);
        var action = request.Headers.GetValues("SOAPAction").Single();
        if (action != $"\"http://tempuri.org/IIntegration/{call.Name.LocalName}\"")
        {
            return Fault("s:Client", $"The SOAPAction {action} does not match the body.");
        }

        return call.Name.LocalName switch
        {
            "SendInvoice" => Send(call),
            "QueryOutboxInvoiceStatus" => Status(call),
            "GetOutboxInvoicePdf" => PdfOf(call),
            "GetUserAliasses" => Aliases(call),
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

        SentInvoices.Enqueue(info);
        _statuses.TryAdd(ettn, "Queued");
        if (name.Contains("KAYIP"))
        {
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        }

        var id = name.Contains("BASKA") ? Guid.NewGuid() : ettn;
        return Result("SendInvoice", true, null, new XElement(Tns + "Value",
            new XAttribute("Id", id), new XAttribute("Number", ubl.Element(Cbc + "ID")!.Value),
            new XAttribute("InvoiceScenario", "eInvoice")));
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

    private static Guid Ettn(XElement info) => Guid.Parse(Ubl(info).Element(Cbc + "UUID")!.Value);

    private static HttpResponseMessage Result(string operation, bool succeeded, string? message, XElement? value = null) =>
        Xml(HttpStatusCode.OK, new XElement(Tns + operation + "Response",
            new XElement(Tns + operation + "Result",
                new XAttribute("IsSucceded", succeeded ? "true" : "false"),
                message is null ? null : new XAttribute("Message", message),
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

    private void Validate(XElement call)
    {
        new XDocument(new XElement(call)).Validate(Schemas.Value, (_, e) => SchemaErrors.Enqueue($"{call.Name.LocalName}: {e.Message}"));
    }

    /// <summary>The service description's schemas, each given the namespace declarations it inherits.</summary>
    private static XmlSchemaSet LoadSchemas()
    {
        var wsdl = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "EInvoice", "Bien", "BienIntegration.wsdl"));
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
