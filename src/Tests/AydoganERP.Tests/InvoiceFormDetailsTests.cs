using System.Xml.Linq;
using AydoganERP.Tests.EInvoice;
using AydoganERP.Tests.EInvoice.Bien;
using BuildingBlocks.Domain.Common;
using EInvoice.Abstractions;
using EInvoice.Integrators.Bien;
using EInvoice.Ubl;
using Finance.Contracts;
using Finance.Domain.Entities;
using Microsoft.Extensions.Options;
using TenantManagement.Contracts;
using Finance.Domain.Enums;

namespace AydoganERP.Tests;

/// <summary>Invoice-level discount, rounding, issue time, payment terms and references: on the invoice and in UBL.</summary>
public class InvoiceFormDetailsTests
{
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    private static readonly InvoiceParty Company =
        new(
            "1234567890",
            "Alıcı A.Ş.",
            "Kadıköy",
            null,
            "İstanbul",
            "Kadıköy",
            "Moda Cd. 1",
            "alici@test.local",
            null,
            "urn:mail:defaultpk@alici.com"
        );

    private static InvoiceHeader Header() =>
        new(new DateTime(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc), null, Company, EDocumentType.EInvoice, InvoiceScenario.Basic);

    private static InvoiceLineData Line(decimal price, decimal vat = 20, decimal discount = 0) =>
        new(null, "Ürün", 1, price, vat, "P-1", null, discount);

    private static Invoice Outgoing(InvoiceHeader header, params InvoiceLineData[] lines)
    {
        var invoice = Invoice.Create(InvoiceType.Outgoing, header);
        invoice.ReplaceLines(lines);
        return invoice;
    }

    // --- Domain -------------------------------------------------------------------------------------------

    [Fact]
    public void InvoiceDiscountRate_IsSharedOverTheLines_AndReducesTheVatBase()
    {
        var invoice = Outgoing(
            Header() with
            {
                InvoiceDiscountRate = 10,
                RoundingAmount = -1
            },
            Line(1000, 20, discount: 10),
            Line(100, 10)
        );
        var (first, second) = (invoice.Lines[0], invoice.Lines[1]);

        // Lines come to 900 and 100 after their own discounts; 10% of 1000 is shared 90 / 10.
        Assert.Equal(100m, invoice.InvoiceDiscountAmount);
        Assert.Equal((90m, 810m, 162m), (first.InvoiceDiscountShare, first.NetAmount, first.VatAmount));
        Assert.Equal((10m, 90m, 9m), (second.InvoiceDiscountShare, second.NetAmount, second.VatAmount));

        Assert.Equal(1100m, invoice.SubTotal);
        Assert.Equal(200m, invoice.DiscountTotal);
        Assert.Equal(171m, invoice.VatTotal);
        Assert.Equal(1071m, invoice.Total);
        Assert.Equal(1070m, invoice.PayableTotal);
    }

    [Fact]
    public void InvoiceDiscountAmount_LeavesTheCentOverToTheLargestLine_SoSharesAddUp()
    {
        var invoice = Outgoing(Header() with { InvoiceDiscountAmount = 100 }, Line(100), Line(100), Line(100.01m));

        Assert.Equal([33.33m, 33.33m, 33.34m], invoice.Lines.Select(l => l.InvoiceDiscountShare));
        Assert.Equal(100m, invoice.Lines.Sum(l => l.InvoiceDiscountShare));
        Assert.Equal(100m, invoice.DiscountTotal);
        Assert.Equal(200.01m, invoice.Lines.Sum(l => l.NetAmount));
    }

    [Fact]
    public void InvoiceDiscountRate_FollowsTheLines_WhenTheyChange()
    {
        var invoice = Outgoing(Header() with { InvoiceDiscountRate = 50 }, Line(100));

        invoice.ReplaceLines([Line(300)]);

        Assert.Equal(150m, invoice.InvoiceDiscountAmount);
        Assert.Equal(150m, invoice.Lines[0].NetAmount);
    }

    [Fact]
    public void InvoiceDiscountAmount_AboveTheLines_IsRejected()
    {
        Assert.Throws<DomainException>(() => Outgoing(Header() with { InvoiceDiscountAmount = 100.01m }, Line(100)));
    }

