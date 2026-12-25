using System.Xml.Linq;
using AydoganERP.Tests.EInvoice.Bien;
using BuildingBlocks.Domain.Common;
using EInvoice.Abstractions;
using EInvoice.Integrators.Bien;
using EInvoice.Integrators.MySoft;
using Finance.Contracts;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Microsoft.Extensions.Options;
using TenantManagement.Contracts;
using EInvoice.Abstractions.Enums;
using Finance.Contracts.Enums;
using static AydoganERP.Tests.EInvoice.EDocumentSamples;

namespace AydoganERP.Tests.EInvoice;

public class EDespatchTests
{
    private static readonly XNamespace Tns = "http://tempuri.org/";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    private static readonly InvoiceParty Receiver = new("1234567890", "Alıcı A.Ş.", "Kadıköy", null, "İstanbul", "Kadıköy",
        "Moda Cd. 1", null, null, "urn:mail:irsaliyepk@alici.com");

    private static readonly DespatchTransport Driver = new(DriverName: "Ali", DriverSurname: "Yılmaz",
        DriverIdNumber: "12345678901", VehiclePlate: "34 abc 123");

    public static DespatchDocument Document(DespatchDocumentTransport? transport = null, decimal? price = 10m) =>
        new(Guid.NewGuid(), "IRS2026000000001", Guid.NewGuid(),
            new DateTime(2026, 12, 31, 22, 30, 0, DateTimeKind.Utc), new DateTime(2027, 1, 1, 6, 0, 0, DateTimeKind.Utc),
            new InvoiceDocumentParty("1234567890", "Alıcı A.Ş.", "Kadıköy", "Türkiye", "İstanbul", "Kadıköy", "Moda Cd. 1",
                null, null, "urn:mail:irsaliyepk@alici.com"),
            new InvoiceDocumentParty("1234567890", "Alıcı A.Ş.", "Kadıköy", "Türkiye", "Ankara", "Çankaya", "Depo 3",
                null, null, "urn:mail:irsaliyepk@alici.com"),
            transport ?? new DespatchDocumentTransport(null, null, "Ali", "Yılmaz", "12345678901", "34ABC123", "34DRS01", null, null),
            "Kırılacak eşya",
            [new DespatchDocumentLine(1, "P-1", "Ürün", "C62", 3, price, price * 3)],
            "06690");

    private static Despatch Draft(DespatchTransport? transport = null, InvoiceParty? party = null)
    {
        var despatch = Despatch.Create(new DespatchHeader(new DateTime(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc), null, party ?? Receiver, transport ?? Driver,
            DeliveryPostalCode: "34710"));
        despatch.ReplaceLines([new DespatchLineData(null, "Ürün", 2)]);
        return despatch;
    }

    [Fact]
    public void Despatch_WithADriverAndPlate_IsIssued_WithItsEttn()
    {
        var despatch = Draft();

        despatch.Issue("IRS2026000000001");

        Assert.Equal(DespatchStatus.Issued, despatch.Status);
        Assert.NotNull(despatch.Ettn);
        Assert.Equal("34ABC123", despatch.Transport.VehiclePlate);
        Assert.Throws<DomainException>(() => despatch.EnsureCanDelete());
        Assert.Throws<DomainException>(() => despatch.ReplaceLines([]));
    }

    [Fact]
    public void Despatch_NeedsACarrierOrADriverWithPlate_AndAReceiverMailbox()
    {
        var problems = Draft(DespatchTransport.Empty, Receiver with { PkAlias = null }).GetIssueProblems();

        Assert.Contains(problems, p => p.Contains("Taşıyıcı firmayı ya da şoför"));
        Assert.Contains(problems, p => p.Contains("PK etiketi"));
        var noPostalCode = Despatch.Create(new DespatchHeader(new DateTime(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc), null, Receiver, Driver));
        noPostalCode.ReplaceLines([new DespatchLineData(null, "Ürün", 2)]);
        Assert.Contains(noPostalCode.GetIssueProblems(), p => p.Contains("posta kodu"));
        Assert.Contains(Draft(Driver with { DriverIdNumber = "123" }).GetIssueProblems(), p => p.Contains("11 haneli TCKN"));
        Assert.Contains(Draft(new DespatchTransport("1234567890", "Kargo A.Ş.")).GetIssueProblems(), p => p.Contains("il ve ilçe"));
        Assert.Empty(Draft(new DespatchTransport("1234567890", "Kargo A.Ş.", CarrierCity: "İstanbul", CarrierDistrict: "Şişli")).GetIssueProblems());
        Assert.Throws<DomainException>(() => Draft(DespatchTransport.Empty).Issue("IRS2026000000001"));
    }

    [Fact]
    public void Despatch_CannotLeaveBeforeItIsWritten()
    {
        var despatch = Despatch.Create(new DespatchHeader(new DateTime(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 16, 10, 0, 0, DateTimeKind.Utc), null, Receiver, Driver, DeliveryPostalCode: "34710"));
        despatch.ReplaceLines([new DespatchLineData(null, "Ürün", 2)]);

        Assert.Contains(despatch.GetIssueProblems(), p => p.Contains("sevk edilemez"));
    }

