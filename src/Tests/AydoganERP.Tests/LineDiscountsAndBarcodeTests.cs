using System.Xml.Linq;
using AydoganERP.Tests.EInvoice;
using BuildingBlocks.Domain.Common;
using EInvoice.Ubl;
using Finance.Application.Features.Despatches.Commands.CreateDespatch;
using Finance.Application.Features.Despatches.Common;
using Finance.Application.Features.Invoices.Commands.CreateInvoice;
using Finance.Application.Features.Invoices.Common;
using Finance.Application.Features.Invoices.Dtos;
using Finance.Contracts;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace AydoganERP.Tests;

public class LineDiscountsAndBarcodeTests
{
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    private static readonly InvoiceParty Company = new("1234567890", "Alıcı A.Ş.", "Kadıköy", null, "İstanbul", "Kadıköy",
        "Moda Cd. 1", "alici@test.local", null, "urn:mail:defaultpk@alici.com");

    private static InvoiceHeader Header(decimal? invoiceDiscountRate = null, decimal? invoiceDiscountAmount = null) =>
        new(new DateTime(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc), null, Company, EDocumentType.EInvoice, InvoiceScenario.Basic,
            InvoiceDiscountRate: invoiceDiscountRate, InvoiceDiscountAmount: invoiceDiscountAmount);

    private static Invoice Outgoing(InvoiceHeader? header = null, params InvoiceLineData[] lines)
    {
        var invoice = Invoice.Create(InvoiceType.Outgoing, header ?? Header());
        invoice.ReplaceLines(lines);
        return invoice;
    }

    [Fact]
    public void SinglePercentageDiscount_ViaDiscountRate_SetsDiscountsAndKeepsExactRateOnSmallQuantity()
    {
        var invoice = Outgoing(null,
            new InvoiceLineData(null, "Küçük Kalem", 0.01m, 10m, 20m, DiscountRate: 10m));
        var line = invoice.Lines[0];

        Assert.Equal(0.10m, line.GrossAmount);
        Assert.Equal(0.01m, line.DiscountAmount);
        Assert.Equal(10m, line.DiscountRate);
        Assert.Equal([new LineDiscount(DiscountType.Percentage, 10m)], line.Discounts);
        Assert.Equal(0.09m, line.NetAmount);
    }

    [Fact]
    public void SinglePercentageDiscount_OnTinyGross_DoesNotDriftDiscountRate()
    {
        var invoice = Outgoing(null,
            new InvoiceLineData(null, "Mini Kalem", 0.01m, 1m, 20m, DiscountRate: 10m));
        var line = invoice.Lines[0];

        Assert.Equal(0.01m, line.GrossAmount);
        Assert.Equal(0.00m, line.DiscountAmount);
        Assert.Equal(10m, line.DiscountRate);
    }

    [Fact]
    public void CascadingMultiPercentage_5Plus3Plus2_AppliesSequentially()
    {
        // 1000 -> -5% (50.00 -> 950.00) -> -3% (28.50 -> 921.50) -> -2% (18.43 -> 903.07)
        var invoice = Outgoing(null,
            new InvoiceLineData(null, "Ürün", 1m, 1000m, 20m,
                Discounts:
                [
                    new LineDiscount(DiscountType.Percentage, 5m),
                    new LineDiscount(DiscountType.Percentage, 3m),
                    new LineDiscount(DiscountType.Percentage, 2m)
                ]));
        var line = invoice.Lines[0];

        Assert.Equal(1000.00m, line.GrossAmount);
        Assert.Equal(96.93m, line.DiscountAmount);
        Assert.Equal(9.69m, line.DiscountRate);
        Assert.Equal(903.07m, line.NetAmount);
        Assert.Equal(180.61m, line.VatAmount);
        Assert.Equal(1083.68m, line.LineTotal);
    }

    [Fact]
    public void FixedAmountDiscount_ReducesNetAndCalculatesEffectiveRate()
    {
        var invoice = Outgoing(null,
            new InvoiceLineData(null, "Ürün", 2m, 250m, 20m,
                Discounts: [new LineDiscount(DiscountType.Amount, 75m)]));
        var line = invoice.Lines[0];

        Assert.Equal(500.00m, line.GrossAmount);
        Assert.Equal(75.00m, line.DiscountAmount);
        Assert.Equal(15.00m, line.DiscountRate);
        Assert.Equal(425.00m, line.NetAmount);
        Assert.Equal(85.00m, line.VatAmount);
        Assert.Equal(510.00m, line.LineTotal);
    }

