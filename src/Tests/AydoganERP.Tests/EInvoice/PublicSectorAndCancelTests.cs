using System.Xml.Linq;
using AydoganERP.Tests.EInvoice.Bien;
using BuildingBlocks.Domain.Common;
using EInvoice.Abstractions;
using EInvoice.Abstractions.Enums;
using EInvoice.Domain;
using EInvoice.Domain.Enums;
using EInvoice.Integrators.Bien;
using EInvoice.Integrators.MySoft;
using Finance.Contracts;
using Finance.Contracts.Enums;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Microsoft.Extensions.Options;
using TenantManagement.Contracts;
using static AydoganERP.Tests.EInvoice.EDocumentSamples;

namespace AydoganERP.Tests.EInvoice;

/// <summary>
/// The public-sector (KAMU) payment account, the amount in words, the company's VKN on MySoft requests and
/// e-archive cancellation through Bien.
/// </summary>
public class PublicSectorAndCancelTests
{
    private const string ValidIban = "TR330006100519786457841326";

    private static readonly XNamespace Tns = "http://tempuri.org/";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    private readonly FakeBienServer _bien = new();
    private readonly BienIntegrator _bienIntegrator;
    private readonly FakeMySoftServer _mySoft = new();
    private readonly MySoftIntegrator _mySoftIntegrator;

    public PublicSectorAndCancelTests()
    {
        _bienIntegrator = new BienIntegrator(new FakeHttpClientFactory(_bien),
            Options.Create(new BienOptions { ProductionUrl = "https://prod.bien.test/Integration", TestUrl = "https://test.bien.test/Integration" }),
            TimeProvider.System);
        _mySoftIntegrator = new MySoftIntegrator(new FakeHttpClientFactory(_mySoft),
            Options.Create(new MySoftOptions { ProductionUrl = "https://prod.mysoft.test/", TestUrl = "https://test.mysoft.test/" }),
            TimeProvider.System);
    }

    private static EInvoiceCredentials BienAccount() => new("bien", FakeBienServer.Username, FakeBienServer.Password, null, true);

    private static EInvoiceCredentials MySoftAccount() => new("mysoft", "entegrator", FakeMySoftServer.Password, "connector-1", true);

    private static InvoiceDocument PublicDocument(string? iban = ValidIban) =>
        Document(scenario: DocumentScenario.Public) with { PaymentIban = iban };

    // --- IBAN and the invoice -------------------------------------------------------------------------------

    [Theory]
    [InlineData("TR33 0006 1005 1978 6457 8413 26", true)]
    [InlineData("tr330006100519786457841326", true)]
    [InlineData("DE89370400440532013000", true)]
    [InlineData("TR330006100519786457841327", false)] // check digits do not match
    [InlineData("TR3300061005197864578413", false)] // a Turkish IBAN has 26 characters
    [InlineData("12330006100519786457841326", false)]
    public void Iban_IsCheckedByItsDigits(string value, bool valid) =>
        Assert.Equal(valid, Iban.IsValid(Iban.Normalize(value)!));

    [Fact]
    public void PublicInvoice_CannotBeIssuedWithoutAnIban_AndKeepsItWithoutSpaces()
    {
        var header = new InvoiceHeader(new DateTime(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc), null,
            new InvoiceParty("1234567890", "Kamu Kurumu", "Çankaya", null, "Ankara", "Çankaya", null, null, null, "urn:mail:defaultpk@kamu.gov.tr"),
            EDocumentType.EInvoice, InvoiceScenario.Public);
        var invoice = Invoice.Create(InvoiceType.Outgoing, header);
        invoice.ReplaceLines([new InvoiceLineData(null, "Hizmet", 1, 100, 20, null, null, 0, null, null, null, null)]);

        Assert.Contains(invoice.GetIssueProblems(), p => p.Contains("IBAN"));
        Assert.Throws<DomainException>(() => invoice.Issue("ABC2026000000001"));

        invoice.UpdateHeader(header with { PaymentIban = "TR33 0006 1005 1978 6457 8413 26" });
        Assert.DoesNotContain(invoice.GetIssueProblems(), p => p.Contains("IBAN"));
        Assert.Equal(ValidIban, invoice.PaymentIban);
    }

    [Fact]
    public void InvalidIban_IsRefused()
    {
        var header = new InvoiceHeader(new DateTime(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc), null, InvoiceParty.Empty,
            PaymentIban: "TR330006100519786457841327");

        Assert.Throws<DomainException>(() => Invoice.Create(InvoiceType.Outgoing, header));
    }

    // --- Bien: UBL ----------------------------------------------------------------------------------------

