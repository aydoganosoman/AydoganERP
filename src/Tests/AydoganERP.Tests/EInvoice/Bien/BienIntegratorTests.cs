using System.Xml.Linq;
using EInvoice.Abstractions;
using EInvoice.Abstractions.Enums;
using EInvoice.Integrators.Bien;
using Finance.Contracts;
using Finance.Contracts.Enums;
using Microsoft.Extensions.Options;
using TenantManagement.Contracts;
using static AydoganERP.Tests.EInvoice.EDocumentSamples;

namespace AydoganERP.Tests.EInvoice.Bien;

public class BienIntegratorTests
{
    private static readonly XNamespace Tns = "http://tempuri.org/";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
    private static readonly XNamespace Wsse = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd";

    private readonly FakeBienServer _server = new();
    private readonly BienIntegrator _integrator;

    public BienIntegratorTests()
    {
        var options = Options.Create(new BienOptions { ProductionUrl = "https://prod.bien.test/Integration", TestUrl = "https://test.bien.test/Integration" });
        _integrator = new BienIntegrator(new FakeHttpClientFactory(_server), options, TimeProvider.System);
    }

    private static EInvoiceCredentials Account(bool testMode = true, string password = FakeBienServer.Password) =>
        new("bien", FakeBienServer.Username, password, null, testMode);

    private static string Text(XElement parent, params XName[] path) =>
        path.Aggregate(parent, (element, name) => element.Element(name)!).Value;

    [Fact]
    public async Task Send_WritesUblTr_InTurkishTime_WithOurNumberAndEttn()
    {
        var document = Document();

        var result = await _integrator.SendAsync(Account(), document, Seller, CancellationToken.None);

        Assert.Empty(_server.SchemaErrors);
        Assert.Equal(document.Ettn.ToString(), result.ProviderReference);
        var info = Assert.Single(_server.SentInvoices);
        Assert.Equal("ABC2026000000001", info.Attribute("LocalDocumentId")!.Value);
        Assert.Equal("eInvoice", info.Element(Tns + "Scenario")!.Value);
        Assert.Equal("urn:mail:defaultpk@alici.com", info.Element(Tns + "TargetCustomer")!.Attribute("Alias")!.Value);
        Assert.Equal("false", info.Element(Tns + "Notification")!.Element(Tns + "Mailing")!.Attribute("EnableNotification")!.Value);

        var ubl = FakeBienServer.Ubl(info);
        Assert.Equal("TR1.2", Text(ubl, Cbc + "CustomizationID"));
        Assert.Equal("TEMELFATURA", Text(ubl, Cbc + "ProfileID"));
        Assert.Equal("SATIS", Text(ubl, Cbc + "InvoiceTypeCode"));
        Assert.Equal("ABC2026000000001", Text(ubl, Cbc + "ID"));
        Assert.Equal(document.Ettn.ToString(), Text(ubl, Cbc + "UUID"));
        Assert.Equal("2027-01-01", Text(ubl, Cbc + "IssueDate"));
        Assert.Equal("01:30:00", Text(ubl, Cbc + "IssueTime"));

        var supplier = ubl.Element(Cac + "AccountingSupplierParty")!.Element(Cac + "Party")!;
        var ids = supplier.Elements(Cac + "PartyIdentification").Select(i => i.Element(Cbc + "ID")!)
            .ToDictionary(i => i.Attribute("schemeID")!.Value, i => i.Value);
        Assert.Equal("9876543210", ids["VKN"]);
        Assert.Equal("0123456789000015", ids["MERSISNO"]);
        Assert.Equal("Aydoğan Yazılım A.Ş.", Text(supplier, Cac + "PartyName", Cbc + "Name"));
        Assert.Equal("Beşiktaş", Text(supplier, Cac + "PostalAddress", Cbc + "CitySubdivisionName"));
        Assert.Equal("Beşiktaş", Text(supplier, Cac + "PartyTaxScheme", Cac + "TaxScheme", Cbc + "Name"));
        Assert.Equal("9876543210", Text(ubl, Cac + "Signature", Cbc + "ID"));

        var line = ubl.Element(Cac + "InvoiceLine")!;
        Assert.Equal("89.99", Text(line, Cbc + "LineExtensionAmount"));
        Assert.Equal("C62", line.Element(Cbc + "InvoicedQuantity")!.Attribute("unitCode")!.Value);
        Assert.Equal("10.00", Text(line, Cac + "AllowanceCharge", Cbc + "Amount"));
        Assert.Equal("99.99", Text(line, Cac + "AllowanceCharge", Cbc + "BaseAmount"));
        Assert.Equal("0.1", Text(line, Cac + "AllowanceCharge", Cbc + "MultiplierFactorNumeric"));
        Assert.Equal("P-1", Text(line, Cac + "Item", Cac + "SellersItemIdentification", Cbc + "ID"));

        Assert.Equal("18.00", Text(ubl, Cac + "TaxTotal", Cbc + "TaxAmount"));
        Assert.Equal("89.99", Text(ubl, Cac + "TaxTotal", Cac + "TaxSubtotal", Cbc + "TaxableAmount"));
        Assert.Equal("0015", Text(ubl, Cac + "TaxTotal", Cac + "TaxSubtotal", Cac + "TaxCategory", Cac + "TaxScheme", Cbc + "TaxTypeCode"));
        Assert.Equal("99.99", Text(ubl, Cac + "LegalMonetaryTotal", Cbc + "LineExtensionAmount"));
        Assert.Equal("89.99", Text(ubl, Cac + "LegalMonetaryTotal", Cbc + "TaxExclusiveAmount"));
        Assert.Equal("107.99", Text(ubl, Cac + "LegalMonetaryTotal", Cbc + "PayableAmount"));
        Assert.All(_server.Requests, uri => Assert.Equal("test.bien.test", uri.Host));
    }

