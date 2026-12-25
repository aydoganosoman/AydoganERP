using EInvoice.Abstractions;
using EInvoice.Abstractions.Enums;
using EInvoice.Integrators.MySoft;
using Finance.Contracts;
using Finance.Contracts.Enums;
using Microsoft.Extensions.Options;
using TenantManagement.Contracts;

using static AydoganERP.Tests.EInvoice.EDocumentSamples;

namespace AydoganERP.Tests.EInvoice;

public class MySoftIntegratorTests
{
    private readonly FakeMySoftServer _server = new();
    private readonly MySoftIntegrator _integrator;

    public MySoftIntegratorTests()
    {
        var options = Options.Create(new MySoftOptions { ProductionUrl = "https://prod.mysoft.test/", TestUrl = "https://test.mysoft.test/" });
        _integrator = new MySoftIntegrator(new FakeHttpClientFactory(_server), options, TimeProvider.System);
    }

    private static EInvoiceCredentials Account(bool testMode = true, string password = FakeMySoftServer.Password) =>
        new("mysoft", "entegrator", password, "connector-1", testMode);

    [Fact]
    public async Task Send_MapsTheDocument_InTurkishTime_WithOurNumberAndEttn()
    {
        var document = Document();

        await _integrator.SendAsync(Account(), document, Seller, CancellationToken.None);

        var sent = Assert.Single(_server.SentDocuments);
        Assert.Equal("EFATURA", sent["EDocumentType"]!.GetValue<string>());
        Assert.Equal("TEMELFATURA", sent["Profile"]!.GetValue<string>());
        Assert.Equal("SATIS", sent["InvoiceType"]!.GetValue<string>());
        Assert.Equal(document.Ettn.ToString(), sent["Ettn"]!.GetValue<string>());
        Assert.Equal("ABC2026000000001", sent["DocNo"]!.GetValue<string>());
        Assert.Equal("ABC", sent["Prefix"]!.GetValue<string>());
        Assert.Equal("01/01/2027", sent["DocDate"]!.GetValue<string>());
        Assert.Equal("01:30:00", sent["DocTime"]!.GetValue<string>());
        Assert.Equal("connector-1", sent["ConnectorGuid"]!.GetValue<string>());
        Assert.Equal("urn:mail:defaultpk@alici.com", sent["PkAlias"]!.GetValue<string>());
        Assert.Equal("TÜRKİYE", sent["InvoiceAccount"]!["CountryName"]!.GetValue<string>());
        Assert.True(sent["IsManuelCalculation"]!.GetValue<bool>());
        Assert.Equal(107.99m, sent["InvoiceCalculation"]!["PayableAmount"]!.GetValue<decimal>());
        Assert.Equal(89.99m, sent["InvoiceCalculation"]!["TaxExclusiveAmount"]!.GetValue<decimal>());

        var line = sent["InvoiceDetail"]![0]!;
        Assert.Equal(99.99m, line["AmtTra"]!.GetValue<decimal>());
        Assert.Equal(89.99m, line["TaxableAmtTra"]!.GetValue<decimal>());
        Assert.Equal(10m, line["AllowanceCharge"]![0]!["Amount"]!.GetValue<decimal>());
        Assert.All(_server.Requests, uri => Assert.Equal("test.mysoft.test", uri.Host));
    }

    [Fact]
    public async Task EArchive_CarriesNoAlias_AndAPersonBuyerIsSplit()
    {
        await _integrator.SendAsync(Account(), Document("Ayşe Nur Yılmaz", "12345678901", EDocumentKind.EArchive,
            DocumentScenario.EArchive), Seller, CancellationToken.None);

        var sent = Assert.Single(_server.SentDocuments);
        Assert.Equal("EARSIVFATURA", sent["EDocumentType"]!.GetValue<string>());
        Assert.Null(sent["PkAlias"]);
        Assert.Equal("Ayşe Nur", sent["InvoiceAccount"]!["PersonInfo"]!["FirstName"]!.GetValue<string>());
        Assert.Equal("Yılmaz", sent["InvoiceAccount"]!["PersonInfo"]!["FamilyName"]!.GetValue<string>());
    }

    [Fact]
    public async Task Token_IsReused_AndRenewedOnceWhenRevoked()
    {
        await _integrator.SendAsync(Account(), Document(), Seller, CancellationToken.None);
        await _integrator.SendAsync(Account(), Document(), Seller, CancellationToken.None);
        Assert.Equal(1, _server.Logins);

        _server.RevokeTokenOnce = true;
        await _integrator.SendAsync(Account(), Document(), Seller, CancellationToken.None);

        Assert.Equal(2, _server.Logins);
        Assert.Equal(3, _server.SentDocuments.Count);
    }