    [Fact]
    public async Task Bien_PublicInvoice_NamesThePayeeAccount_AndEveryInvoiceSaysItsAmountInWords()
    {
        await _bienIntegrator.SendAsync(BienAccount(), PublicDocument(), Seller, CancellationToken.None);

        Assert.Empty(_bien.SchemaErrors);
        var ubl = FakeBienServer.Ubl(Assert.Single(_bien.SentInvoices));
        Assert.Equal("KAMU", ubl.Element(Cbc + "ProfileID")!.Value);
        var means = ubl.Element(Cac + "PaymentMeans")!;
        Assert.Equal("42", means.Element(Cbc + "PaymentMeansCode")!.Value);
        Assert.Equal("BANKA", means.Element(Cbc + "PaymentChannelCode")!.Value);
        Assert.Equal(ValidIban, means.Element(Cac + "PayeeFinancialAccount")!.Element(Cbc + "ID")!.Value);
        Assert.Equal("TRY", means.Element(Cac + "PayeeFinancialAccount")!.Element(Cbc + "CurrencyCode")!.Value);

        Assert.Equal(["Teşekkürler", "YALNIZ #Yüz Yedi Türk Lirası Doksan Dokuz Kuruş#"],
            ubl.Elements(Cbc + "Note").Select(n => n.Value));
    }

    [Fact]
    public async Task Bien_OtherScenarios_CarryNoPaymentMeans()
    {
        await _bienIntegrator.SendAsync(BienAccount(), Document() with { PaymentIban = ValidIban }, Seller, CancellationToken.None);

        Assert.Empty(_bien.SchemaErrors);
        Assert.Null(FakeBienServer.Ubl(Assert.Single(_bien.SentInvoices)).Element(Cac + "PaymentMeans"));
    }