    [Fact]
    public async Task SchemaCheck_CatchesAnElementOutOfPlace()
    {
        var info = BienIntegrator.ToInvoiceInfo(Document(), Seller, DateTime.UtcNow);
        var ubl = info.Element(Tns + "Invoice")!;
        var uuid = ubl.Element(Cbc + "UUID")!;
        uuid.Remove();
        ubl.Element(Cbc + "ProfileID")!.AddBeforeSelf(uuid);
        XNamespace soap = "http://schemas.xmlsoap.org/soap/envelope/";
        var envelope = new XElement(soap + "Envelope",
            new XElement(soap + "Header", new XElement(Wsse + "Security", new XElement(Wsse + "UsernameToken",
                new XElement(Wsse + "Username", FakeBienServer.Username), new XElement(Wsse + "Password", FakeBienServer.Password)))),
            new XElement(soap + "Body", new XElement(Tns + "SendInvoice", new XElement(Tns + "invoices", info))));
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://test.bien.test/Integration")
        {
            Content = new StringContent(envelope.ToString())
        };
        request.Headers.Add("SOAPAction", "\"http://tempuri.org/IIntegration/SendInvoice\"");

        await new HttpClient(_server).SendAsync(request);

        Assert.Contains(_server.SchemaErrors, error => error.Contains("invalid child element"));
    }

    [Fact]
    public async Task Account_GoesInAUsernameToken()
    {
        await _integrator.SendAsync(Account(), Document(), Seller, CancellationToken.None);

        var token = _server.Envelopes.Single().Descendants(Wsse + "UsernameToken").Single();
        Assert.Equal(FakeBienServer.Username, token.Element(Wsse + "Username")!.Value);
        Assert.EndsWith("#PasswordText", token.Element(Wsse + "Password")!.Attribute("Type")!.Value);
        Assert.NotNull(_server.Envelopes.Single().Descendants(Wsse + "Security").Single().Elements().First(e => e.Name.LocalName == "Timestamp"));
    }