    [Fact]
    public void MixedDiscount_PercentageThenFixedAmount_AppliesCascadingly()
    {
        // 1000 -> -10% (100 -> 900) -> -50 TL -> total 150 discount, 850 net
        var invoice = Outgoing(null,
            new InvoiceLineData(null, "Ürün", 1m, 1000m, 20m,
                Discounts:
                [
                    new LineDiscount(DiscountType.Percentage, 10m),
                    new LineDiscount(DiscountType.Amount, 50m)
                ]));
        var line = invoice.Lines[0];

        Assert.Equal(1000.00m, line.GrossAmount);
        Assert.Equal(150.00m, line.DiscountAmount);
        Assert.Equal(15.00m, line.DiscountRate);
        Assert.Equal(850.00m, line.NetAmount);
    }

    [Fact]
    public void ZeroValueDiscountSteps_AreFilteredOut()
    {
        var invoice = Outgoing(null,
            new InvoiceLineData(null, "Ürün", 1m, 100m, 20m,
                Discounts:
                [
                    new LineDiscount(DiscountType.Percentage, 0m),
                    new LineDiscount(DiscountType.Amount, 10m),
                    new LineDiscount(DiscountType.Amount, 0m)
                ]));
        var line = invoice.Lines[0];

        Assert.Equal([new LineDiscount(DiscountType.Amount, 10m)], line.Discounts);
        Assert.Equal(10m, line.DiscountAmount);
    }