    [Fact]
    public async Task PublicInvoiceWithoutIban_IsRefusedBeforeSending()
    {
        var bien = await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _bienIntegrator.SendAsync(BienAccount(), PublicDocument(null), Seller, CancellationToken.None));
        var mySoft = await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _mySoftIntegrator.SendAsync(MySoftAccount(), PublicDocument(null), Seller, CancellationToken.None));

        Assert.Contains("IBAN", bien.Message);
        Assert.Contains("IBAN", mySoft.Message);
        Assert.Empty(_bien.SentInvoices);
        Assert.Empty(_mySoft.SentDocuments);
    }

    // --- MySoft -------------------------------------------------------------------------------------------

    [Fact]
    public async Task MySoft_PublicInvoice_NamesThePayeeAndItsAccount()
    {
        await _mySoftIntegrator.SendAsync(MySoftAccount(), PublicDocument(), Seller, CancellationToken.None);

        var sent = Assert.Single(_mySoft.SentDocuments);
        Assert.Equal("KAMU", sent["Profile"]!.GetValue<string>());
        Assert.Equal("1234567890", sent["PublicServicePayeeVKN"]!.GetValue<string>());
        Assert.Equal("Alıcı A.Ş.", sent["PublicServicePayeePartyName"]!.GetValue<string>());
        Assert.Equal("TÜRKİYE", sent["PublicServicePayeeCountry"]!.GetValue<string>());
        Assert.Equal("İstanbul", sent["PublicServicePayeeCity"]!.GetValue<string>());
        Assert.Equal("Kadıköy", sent["PublicServicePayeeCitysubdivision"]!.GetValue<string>());
        var means = Assert.Single(sent["PaymentMeans"]!.AsArray())!;
        Assert.Equal("42", means["PaymentMeansCode"]!.GetValue<string>());
        Assert.Equal("BANKA", means["PaymentChannelCode"]!.GetValue<string>());
        Assert.Equal(ValidIban, means["PayeeFinancialAccount"]!["ID"]!.GetValue<string>());
        Assert.Equal("TRY", means["PayeeFinancialAccount"]!["CurrencyCode"]!.GetValue<string>());
    }

    [Fact]
    public async Task MySoft_SendsTheCompanysVkn_AndLeavesPublicFieldsOutOfOtherInvoices()
    {
        await _mySoftIntegrator.SendAsync(MySoftAccount(), Document(), Seller, CancellationToken.None);

        var sent = Assert.Single(_mySoft.SentDocuments);
        Assert.Equal("9876543210", sent["TenantIdentifierNumber"]!.GetValue<string>());
        Assert.Null(sent["PublicServicePayeeVKN"]);
        Assert.Empty(sent["PaymentMeans"]!.AsArray());
        // MySoft writes the amount in words itself.
        Assert.True(sent["isAddPayableAmountString"]!.GetValue<bool>());
    }

    [Fact]
    public async Task MySoft_InboxQuery_CarriesTheCompanysVkn()
    {
        var day = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        await _mySoftIntegrator.ListInboxAsync(MySoftAccount(), new InboxQuery(day, day.AddDays(1), null, "9876543210"),
            CancellationToken.None);

        Assert.Equal("9876543210", _mySoft.InboxQueries.Single()["TenantIdentifierNumber"]!.GetValue<string>());
    }

    [Fact]
    public async Task MySoft_CancelsAnEArchiveInvoice()
    {
        var ettn = Guid.NewGuid();
        _mySoft.SetStatus(ettn, "ONAYLANDI");

        await _mySoftIntegrator.CancelEArchiveAsync(MySoftAccount(), ettn, new DateTime(2026, 12, 20, 22, 30, 0, DateTimeKind.Utc),
            CancellationToken.None);

        var query = System.Web.HttpUtility.ParseQueryString(_mySoft.Requests.Last().Query);
        Assert.Equal("2026-12-21 01:30", query["cancelDate"]);
        Assert.Equal("PORTAL", query["cancelType"]);

        var refused = await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _mySoftIntegrator.CancelEArchiveAsync(MySoftAccount(), Guid.NewGuid(), DateTime.UtcNow, CancellationToken.None));
        Assert.Contains("Fatura bulunamadı", refused.Message);
    }

    // --- Bien: e-archive cancellation ---------------------------------------------------------------------

    [Fact]
    public async Task Bien_CancelsAnEArchiveInvoice_ByItsEttn_InTurkishTime()
    {
        var document = Document(kind: EDocumentKind.EArchive, scenario: DocumentScenario.EArchive);
        await _bienIntegrator.SendAsync(BienAccount(), document, Seller, CancellationToken.None);

        await _bienIntegrator.CancelEArchiveAsync(BienAccount(), document.Ettn,
            new DateTime(2026, 12, 31, 22, 30, 0, DateTimeKind.Utc), CancellationToken.None);

        Assert.Empty(_bien.SchemaErrors);
        var (id, date) = Assert.Single(_bien.Cancellations);
        Assert.Equal(document.Ettn.ToString(), id);
        Assert.Equal("2027-01-01T01:30:00", date);
        var status = await _bienIntegrator.GetStatusAsync(BienAccount(), document.Ettn, EDocumentKind.EArchive, CancellationToken.None);
        Assert.Equal(DocumentState.Cancelled, status!.State);
    }

    [Fact]
    public async Task Bien_RefusedCancellation_CarriesBiensReason_WithoutTheUsername()
    {
        var refused = await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _bienIntegrator.CancelEArchiveAsync(BienAccount(), Guid.NewGuid(), DateTime.UtcNow, CancellationToken.None));

        Assert.Equal("İptal edilecek e-arşiv fatura bulunamadı", refused.Message);
        Assert.Empty(_bien.SchemaErrors);
    }

    // --- Submission ---------------------------------------------------------------------------------------

    private static readonly DateTime Now = new(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc);

    private static EInvoiceSubmission Sent(EDocumentKind kind)
    {
        var submission = EInvoiceSubmission.Create(Guid.NewGuid(), "bien", Guid.NewGuid(), "ARS2026000000001", (int)kind,
            false, Now);
        submission.MarkSent(null, Now);
        return submission;
    }

    [Fact]
    public void SentEArchive_CanBeCancelled_Once()
    {
        var submission = Sent(EDocumentKind.EArchive);
        Assert.True(submission.CanCancel);

        submission.MarkCancelled("Yanlış tutar", Now);

        Assert.Equal(SubmissionStatus.Cancelled, submission.Status);
        Assert.Equal("Yanlış tutar", submission.Detail);
        Assert.Null(submission.NextAttemptAt);
        Assert.False(submission.CanCancel);
        Assert.Throws<DomainException>(() => submission.MarkCancelled(null, Now));
    }

    [Fact]
    public void EInvoice_AndUnsentEArchive_CannotBeCancelled()
    {
        var eInvoice = Sent(EDocumentKind.EInvoice);
        var unsent = EInvoiceSubmission.Create(Guid.NewGuid(), "bien", Guid.NewGuid(), "ARS2026000000002",
            (int)EDocumentKind.EArchive, false, Now);

        Assert.False(eInvoice.CanCancel);
        Assert.Contains("alıcısı tarafından reddedilir", Assert.Throws<DomainException>(() => eInvoice.MarkCancelled(null, Now)).Message);
        Assert.False(unsent.CanCancel);
        Assert.Throws<DomainException>(() => unsent.MarkCancelled(null, Now));
    }
}