    [Fact]
    public async Task WrongPassword_IsARefusal_ThatNeverEchoesThePassword()
    {
        var error = await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _integrator.SendAsync(Account(password: "Yanlis-Sifre-9"), Document(), Seller, CancellationToken.None));

        Assert.DoesNotContain("Yanlis-Sifre-9", error.ToString());
    }

    [Fact]
    public async Task WrongPassword_DoesNotReuseAnotherCallersToken()
    {
        await _integrator.SendAsync(Account(), Document(), Seller, CancellationToken.None);

        await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _integrator.SendAsync(Account(password: "Yanlis-Sifre-9"), Document(), Seller, CancellationToken.None));
        Assert.Single(_server.SentDocuments);
    }

    [Fact]
    public async Task RefusedDocument_CarriesMySoftsReason()
    {
        var error = await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _integrator.SendAsync(Account(), Document("REDDET Ltd."), Seller, CancellationToken.None));

        Assert.Equal("Alıcı adresi hatalı. (E101)", error.Message);
    }

    [Fact]
    public async Task ServerError_IsTemporary()
    {
        await Assert.ThrowsAsync<IntegratorUnavailableException>(() =>
            _integrator.SendAsync(Account(), Document("MESGUL Ltd."), Seller, CancellationToken.None));
    }

    [Theory]
    [InlineData("GIBE_GONDERILDI", DocumentState.Processing)]
    [InlineData("ALICIYA_ULASTI", DocumentState.Delivered)]
    [InlineData("ONAYLANDI", DocumentState.Delivered)]
    [InlineData("KABUL", DocumentState.Accepted)]
    [InlineData("RED", DocumentState.Rejected)]
    [InlineData("HATA", DocumentState.Failed)]
    [InlineData("IPTAL_EDILDI", DocumentState.Cancelled)]
    public async Task Status_IsTranslated(string text, DocumentState expected)
    {
        var ettn = Guid.NewGuid();
        _server.SetStatus(ettn, text);

        var status = await _integrator.GetStatusAsync(Account(), ettn, EDocumentKind.EInvoice, CancellationToken.None);

        Assert.Equal(expected, status!.State);
        Assert.Contains(text, status.ProviderStatus);
    }

    [Fact]
    public async Task EArchiveApproval_IsTheEndOfIt()
    {
        var ettn = Guid.NewGuid();
        _server.SetStatus(ettn, "ONAYLANDI");

        var status = await _integrator.GetStatusAsync(Account(), ettn, EDocumentKind.EArchive, CancellationToken.None);

        Assert.Equal(DocumentState.Accepted, status!.State);
    }

    [Fact]
    public async Task DespatchReferenceDate_IsSentAsYearMonthDay()
    {
        var document = Document() with
        {
            DespatchReferences = [new InvoiceDocumentReference("OTI2026000000002", new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc))]
        };

        await _integrator.SendAsync(Account(), document, Seller, CancellationToken.None);

        Assert.Equal("2026-12-20", _server.SentDocuments.Single()["WaybillInfo"]![0]!["WaybillDate"]!.GetValue<string>());
    }

    [Fact]
    public async Task UnknownDocument_HasNoStatus()
    {
        Assert.Null(await _integrator.GetStatusAsync(Account(), Guid.NewGuid(), EDocumentKind.EInvoice, CancellationToken.None));
    }

    [Fact]
    public async Task Pdf_IsTakenOutOfTheZip()
    {
        var ettn = Guid.NewGuid();
        _server.SetStatus(ettn, "ALICIYA_ULASTI");

        var file = await _integrator.GetPdfAsync(Account(), ettn, EDocumentKind.EInvoice, CancellationToken.None);

        Assert.Equal("application/pdf", file.ContentType);
        Assert.Equal(FakeMySoftServer.Pdf(ettn.ToString()), file.Content);
    }

    [Fact]
    public async Task Taxpayer_ListsOnlyLiveAliases()
    {
        var taxpayer = await _integrator.FindTaxpayerAsync(Account(), FakeMySoftServer.KnownTaxpayer, CancellationToken.None);

        Assert.Equal("Kayıtlı Mükellef A.Ş.", taxpayer!.Name);
        Assert.Equal(["urn:mail:defaultpk@kayitli.com"], taxpayer.Aliases);
        Assert.Equal(["urn:mail:irsaliyepk@kayitli.com"], taxpayer.DespatchAliases);
        Assert.Null(await _integrator.FindTaxpayerAsync(Account(), "2222222222", CancellationToken.None));
    }

    [Fact]
    public async Task ProductionAccount_UsesTheProductionAddress()
    {
        await _integrator.SendAsync(Account(testMode: false), Document(), Seller, CancellationToken.None);

        Assert.All(_server.Requests, uri => Assert.Equal("prod.mysoft.test", uri.Host));
    }
}
