using System.Globalization;
using System.Net;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using EInvoice.Abstractions;
using TenantManagement.Contracts;

namespace EInvoice.Integrators.Bien;

/// <summary>
/// Bien's SOAP 1.1 service, called without generated proxies: an envelope with a WS-Security username token over
/// HTTPS, as its binding (TransportWithMessageCredential) asks. The password goes only into that header; it is
/// never put in an exception message or a log.
/// </summary>
internal sealed class BienSoapClient
{
    public static readonly XNamespace Soap = "http://schemas.xmlsoap.org/soap/envelope/";
    public static readonly XNamespace Service = "http://tempuri.org/";

    private static readonly XNamespace Wsse = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd";
    private static readonly XNamespace Wsu = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-utility-1.0.xsd";
    private const string PasswordText =
        "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-username-token-profile-1.0#PasswordText";

    private static readonly TimeSpan MessageLifetime = TimeSpan.FromMinutes(5);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly TimeProvider _time;

    public BienSoapClient(IHttpClientFactory httpClientFactory, TimeProvider time)
    {
        _httpClientFactory = httpClientFactory;
        _time = time;
    }

    /// <summary>
    /// Calls one operation of the Integration service and returns its result element. A refusal of the account or
    /// of the request throws <see cref="IntegratorRejectedException"/>; anything that may pass later throws
    /// <see cref="IntegratorUnavailableException"/>. The result's own IsSucceded is left to the caller.
    /// </summary>
    /// <param name="contract">The service contract: IIntegration for invoices, IDespatchIntegration for despatches.</param>
    public async Task<XElement> CallAsync(Uri endpoint, EInvoiceCredentials account, string operation, object? arguments,
        CancellationToken cancellationToken, string contract = "IIntegration")
    {
        var envelope = Envelope(account, new XElement(Service + operation, arguments));
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(envelope.ToString(SaveOptions.DisableFormatting), Encoding.UTF8, "text/xml")
        };
        request.Headers.TryAddWithoutValidation("SOAPAction", $"\"http://tempuri.org/{contract}/{operation}\"");

        HttpResponseMessage response;
        try
        {
            response = await _httpClientFactory.CreateClient(BienIntegrator.HttpClientName).SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new IntegratorUnavailableException("Bien'e ulaşılamadı.", exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new IntegratorUnavailableException("Bien zamanında yanıt vermedi.", exception);
        }

        using (response)
        {
            var body = Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            if (body?.Descendants(Soap + "Fault").FirstOrDefault() is { } fault)
            {
                throw FromFault(fault);
            }

            if (!response.IsSuccessStatusCode || body is null)
            {
                throw FromStatus(response.StatusCode);
            }

            return body.Descendants(Service + operation + "Result").FirstOrDefault()
                   ?? throw new IntegratorUnavailableException($"Bien {operation} işlemine sonuçsuz yanıt verdi.");
        }
    }

    public static bool Succeeded(XElement result) =>
        string.Equals(result.Attribute("IsSucceded")?.Value, "true", StringComparison.OrdinalIgnoreCase);

    public static string? Message(XElement result) =>
        result.Attribute("Message")?.Value is { Length: > 0 } message ? message.Trim() : null;

    private XDocument Envelope(EInvoiceCredentials account, XElement call)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        return new XDocument(
            new XElement(Soap + "Envelope",
                new XAttribute(XNamespace.Xmlns + "s", Soap),
                new XElement(Soap + "Header",
                    new XElement(Wsse + "Security",
                        new XAttribute(XNamespace.Xmlns + "o", Wsse),
                        new XAttribute(XNamespace.Xmlns + "u", Wsu),
                        new XAttribute(Soap + "mustUnderstand", "1"),
                        new XElement(Wsu + "Timestamp",
                            new XAttribute(Wsu + "Id", "_0"),
                            new XElement(Wsu + "Created", Time(now)),
                            new XElement(Wsu + "Expires", Time(now + MessageLifetime))),
                        new XElement(Wsse + "UsernameToken",
                            new XAttribute(Wsu + "Id", $"uuid-{Guid.NewGuid()}-1"),
                            new XElement(Wsse + "Username", account.Username),
                            new XElement(Wsse + "Password", new XAttribute("Type", PasswordText), account.Password)))),
                new XElement(Soap + "Body", call)));
    }

    private static string Time(DateTime utc) => utc.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    private static XDocument? Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        try
        {
            return XDocument.Parse(text);
        }
        catch (XmlException)
        {
            return null;
        }
    }

    /// <summary>
    /// Bien reports a wrong username or password as a client fault whose text names the user and the caller's IP
    /// address; other client faults are bad requests, and any other fault went wrong on Bien's side.
    /// </summary>
    private static Exception FromFault(XElement fault)
    {
        var code = fault.Element("faultcode")?.Value ?? "";
        var reason = fault.Element("faultstring")?.Value.Trim() is { Length: > 0 } text ? text : "no reason given";
        var localCode = code[(code.IndexOf(':') + 1)..];

        if (localCode is "InvalidSecurity" or "FailedAuthentication" or "InvalidSecurityToken"
            || reason.Contains("yetkiniz yok", StringComparison.OrdinalIgnoreCase))
        {
            return new IntegratorRejectedException("Bien e-fatura kullanıcı adını ya da şifresini kabul etmedi.");
        }

        return localCode == "Client"
            ? new IntegratorRejectedException($"Bien isteği reddetti: {reason}")
            : new IntegratorUnavailableException($"Bien failed: {reason}");
    }

    private static Exception FromStatus(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
            new IntegratorRejectedException("Bien e-fatura kullanıcı adını ya da şifresini kabul etmedi."),
        HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests or >= HttpStatusCode.InternalServerError =>
            new IntegratorUnavailableException($"Bien {(int)status} koduyla yanıt verdi."),
        >= HttpStatusCode.BadRequest => new IntegratorRejectedException($"Bien isteği reddetti ({(int)status})."),
        _ => new IntegratorUnavailableException($"Bien SOAP mesajı olmadan {(int)status} koduyla yanıt verdi.")
    };
}