    [Fact]
    public async Task EArchive_CarriesNoAlias_AndAPersonBuyerIsSplit()
    {
        await _integrator.SendAsync(Account(), Document("Ayşe Nur Yılmaz", "12345678901", EDocumentKind.EArchive,
            DocumentScenario.EArchive), Seller, CancellationToken.None);

        Assert.Empty(_server.SchemaErrors);
        var info = Assert.Single(_server.SentInvoices);
        Assert.Equal("eArchive", info.Element(Tns + "Scenario")!.Value);
        Assert.Null(info.Element(Tns + "TargetCustomer")!.Attribute("Alias"));
        Assert.Equal("Electronic", info.Element(Tns + "EArchiveInvoiceInfo")!.Attribute("DeliveryType")!.Value);

        var ubl = FakeBienServer.Ubl(info);
        Assert.Equal("EARSIVFATURA", Text(ubl, Cbc + "ProfileID"));
        var buyer = ubl.Element(Cac + "AccountingCustomerParty")!.Element(Cac + "Party")!;
        Assert.Equal("TCKN", buyer.Element(Cac + "PartyIdentification")!.Element(Cbc + "ID")!.Attribute("schemeID")!.Value);
        Assert.Null(buyer.Element(Cac + "PartyName"));
        Assert.Equal("Ayşe Nur", Text(buyer, Cac + "Person", Cbc + "FirstName"));
        Assert.Equal("Yılmaz", Text(buyer, Cac + "Person", Cbc + "FamilyName"));
    }

    [Fact]
    public async Task WithholdingReturnAndForeignCurrency_FollowTheSchema()
    {
        var withholding = Document() with
        {
            Kind = DocumentInvoiceKind.Withholding, WithholdingTotal = 9m, PayableTotal = 98.99m,
            Lines = [Document().Lines[0] with { WithholdingCode = "602", WithholdingRate = 50, WithholdingAmount = 9m }]
        };
        var returned = Document() with
        {
            Kind = DocumentInvoiceKind.Return, ReturnInvoiceNumber = "ABC2026000000000",
            ReturnInvoiceDate = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc)
        };
        var exempt = Document() with
        {
            Kind = DocumentInvoiceKind.Exception, CurrencyCode = "USD", ExchangeRate = 34.5m, VatTotal = 0, Total = 89.99m,
            PayableTotal = 89.99m,
            Lines = [Document().Lines[0] with { VatRate = 0, VatAmount = 0, VatExemptionCode = "301", VatExemptionReason = "11/1-a Mal ihracatı" }]
        };

        foreach (var document in new[] { withholding, returned, exempt })
        {
            await _integrator.SendAsync(Account(), document, Seller, CancellationToken.None);
        }