    [Fact]
    public async Task Bien_SendsUblTrDespatchAdvice_ToTheDespatchService()
    {
        var server = new FakeBienServer();
        var integrator = new BienIntegrator(new FakeHttpClientFactory(server),
            Options.Create(new BienOptions { ProductionUrl = "https://prod.bien.test/Services/Integration", TestUrl = "https://test.bien.test/Services/Integration" }),
            TimeProvider.System);
        var account = new EInvoiceCredentials("bien", FakeBienServer.Username, FakeBienServer.Password, null, true);
        var document = Document();

        var result = await integrator.SendDespatchAsync(account, document, Seller, CancellationToken.None);

        Assert.Empty(server.SchemaErrors);
        Assert.Equal(document.Ettn.ToString(), result.ProviderReference);
        Assert.Equal("https://test.bien.test/Services/DespatchIntegration", server.Requests.Last().ToString());
        var info = Assert.Single(server.SentDespatches);
        Assert.Equal("urn:mail:irsaliyepk@alici.com", info.Element(Tns + "TargetCustomer")!.Attribute("Alias")!.Value);

        var ubl = FakeBienServer.DespatchUbl(info);
        Assert.Equal("TEMELIRSALIYE", ubl.Element(Cbc + "ProfileID")!.Value);
        Assert.Equal("SEVK", ubl.Element(Cbc + "DespatchAdviceTypeCode")!.Value);
        Assert.Equal("2027-01-01", ubl.Element(Cbc + "IssueDate")!.Value);
        Assert.Equal("01:30:00", ubl.Element(Cbc + "IssueTime")!.Value);
        var shipment = ubl.Element(Cac + "Shipment")!;
        Assert.Equal("30.00", shipment.Element(Cac + "GoodsItem")!.Element(Cbc + "ValueAmount")!.Value);
        Assert.Equal("34ABC123", shipment.Descendants(Cbc + "LicensePlateID").Single().Value);
        Assert.Equal("12345678901", shipment.Descendants(Cac + "DriverPerson").Single().Element(Cbc + "NationalityID")!.Value);
        var deliveryAddress = shipment.Element(Cac + "Delivery")!.Element(Cac + "DeliveryAddress")!;
        Assert.Equal("Ankara", deliveryAddress.Element(Cbc + "CityName")!.Value);
        Assert.Equal("06690", deliveryAddress.Element(Cbc + "PostalZone")!.Value);
        var despatch = shipment.Element(Cac + "Delivery")!.Element(Cac + "Despatch")!;
        Assert.Equal(("2027-01-01", "09:00:00"), (despatch.Element(Cbc + "ActualDespatchDate")!.Value, despatch.Element(Cbc + "ActualDespatchTime")!.Value));
        Assert.Equal("34DRS01", shipment.Descendants(Cbc + "ID").Single(i => i.Attribute("schemeID")?.Value == "DORSEPLAKA").Value);
        var line = Assert.Single(ubl.Elements(Cac + "DespatchLine"));
        Assert.Equal("3", line.Element(Cbc + "DeliveredQuantity")!.Value);

        server.SetStatus(document.Ettn, "Approved");
        var status = await integrator.GetStatusAsync(account, document.Ettn, EDocumentKind.EDespatch, CancellationToken.None);
        Assert.Equal(DocumentState.Accepted, status!.State);
        var pdf = await integrator.GetPdfAsync(account, document.Ettn, EDocumentKind.EDespatch, CancellationToken.None);
        Assert.Equal(FakeBienServer.Pdf(document.Ettn), pdf.Content);
        Assert.Empty(server.SchemaErrors);
    }

    [Fact]
    public async Task Bien_CarrierCompany_IsWrittenAsCarrierParty_WithoutADriver()
    {
        var server = new FakeBienServer();
        var integrator = new BienIntegrator(new FakeHttpClientFactory(server),
            Options.Create(new BienOptions { ProductionUrl = "https://prod.bien.test/Services/Integration", TestUrl = "https://test.bien.test/Services/Integration" }),
            TimeProvider.System);
        var account = new EInvoiceCredentials("bien", FakeBienServer.Username, FakeBienServer.Password, null, true);
        var document = Document(new DespatchDocumentTransport("1234567890", "Kargo A.Ş.", null, null, null, null, null, "İstanbul", "Şişli"), price: null);

        await integrator.SendDespatchAsync(account, document, Seller, CancellationToken.None);

        Assert.Empty(server.SchemaErrors);
        var shipment = FakeBienServer.DespatchUbl(Assert.Single(server.SentDespatches)).Element(Cac + "Shipment")!;
        Assert.Null(shipment.Element(Cac + "ShipmentStage"));
        Assert.Null(shipment.Element(Cac + "GoodsItem"));
        var carrier = shipment.Element(Cac + "Delivery")!.Element(Cac + "CarrierParty")!;
        Assert.Equal("Kargo A.Ş.", carrier.Element(Cac + "PartyName")!.Element(Cbc + "Name")!.Value);
        Assert.Equal("Şişli", carrier.Element(Cac + "PostalAddress")!.Element(Cbc + "CitySubdivisionName")!.Value);
    }