    [Theory]
    [InlineData(1.01)]
    [InlineData(-1.01)]
    [InlineData(0.005)]
    public void Rounding_IsAtMostOneUnit_WithTwoDecimals(double rounding)
    {
        Assert.Throws<DomainException>(() => Outgoing(Header() with { RoundingAmount = (decimal)rounding }, Line(100)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Rounding_OfOneUnit_IsAddedToThePayable(int rounding)
    {
        var invoice = Outgoing(Header() with { RoundingAmount = rounding }, Line(100));

        Assert.Equal(120m + rounding, invoice.PayableTotal);
    }

    [Fact]
    public void PaymentAndReferences_AreKept_AndChecked()
    {
        var invoice = Outgoing(
            Header() with
            {
                IssueTime = new TimeOnly(14, 35, 12, 500),
                PaymentMeansCode = "zzz",
                PaymentDueDate = new DateTime(2027, 1, 15),
                PaymentNote = "  30 gün vadeli ",
                DespatchReferences = [new DocumentReference(" IRS2026000000001 ", new DateTime(2026, 12, 16))],
                OrderNumber = "SIP-9",
                OrderDate = new DateTime(2026, 12, 10),
                ReplacesDespatch = false
            },
            Line(100)
        );

        Assert.Equal(new TimeOnly(14, 35, 12), invoice.IssueTime);
        Assert.Equal("ZZZ", invoice.PaymentMeansCode);
        Assert.Equal("30 gün vadeli", invoice.PaymentNote);
        Assert.Equal(DateTimeKind.Utc, invoice.PaymentDueDate!.Value.Kind);
        Assert.Equal("IRS2026000000001", Assert.Single(invoice.DespatchReferences).Number);
        Assert.Equal("SIP-9", invoice.OrderNumber);

        Assert.Throws<DomainException>(() => Outgoing(Header() with { PaymentMeansCode = "98" }, Line(100)));
        Assert.Throws<DomainException>(() => Outgoing(Header() with { OrderNumber = "SIP-9" }, Line(100)));
        Assert.Throws<DomainException>(
            () =>
                Outgoing(
                    Header() with
                    {
                        DespatchReferences = [new DocumentReference(" ", new DateTime(2026, 12, 16))]
                    },
                    Line(100)
                )
        );
    }

    [Fact]
    public void Details_CannotChange_OnceIssued()
    {
        var invoice = Outgoing(Header(), Line(100));
        invoice.Issue("ABC2026000000001");

        Assert.Throws<DomainException>(() => invoice.UpdateHeader(Header() with { RoundingAmount = 0.5m }));
    }

    // --- UBL ----------------------------------------------------------------------------------------------

    /// <summary>The sample line with 9.99 of an invoice-level discount, 0.50 rounded off, paid by bank transfer.</summary>
    private static InvoiceDocument DetailedDocument() =>
        EDocumentSamples.Document() with
        {
            DiscountTotal = 19.99m,
            VatTotal = 16m,
            Total = 96m,
            PayableTotal = 95.50m,
            RoundingAmount = -0.50m,
            Lines =
            [
                new InvoiceDocumentLine(
                    1,
                    "P-1",
                    "Ürün",
                    "C62",
                    3,
                    33.33m,
                    10,
                    99.99m,
                    10m,
                    80m,
                    20,
                    16m,
                    null,
                    null,
                    null,
                    null,
                    0,
                    96m,
                    9.99m,
                    "Seri: 123"
                )
            ],
            IssueTime = new TimeOnly(14, 35, 0),
            ReplacesDespatch = true,
            PaymentIban = "TR330006100519786457841326",
            PaymentMeansCode = "42",
            PaymentDueDate = new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Utc),
            PaymentNote = "30 gün vadeli",
            DespatchReferences =
            [
                new InvoiceDocumentReference("IRS2026000000001", new DateTime(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc)),
                new InvoiceDocumentReference("IRS2026000000002", new DateTime(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc))
            ],
            OrderReference = new InvoiceDocumentReference("SIP-9", new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc))
        };

    [Fact]
    public void Ubl_CarriesTheDetails()
    {
        var ubl = UblInvoiceWriter.Write(DetailedDocument(), EDocumentSamples.Seller);

        Assert.Equal("14:35:00", ubl.Element(Cbc + "IssueTime")!.Value);
        Assert.Contains("İrsaliye yerine geçer.", ubl.Elements(Cbc + "Note").Select(n => n.Value));

        var order = ubl.Element(Cac + "OrderReference")!;
        Assert.Equal(("SIP-9", "2026-12-10"), (order.Element(Cbc + "ID")!.Value, order.Element(Cbc + "IssueDate")!.Value));
        Assert.Equal(
            [("IRS2026000000001", "2026-12-16"), ("IRS2026000000002", "2026-12-17")],
            ubl.Elements(Cac + "DespatchDocumentReference")
                .Select(d => (d.Element(Cbc + "ID")!.Value, d.Element(Cbc + "IssueDate")!.Value))
        );

        var means = ubl.Element(Cac + "PaymentMeans")!;
        Assert.Equal("42", means.Element(Cbc + "PaymentMeansCode")!.Value);
        Assert.Equal("2027-01-15", means.Element(Cbc + "PaymentDueDate")!.Value);
        Assert.Equal("BANKA", means.Element(Cbc + "PaymentChannelCode")!.Value);
        Assert.Equal("30 gün vadeli", means.Element(Cbc + "InstructionNote")!.Value);
        Assert.Equal("TR330006100519786457841326", means.Element(Cac + "PayeeFinancialAccount")!.Element(Cbc + "ID")!.Value);

        var totals = ubl.Element(Cac + "LegalMonetaryTotal")!;
        Assert.Equal("99.99", totals.Element(Cbc + "LineExtensionAmount")!.Value);
        Assert.Equal("80.00", totals.Element(Cbc + "TaxExclusiveAmount")!.Value);
        Assert.Equal("19.99", totals.Element(Cbc + "AllowanceTotalAmount")!.Value);
        Assert.Equal("-0.50", totals.Element(Cbc + "PayableRoundingAmount")!.Value);
        Assert.Equal("95.50", totals.Element(Cbc + "PayableAmount")!.Value);

        // The line's own discount and its share of the invoice discount make one allowance over the gross.
        var line = ubl.Element(Cac + "InvoiceLine")!;
        Assert.Equal("Seri: 123", line.Element(Cbc + "Note")!.Value);
        Assert.Equal("80.00", line.Element(Cbc + "LineExtensionAmount")!.Value);
        var allowance = line.Element(Cac + "AllowanceCharge")!;
        Assert.Equal("19.99", allowance.Element(Cbc + "Amount")!.Value);
        Assert.Equal("99.99", allowance.Element(Cbc + "BaseAmount")!.Value);
        Assert.Null(allowance.Element(Cbc + "MultiplierFactorNumeric"));
        Assert.Equal(
            "80.00",
            line.Element(Cac + "TaxTotal")!.Element(Cac + "TaxSubtotal")!.Element(Cbc + "TaxableAmount")!.Value
        );
    }

    [Fact]
    public void Ubl_LeavesOutWhatIsNotGiven()
    {
        var ubl = UblInvoiceWriter.Write(EDocumentSamples.Document(), EDocumentSamples.Seller);

        Assert.Null(ubl.Element(Cac + "OrderReference"));
        Assert.Null(ubl.Element(Cac + "DespatchDocumentReference"));
        Assert.Null(ubl.Element(Cac + "PaymentMeans"));
        Assert.Null(ubl.Element(Cac + "LegalMonetaryTotal")!.Element(Cbc + "PayableRoundingAmount"));
        Assert.DoesNotContain("İrsaliye yerine geçer.", ubl.Elements(Cbc + "Note").Select(n => n.Value));
        Assert.Equal(
            "0.1",
            ubl.Element(Cac + "InvoiceLine")!.Element(Cac + "AllowanceCharge")!.Element(Cbc + "MultiplierFactorNumeric")!.Value
        );
    }

    [Fact]
    public async Task Ubl_WithTheDetails_FollowsTheSchema()
    {
        var server = new FakeBienServer();
        var options = Options.Create(
            new BienOptions
            {
                ProductionUrl = "https://prod.bien.test/Integration",
                TestUrl = "https://test.bien.test/Integration"
            }
        );
        var integrator = new BienIntegrator(new FakeHttpClientFactory(server), options, TimeProvider.System);

        await integrator.SendAsync(
            new EInvoiceCredentials("bien", FakeBienServer.Username, FakeBienServer.Password, null, true),
            DetailedDocument(),
            EDocumentSamples.Seller,
            CancellationToken.None
        );

        Assert.Empty(server.SchemaErrors);
        Assert.Single(server.SentInvoices);
    }
}
