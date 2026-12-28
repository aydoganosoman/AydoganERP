using BuildingBlocks.Domain.Common;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace AydoganERP.Tests;

public class InvoiceDomainTests
{
    private static readonly InvoiceParty Company = new("1234567890", "Alıcı A.Ş.", "Kadıköy", null, "İstanbul", "Kadıköy",
        "Moda Cd. 1", "alici@test.local", null, "urn:mail:defaultpk@alici.com");

    private static InvoiceHeader Header(EDocumentType type = EDocumentType.EInvoice, InvoiceScenario? scenario = InvoiceScenario.Basic,
        InvoiceKind kind = InvoiceKind.Sale, InvoiceParty? party = null, string currency = CurrencyCodes.Default, decimal rate = 1) =>
        new(new DateTime(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc), null, party ?? Company, type, scenario, kind, currency, rate);

    private static InvoiceLineData Line(decimal quantity = 3, decimal price = 33.33m, decimal vat = 20, decimal discount = 0,
        string? exemption = null, string? withholding = null, decimal? withholdingRate = null) =>
        new(null, "Ürün", quantity, price, vat, "P-1", null, discount, exemption, null, withholding, withholdingRate);

    private static Invoice Outgoing(InvoiceHeader? header = null, params InvoiceLineData[] lines)
    {
        var invoice = Invoice.Create(InvoiceType.Outgoing, header ?? Header());
        invoice.ReplaceLines(lines.Length == 0 ? [Line()] : lines);
        return invoice;
    }

    [Fact]
    public void Line_RoundsEachAmount_AndTotalsAreSumsOfLines()
    {
        var invoice = Outgoing(null, Line(3, 33.33m, 20, discount: 10), Line(1, 0.05m, 18));
        var first = invoice.Lines[0];

        Assert.Equal(99.99m, first.GrossAmount);
        Assert.Equal(10.00m, first.DiscountAmount);
        Assert.Equal(89.99m, first.NetAmount);
        Assert.Equal(18.00m, first.VatAmount);
        Assert.Equal(107.99m, first.LineTotal);
        Assert.Equal("C62", first.UnitCode);

        Assert.Equal(first.LineTotal + invoice.Lines[1].LineTotal, invoice.Total);
        Assert.Equal(invoice.Lines.Sum(l => l.VatAmount), invoice.VatTotal);
        Assert.Equal(invoice.Total, invoice.PayableTotal);
    }

    [Fact]
    public void Withholding_ReducesPayableTotal()
    {
        var invoice = Outgoing(Header(kind: InvoiceKind.Withholding), Line(1, 1000, 20, withholding: "602", withholdingRate: 90));

        Assert.Equal(200m, invoice.VatTotal);
        Assert.Equal(180m, invoice.WithholdingTotal);
        Assert.Equal(1200m, invoice.Total);
        Assert.Equal(1020m, invoice.PayableTotal);
        Assert.Empty(invoice.GetIssueProblems());
    }

    [Fact]
    public void WithholdingCode_WithoutRate_IsRejected()
    {
        Assert.Throws<DomainException>(() => Outgoing(null, Line(withholding: "602")));
    }

    [Fact]
    public void EArchive_AlwaysUsesTheEArchiveScenario()
    {
        var invoice = Outgoing(Header(EDocumentType.EArchive, InvoiceScenario.Commercial,
            party: Company with { TaxNumber = "12345678901", TaxOffice = null }));

        Assert.Equal(InvoiceScenario.EArchive, invoice.Scenario);
        Assert.Empty(invoice.GetIssueProblems());
    }

    [Fact]
    public void ValidEInvoice_CanBeIssued_AndGetsAnEttn()
    {
        var invoice = Outgoing();

        invoice.Issue("ABC2026000000001");

        Assert.Equal(InvoiceStatus.Issued, invoice.Status);
        Assert.NotNull(invoice.Ettn);
        Assert.Throws<DomainException>(() => invoice.ReplaceLines([Line()]));
    }

    public static TheoryData<InvoiceHeader, InvoiceLineData, string> BrokenInvoices => new()
    {
        { Header(party: Company with { TaxNumber = "123" }), Line(), "10 haneli vergi numarası" },
        { Header(party: Company with { TaxOffice = null }), Line(), "vergi dairesi gerekli" },
        { Header(party: Company with { City = null }), Line(), "ili ve ilçesi" },
        { Header(scenario: null), Line(), "e-fatura senaryosu gerekli" },
        { Header(kind: InvoiceKind.Return), Line(), "iade edilen faturanın numarası" },
        { Header(scenario: InvoiceScenario.Export, kind: InvoiceKind.Exception), Line(vat: 0, exemption: "301"), "yabancı para" },
        { Header(scenario: InvoiceScenario.Export, currency: "USD", rate: 35), Line(vat: 0, exemption: "301"), "istisna tipinde" },
        { Header(), Line(vat: 0), "KDV muafiyet kodu" },
        { Header(kind: InvoiceKind.Withholding), Line(), "en az bir kalemde tevkifat kodu" },
        { Header(), Line(withholding: "602", withholdingRate: 50), "Yalnızca tevkifatlı faturada" }
    };