    [Fact]
    public async Task Bien_Refusal_IsRejected_WithoutTheUsername()
    {
        var server = new FakeBienServer();
        var integrator = new BienIntegrator(new FakeHttpClientFactory(server),
            Options.Create(new BienOptions { ProductionUrl = "https://prod.bien.test/Services/Integration", TestUrl = "https://test.bien.test/Services/Integration" }),
            TimeProvider.System);
        var account = new EInvoiceCredentials("bien", FakeBienServer.Username, FakeBienServer.Password, null, true);
        var document = Document() with { Receiver = Document().Receiver with { Name = "REDDET Ltd." } };

        var refused = await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            integrator.SendDespatchAsync(account, document, Seller, CancellationToken.None));

        Assert.DoesNotContain("ENTEGRATOR", refused.Message);
    }

    [Fact]
    public async Task MySoft_SendsTheDespatchOutboxRequest_AndReadsItsStatus()
    {
        var server = new FakeMySoftServer();
        var integrator = new MySoftIntegrator(new FakeHttpClientFactory(server),
            Options.Create(new MySoftOptions { ProductionUrl = "https://prod.mysoft.test/", TestUrl = "https://test.mysoft.test/" }),
            TimeProvider.System);
        var account = new EInvoiceCredentials("mysoft", "kullanici", FakeMySoftServer.Password, "connector-1", true);
        var document = Document();

        await integrator.SendDespatchAsync(account, document, Seller, CancellationToken.None);

        var body = Assert.Single(server.SentDespatches);
        Assert.Equal("SEVK", body["EDespatchType"]!.GetValue<string>());
        Assert.Equal("IRS", body["Prefix"]!.GetValue<string>());
        Assert.Equal(document.Ettn.ToString(), body["Ettn"]!.GetValue<string>());
        Assert.Equal("01/01/2027", body["DocDate"]!.GetValue<string>());
        Assert.Equal("09:00:00", body["ActualReferalTime"]!.GetValue<string>());
        Assert.Equal("9876543210", body["TenantIdentifierNumber"]!.GetValue<string>());
        Assert.Equal("1234567890", body["DeliveryAccount"]!["IdentifierNumber"]!.GetValue<string>());
        Assert.Equal("Ankara", body["DeliveryAddress"]!["City"]!["Name"]!.GetValue<string>());
        Assert.Equal("06690", body["DeliveryAddress"]!["PostalCode"]!.GetValue<string>());
        Assert.Equal("34ABC123", body["LisancePlate"]!.GetValue<string>());
        Assert.Equal("Yılmaz", body["DriverSurname"]!.GetValue<string>());
        var line = Assert.Single(body["DespatchDetail"]!.AsArray())!;
        Assert.Equal(3m, line["Qty"]!.GetValue<decimal>());
        Assert.Equal("Ürün", line["Product"]!["ProductName"]!.GetValue<string>());

        server.SetStatus(document.Ettn, "YANITLANDI");
        var status = await integrator.GetStatusAsync(account, document.Ettn, EDocumentKind.EDespatch, CancellationToken.None);
        Assert.Equal(DocumentState.Accepted, status!.State);
        var pdf = await integrator.GetPdfAsync(account, document.Ettn, EDocumentKind.EDespatch, CancellationToken.None);
        Assert.Equal("application/pdf", pdf.ContentType);
    }

    [Fact]
    public void Reader_ReadsTheLinesTheWriterWrote()
    {
        var document = Document();
        var xml = System.Text.Encoding.UTF8.GetBytes(global::EInvoice.Ubl.UblDespatchWriter.Write(document, Seller).ToString());

        var received = global::EInvoice.Ubl.UblDespatchReader.Read(xml);

        Assert.Equal(document.Ettn, received.Ettn);
        Assert.Equal("IRS2026000000001", received.DocumentNumber);
        var line = Assert.Single(received.Lines);
        Assert.Equal(("1", "Ürün", "P-1", 3m, "C62"), (line.LineId, line.ItemName, line.ItemCode, line.Quantity, line.UnitCode));
        Assert.Throws<IntegratorRejectedException>(() => global::EInvoice.Ubl.UblDespatchReader.Read("<a/>"u8.ToArray()));
    }

    [Fact]
    public async Task Bien_ValidationRequests_FollowItsSchema()
    {
        var server = new FakeBienServer();
        var integrator = new BienIntegrator(new FakeHttpClientFactory(server),
            Options.Create(new BienOptions { ProductionUrl = "https://prod.bien.test/Services/Integration", TestUrl = "https://test.bien.test/Services/Integration" }),
            TimeProvider.System);
        var account = new EInvoiceCredentials("bien", FakeBienServer.Username, FakeBienServer.Password, null, true);

        Assert.Null(await integrator.ValidateInvoiceAsync(account, EDocumentSamples.Document(), Seller, CancellationToken.None));
        Assert.Null(await integrator.ValidateDespatchAsync(account, Document(), Seller, CancellationToken.None));
        Assert.Empty(server.SchemaErrors);
    }
}