        Assert.Empty(_server.SchemaErrors);
        var ubls = _server.SentInvoices.Select(FakeBienServer.Ubl).ToList();
        Assert.Equal("602", Text(ubls[0], Cac + "WithholdingTaxTotal", Cac + "TaxSubtotal", Cac + "TaxCategory", Cac + "TaxScheme", Cbc + "TaxTypeCode"));
        Assert.Equal("18.00", Text(ubls[0], Cac + "WithholdingTaxTotal", Cac + "TaxSubtotal", Cbc + "TaxableAmount"));
        Assert.Equal("9.00", Text(ubls[0], Cac + "InvoiceLine", Cac + "WithholdingTaxTotal", Cbc + "TaxAmount"));
        Assert.Equal("98.99", Text(ubls[0], Cac + "LegalMonetaryTotal", Cbc + "PayableAmount"));
        Assert.Equal("ABC2026000000000", Text(ubls[1], Cac + "BillingReference", Cac + "InvoiceDocumentReference", Cbc + "ID"));
        Assert.Equal("2026-12-01", Text(ubls[1], Cac + "BillingReference", Cac + "InvoiceDocumentReference", Cbc + "IssueDate"));
        Assert.Equal("IADE", Text(ubls[1], Cac + "BillingReference", Cac + "InvoiceDocumentReference", Cbc + "DocumentTypeCode"));
        Assert.Equal("IADE", Text(ubls[1], Cbc + "InvoiceTypeCode"));
        Assert.Equal("USD", Text(ubls[2], Cbc + "DocumentCurrencyCode"));
        Assert.Equal("34.5", Text(ubls[2], Cac + "PricingExchangeRate", Cbc + "CalculationRate"));
        Assert.Equal("USD", ubls[2].Element(Cac + "LegalMonetaryTotal")!.Element(Cbc + "PayableAmount")!.Attribute("currencyID")!.Value);
        Assert.Equal("301", Text(ubls[2], Cac + "TaxTotal", Cac + "TaxSubtotal", Cac + "TaxCategory", Cbc + "TaxExemptionReasonCode"));
    }

    [Fact]
    public async Task Export_GoesToCustoms_NamingTheBuyerAbroad_AndHowTheGoodsTravel()
    {
        var foreign = Document().Buyer with
        {
            TaxNumber = "", Name = "Acme GmbH", Country = "Almanya", City = "Berlin", District = "", AddressLine = "Hauptstr. 1"
        };
        var document = Document() with
        {
            DocumentKind = EDocumentKind.EInvoice, Scenario = DocumentScenario.Export, Kind = DocumentInvoiceKind.Exception,
            CurrencyCode = "EUR", ExchangeRate = 37.2m,
            Export = new InvoiceDocumentExport(foreign, "FOB", "1"),
            Lines = [Document().Lines[0] with { VatRate = 0, VatAmount = 0, VatExemptionCode = "301", CustomsCode = "847130000000" }]
        };

        await _integrator.SendAsync(Account(), document, Seller, CancellationToken.None);

        Assert.Empty(_server.SchemaErrors);
        var ubl = FakeBienServer.Ubl(Assert.Single(_server.SentInvoices));
        var buyer = ubl.Element(Cac + "BuyerCustomerParty")!.Element(Cac + "Party")!;
        Assert.Equal("EXPORT", Text(buyer, Cac + "PartyIdentification", Cbc + "ID"));
        Assert.Equal("Acme GmbH", Text(buyer, Cac + "PartyLegalEntity", Cbc + "RegistrationName"));
        Assert.Equal("Berlin", Text(buyer, Cac + "PostalAddress", Cbc + "CitySubdivisionName"));
        var delivery = ubl.Element(Cac + "InvoiceLine")!.Element(Cac + "Delivery")!;
        Assert.Equal("Almanya", Text(delivery, Cac + "DeliveryAddress", Cac + "Country", Cbc + "Name"));
        Assert.Equal("FOB", Text(delivery, Cac + "DeliveryTerms", Cbc + "ID"));
        Assert.Equal("847130000000", Text(delivery, Cac + "Shipment", Cac + "GoodsItem", Cbc + "RequiredCustomsID"));
        Assert.Equal("1", Text(delivery, Cac + "Shipment", Cac + "ShipmentStage", Cbc + "TransportModeCode"));
    }

    [Fact]
    public async Task SellerWithoutTaxNumberOrPlace_IsRefusedBeforeSending()
    {
        var error = await Assert.ThrowsAsync<IntegratorRejectedException>(() => _integrator.SendAsync(Account(), Document(),
            Seller with { TaxNumber = null, District = " " }, CancellationToken.None));

        Assert.Contains("vergi numarası", error.Message);
        Assert.Contains("ilçe", error.Message);
        Assert.Empty(_server.Requests);
    }

    [Fact]
    public async Task WrongPassword_IsARefusal_ThatNeverEchoesThePassword()
    {
        var error = await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _integrator.SendAsync(Account(password: "Yanlis-Sifre-9"), Document(), Seller, CancellationToken.None));

        Assert.DoesNotContain("Yanlis-Sifre-9", error.ToString());
        Assert.Equal("Bien e-fatura kullanıcı adını ya da şifresini kabul etmedi.", error.Message);
    }

    [Fact]
    public async Task RefusedDocument_CarriesBiensReason()
    {
        var error = await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _integrator.SendAsync(Account(), Document("REDDET Ltd."), Seller, CancellationToken.None));

        Assert.Equal("Alıcı etiketi bulunamadı.", error.Message);
    }

    [Fact]
    public async Task AnswerWithAnotherEttn_IsARefusal()
    {
        await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _integrator.SendAsync(Account(), Document("BASKA Ltd."), Seller, CancellationToken.None));
    }

    [Fact]
    public async Task ServerError_IsTemporary()
    {
        await Assert.ThrowsAsync<IntegratorUnavailableException>(() =>
            _integrator.SendAsync(Account(), Document("MESGUL Ltd."), Seller, CancellationToken.None));
    }

    [Theory]
    [InlineData("Queued", DocumentState.Processing)]
    [InlineData("Processing", DocumentState.Processing)]
    [InlineData("SentToGib", DocumentState.Delivered)]
    [InlineData("WaitingForAprovement", DocumentState.Delivered)]
    [InlineData("Approved", DocumentState.Accepted)]
    [InlineData("Declined", DocumentState.Rejected)]
    [InlineData("Return", DocumentState.Rejected)]
    [InlineData("Error", DocumentState.Failed)]
    [InlineData("EArchivedCanceled", DocumentState.Cancelled)]
    public async Task Status_IsTranslated(string bienStatus, DocumentState expected)
    {
        var ettn = Guid.NewGuid();
        _server.SetStatus(ettn, bienStatus);

        var status = await _integrator.GetStatusAsync(Account(), ettn, EDocumentKind.EInvoice, CancellationToken.None);

        Assert.Empty(_server.SchemaErrors);
        Assert.Equal(expected, status!.State);
        Assert.StartsWith(bienStatus, status.ProviderStatus);
    }

    [Fact]
    public async Task DeclinedStatus_KeepsCodeAndReason()
    {
        var ettn = Guid.NewGuid();
        _server.SetStatus(ettn, "Declined");

        var status = await _integrator.GetStatusAsync(Account(), ettn, EDocumentKind.EInvoice, CancellationToken.None);

        Assert.Equal("Declined (1220)", status!.ProviderStatus);
        Assert.Equal("Mal eksik.", status.Detail);
    }

    [Fact]
    public async Task UnknownDocument_HasNoStatus()
    {
        Assert.Null(await _integrator.GetStatusAsync(Account(), Guid.NewGuid(), EDocumentKind.EInvoice, CancellationToken.None));
    }

    [Fact]
    public async Task Pdf_IsDecoded()
    {
        var ettn = Guid.NewGuid();
        _server.SetStatus(ettn, "SentToGib");

        var file = await _integrator.GetPdfAsync(Account(), ettn, EDocumentKind.EInvoice, CancellationToken.None);

        Assert.Equal("application/pdf", file.ContentType);
        Assert.Equal(FakeBienServer.Pdf(ettn), file.Content);
        var unknown = Guid.NewGuid();
        var error = await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _integrator.GetPdfAsync(Account(), unknown, EDocumentKind.EInvoice, CancellationToken.None));
        Assert.Equal($"İlgili fatura bulunamadı. Fatura Id:{unknown}", error.Message);
    }

    [Fact]
    public async Task Taxpayer_ListsOnlyLiveInboxAliases()
    {
        var taxpayer = await _integrator.FindTaxpayerAsync(Account(), FakeBienServer.KnownTaxpayer, CancellationToken.None);

        Assert.Equal("Kayıtlı Mükellef A.Ş.", taxpayer!.Name);
        Assert.Equal(["urn:mail:defaultpk@kayitli.com"], taxpayer.Aliases);
        Assert.Null(await _integrator.FindTaxpayerAsync(Account(), "2222222222", CancellationToken.None));
        Assert.Empty(_server.SchemaErrors);
    }

    [Fact]
    public async Task ProductionAccount_UsesTheProductionAddress()
    {
        await _integrator.SendAsync(Account(testMode: false), Document(), Seller, CancellationToken.None);

        Assert.All(_server.Requests, uri => Assert.Equal("prod.bien.test", uri.Host));
    }
}