    [Fact]
    public void DiscountExceedingGrossAmount_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => Outgoing(null,
            new InvoiceLineData(null, "Ürün", 1m, 100m, 20m,
                Discounts: [new LineDiscount(DiscountType.Amount, 100.01m)])));

        Assert.Throws<DomainException>(() => Outgoing(null,
            new InvoiceLineData(null, "Ürün", 1m, 100m, 20m,
                Discounts:
                [
                    new LineDiscount(DiscountType.Percentage, 50m),
                    new LineDiscount(DiscountType.Amount, 50.01m)
                ])));
    }

    [Fact]
    public void InvalidDiscountStepValues_ThrowDomainException()
    {
        Assert.Throws<DomainException>(() => Outgoing(null,
            new InvoiceLineData(null, "Ürün", 1m, 100m, 20m,
                Discounts: [new LineDiscount(DiscountType.Percentage, 101m)])));

        Assert.Throws<DomainException>(() => Outgoing(null,
            new InvoiceLineData(null, "Ürün", 1m, 100m, 20m,
                Discounts: [new LineDiscount(DiscountType.Amount, -1m)])));
    }

    [Fact]
    public void CascadingDiscounts_InteractProperlyWithInvoiceLevelDiscount()
    {
        // Line 1: 1000 - (10% + 100) = 1000 - 200 = 800 discounted
        // Line 2: 200 discounted
        // Total discounted = 1000; 10% invoice discount = 100 -> shared 80 / 20
        var invoice = Outgoing(Header(invoiceDiscountRate: 10m),
            new InvoiceLineData(null, "Kalem 1", 1m, 1000m, 20m,
                Discounts:
                [
                    new LineDiscount(DiscountType.Percentage, 10m),
                    new LineDiscount(DiscountType.Amount, 100m)
                ]),
            new InvoiceLineData(null, "Kalem 2", 1m, 200m, 10m));

        var (first, second) = (invoice.Lines[0], invoice.Lines[1]);
        Assert.Equal(800m, first.DiscountedAmount);
        Assert.Equal(80m, first.InvoiceDiscountShare);
        Assert.Equal(720m, first.NetAmount);
        Assert.Equal(144m, first.VatAmount);

        Assert.Equal(20m, second.InvoiceDiscountShare);
        Assert.Equal(180m, second.NetAmount);
        Assert.Equal(18m, second.VatAmount);

        Assert.Equal(1200m, invoice.SubTotal);
        Assert.Equal(300m, invoice.DiscountTotal);
        Assert.Equal(162m, invoice.VatTotal);
        Assert.Equal(1062m, invoice.Total);
    }

    [Fact]
    public void Barcode_IsTrimmedAndNullWhenWhitespace_OnInvoiceAndDespatchLines()
    {
        var invoice = Outgoing(null,
            new InvoiceLineData(null, "Barkodlu", 1m, 100m, 20m, Barcode: "  8690000000011  "),
            new InvoiceLineData(null, "Boşluk", 1m, 100m, 20m, Barcode: "   "));

        Assert.Equal("8690000000011", invoice.Lines[0].Barcode);
        Assert.Null(invoice.Lines[1].Barcode);

        var despatch = Despatch.Create(new DespatchHeader(
            new DateTime(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc),
            null,
            Company,
            new DespatchTransport(DriverName: "Ali", DriverSurname: "Yılmaz", DriverIdNumber: "10000000146", VehiclePlate: "34ABC123"),
            DeliveryPostalCode: "34710"));
        despatch.ReplaceLines([
            new DespatchLineData(null, "Ürün A", 2m, Barcode: "  8691234567890 "),
            new DespatchLineData(null, "Ürün B", 1m, Barcode: "  ")
        ]);

        Assert.Equal("8691234567890", despatch.Lines[0].Barcode);
        Assert.Null(despatch.Lines[1].Barcode);

        despatch.Issue("IRS2026000000001");
        var billed = DespatchInvoicing.CreateInvoice([despatch], new Dictionary<Guid, ProductSalesTerms>(), DateTime.UtcNow);
        Assert.Equal("8691234567890", billed.Lines[0].Barcode);
        Assert.Null(billed.Lines[1].Barcode);
    }

    [Fact]
    public void UblInvoiceWriter_EmitsStandardItemIdentification_OnlyWhenBarcodePresent()
    {
        var baseDoc = EDocumentSamples.Document();
        var baseLine = baseDoc.Lines[0];

        var docWithBarcode = baseDoc with
        {
            Lines =
            [
                baseLine with { Barcode = "  8690000000011  " },
                baseLine with { LineNumber = 2, Barcode = null }
            ]
        };

        var ubl = UblInvoiceWriter.Write(docWithBarcode, EDocumentSamples.Seller);
        var ublLines = ubl.Elements(Cac + "InvoiceLine").ToList();

        var firstStdId = ublLines[0].Element(Cac + "Item")!.Element(Cac + "StandardItemIdentification");
        Assert.NotNull(firstStdId);
        Assert.Equal("8690000000011", firstStdId!.Element(Cbc + "ID")!.Value);

        var secondStdId = ublLines[1].Element(Cac + "Item")!.Element(Cac + "StandardItemIdentification");
        Assert.Null(secondStdId);
    }

    [Fact]
    public void UblDespatchWriter_EmitsStandardItemIdentification_OnlyWhenBarcodePresent()
    {
        var baseDoc = EDespatchTests.Document();
        var baseLine = baseDoc.Lines[0];

        var docWithBarcode = baseDoc with
        {
            Lines =
            [
                baseLine with { Barcode = " 8690000000022 " },
                baseLine with { LineNumber = 2, Barcode = null }
            ]
        };

        var ubl = UblDespatchWriter.Write(docWithBarcode, EDocumentSamples.Seller);
        var ublLines = ubl.Elements(Cac + "DespatchLine").ToList();

        var firstStdId = ublLines[0].Element(Cac + "Item")!.Element(Cac + "StandardItemIdentification");
        Assert.NotNull(firstStdId);
        Assert.Equal("8690000000022", firstStdId!.Element(Cbc + "ID")!.Value);

        var secondStdId = ublLines[1].Element(Cac + "Item")!.Element(Cac + "StandardItemIdentification");
        Assert.Null(secondStdId);
    }

    [Fact]
    public void ApplicationDtosAndValidators_MapAndValidateDiscountsAndBarcode()
    {
        var item = new InvoiceLineItem(
            null,
            "Kalem",
            1m,
            1000m,
            20m,
            Barcode: "8690000000099",
            Discounts: [new LineDiscountDto(DiscountType.Percentage, 10m), new LineDiscountDto(DiscountType.Amount, 50m)]);

        var invoice = Outgoing(null, item.ToDomain());
        var dto = InvoiceLineDto.From(invoice.Lines[0]);

        Assert.Equal("8690000000099", dto.Barcode);
        Assert.Equal(150m, dto.DiscountAmount);
        Assert.Equal(15m, dto.DiscountRate);
        Assert.Equal(
            [new LineDiscountDto(DiscountType.Percentage, 10m), new LineDiscountDto(DiscountType.Amount, 50m)],
            dto.Discounts);

        var invoiceValidator = new CreateInvoiceCommandValidator();
        var badInvoice = new CreateInvoiceCommand(
            InvoiceType.Outgoing,
            DateTime.UtcNow,
            Lines:
            [
                new InvoiceLineItem(null, "Kalem", 1m, 100m, 20m,
                    Discounts: [new LineDiscountDto(DiscountType.Percentage, 120m)])
            ]);
        Assert.False(invoiceValidator.Validate(badInvoice).IsValid);

        var despatchValidator = new CreateDespatchCommandValidator();
        var badDespatch = new CreateDespatchCommand(
            DateTime.UtcNow,
            DateTime.UtcNow,
            Lines: [new DespatchLineItem(null, "Kalem", 1m, Barcode: new string('1', 101))]);
        Assert.False(despatchValidator.Validate(badDespatch).IsValid);
    }
}
