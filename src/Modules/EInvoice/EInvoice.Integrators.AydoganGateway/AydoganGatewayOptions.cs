namespace EInvoice.Integrators.AydoganGateway;

public class AydoganGatewayOptions
{
    public const string Section = "EInvoice:Integrators:AydoganGateway";

    public string ProductionUrl { get; set; } = "https://saas-einvoice-api.aydogan-yazilim.com/";
    public string TestUrl { get; set; } = "https://saas-einvoice-api.aydogan-yazilim.com/";
}