    [Theory]
    [MemberData(nameof(BrokenInvoices))]
    public void BrokenInvoice_ListsTheProblem_AndCannotBeIssued(InvoiceHeader header, InvoiceLineData line, string expected)
    {
        var invoice = Outgoing(header, line);

        Assert.Contains(invoice.GetIssueProblems(), p => p.Contains(expected));
        Assert.Throws<DomainException>(() => invoice.Issue("ABC2026000000001"));
        Assert.Equal(InvoiceStatus.Draft, invoice.Status);
    }

    [Fact]
    public void ExportInvoice_NeedsABuyerAbroad_AndItsDeliveryTerms()
    {
        var header = Header(scenario: InvoiceScenario.Export, kind: InvoiceKind.Exception, currency: "USD", rate: 35);
        var missing = Outgoing(header, Line(vat: 0, exemption: "301")).GetIssueProblems();
        foreach (var expected in new[] { "yurt dışındaki", "Incoterms", "taşıma şekli", "GTİP" })
        {
            Assert.Contains(missing, p => p.Contains(expected));
        }

        var abroad = new InvoiceParty(null, "Acme GmbH", null, "Almanya", "Berlin", null, "Hauptstr. 1", null, null, null);
        var complete = header with { Party = abroad, IncotermsCode = "fob", TransportModeCode = "1" };
        var invoice = Outgoing(complete, Line(vat: 0, exemption: "301") with { CustomsCode = "8471.30.00.00.00" });

        Assert.Empty(invoice.GetIssueProblems());
        Assert.Equal("FOB", invoice.IncotermsCode);
        Assert.Equal("847130000000", invoice.Lines[0].CustomsCode);
        Assert.Throws<DomainException>(() => Outgoing(complete, Line() with { CustomsCode = "8471" }));
    }

    [Fact]
    public void ReturnEInvoice_MustUseBasicScenario()
    {
        var header = Header(scenario: InvoiceScenario.Commercial, kind: InvoiceKind.Return) with
        {
            ReturnInvoiceNumber = "ABC2026000000001",
            ReturnInvoiceDate = new DateTime(2026, 12, 1)
        };

        Assert.Contains(Outgoing(header).GetIssueProblems(), p => p.Contains("temel senaryo"));
        Assert.Empty(Outgoing(header with { Scenario = InvoiceScenario.Basic }).GetIssueProblems());
    }

    [Fact]
    public void LiraInvoice_WithAnotherRate_IsRejected()
    {
        Assert.Throws<DomainException>(() => Outgoing(Header(rate: 2)));
    }

    [Fact]
    public void IncomingPaperInvoice_NeedsNoBuyerDetails()
    {
        var invoice = Invoice.Create(InvoiceType.Incoming, Header(EDocumentType.None, party: InvoiceParty.Empty));
        invoice.ReplaceLines([Line()]);

        invoice.Issue("SUP-42");

        Assert.Equal("SUP-42", invoice.DocumentNumber);
        Assert.Null(invoice.Ettn);
    }

    [Fact]
    public void OutgoingManualPaperInvoice_CanBeIssued_WithFreeDocumentNumber_WithoutEttn()
    {
        var invoice = Invoice.Create(
            InvoiceType.Outgoing,
            Header(EDocumentType.None) with { DocumentNumber = "  MAN-2026-001  " });
        invoice.ReplaceLines([Line()]);

        Assert.Equal("MAN-2026-001", invoice.DocumentNumber);
        Assert.Empty(invoice.GetIssueProblems());

        invoice.Issue(invoice.DocumentNumber!);

        Assert.Equal(InvoiceStatus.Issued, invoice.Status);
        Assert.Equal("MAN-2026-001", invoice.DocumentNumber);
        Assert.Null(invoice.Ettn);
    }

    [Fact]
    public void UnzonedDates_AreStoredAsUtc()
    {
        var invoice = Invoice.Create(InvoiceType.Outgoing, Header() with { InvoiceDate = new DateTime(2026, 12, 31, 22, 30, 0) });

        Assert.Equal(DateTimeKind.Utc, invoice.InvoiceDate.Kind);
        Assert.Equal(2027, TurkeyTime.FromUtc(invoice.InvoiceDate).Year);
    }
}
