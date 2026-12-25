using BuildingBlocks.Domain.Common;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace AydoganERP.Tests;

public class DespatchTransportTests
{
    [Theory]
    [InlineData("10000000146", true)]
    [InlineData("12345678950", true)]
    [InlineData("12345678901", false)] // wrong check digits
    [InlineData("02345678950", false)] // starts with zero
    [InlineData("1234567895", false)]
    [InlineData("1234567895a", false)]
    [InlineData(null, false)]
    public void Tckn_IsCheckedByItsAlgorithm(string? value, bool valid) => Assert.Equal(valid, Tckn.IsValid(value));

    [Fact]
    public void Driver_NeedsAValidTckn_AndIsTrimmed()
    {
        Assert.Throws<DomainException>(() => Driver.Create("Ali", "Yılmaz", "12345678901", null));

        var driver = Driver.Create(" Ali ", " Yılmaz ", " 10000000146 ", " ");
        Assert.Equal("Ali", driver.FirstName);
        Assert.Equal("Yılmaz", driver.LastName);
        Assert.Equal("10000000146", driver.IdNumber);
        Assert.Null(driver.Phone);
        Assert.True(driver.IsActive);
    }

    [Theory]
    [InlineData("34 abc 123", "34ABC123")]
    [InlineData(" 06-ab-1234 ", "06AB1234")]
    [InlineData("35\tz 99", "35Z99")]
    public void Plate_IsUpperCaseWithoutSpaces(string input, string expected)
    {
        Assert.Equal(expected, Plate.Normalize(input));
        Assert.Equal(expected, Vehicle.Create(input, VehicleKind.Trailer).PlateNumber);
    }

    [Fact]
    public void Vehicle_RejectsAnEmptyOrOddPlate()
    {
        Assert.Throws<DomainException>(() => Vehicle.Create("  ", VehicleKind.Vehicle));
        Assert.Throws<DomainException>(() => Vehicle.Create("34/ABC", VehicleKind.Vehicle));
        Assert.Throws<DomainException>(() => Vehicle.Create("34ABC1", (VehicleKind)9));
    }
}

public class DespatchInvoicingTests
{
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

    private static InvoiceParty Receiver(string taxNumber = "1234567890") =>
        new(
            taxNumber,
            "Alıcı A.Ş.",
            "Kadıköy",
            null,
            "İstanbul",
            "Kadıköy",
            "Moda Cd. 1",
            null,
            null,
            "urn:mail:irsaliyepk@alici.com"
        );

    private static Despatch Issued(
        string number,
        DateTime date,
        InvoiceParty? party = null,
        Guid? customerId = null,
        params DespatchLineData[] lines
    )
    {
        var despatch = Despatch.Create(
            new DespatchHeader(
                date,
                date,
                customerId,
                party ?? Receiver(),
                new DespatchTransport(
                    DriverName: "Ali",
                    DriverSurname: "Yılmaz",
                    DriverIdNumber: "10000000146",
                    VehiclePlate: "34ABC123"
                ),
                DeliveryPostalCode: "34710"
            )
        );
        despatch.ReplaceLines(lines.Length == 0 ? [new DespatchLineData(null, "Ürün", 1, UnitPrice: 10)] : lines);
        despatch.Issue(number);
        return despatch;
    }

    private static readonly Dictionary<Guid, ProductSalesTerms> NoProducts = new();

    [Fact]
    public void Invoice_TakesTheLines_AndTheDespatchReferences_AndMarksTheDespatches()
    {
        var customerId = Guid.NewGuid();
        // 22:30 UTC is the next day in Turkey: the reference carries the Turkish date.
        var first = Issued(
            "IRS2026000000002",
            new DateTime(2026, 12, 15, 22, 30, 0, DateTimeKind.Utc),
            customerId: customerId,
            lines:
            [
                new DespatchLineData(ProductId, "Vida", 4, "C62", "V-1"),
                new DespatchLineData(null, "Somun", 2, "KGM", UnitPrice: 7.5m)
            ]
        );
        var second = Issued(
            "IRS2026000000001",
            new DateTime(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc),
            customerId: customerId,
            lines: [new DespatchLineData(Guid.NewGuid(), "Pul", 3)]
        );

        var invoice = DespatchInvoicing.CreateInvoice(
            [first, second],
            new Dictionary<Guid, ProductSalesTerms> { [ProductId] = new(100, 10, null) },
            Now
        );

        Assert.Equal(InvoiceType.Outgoing, invoice.InvoiceType);
        Assert.Equal(InvoiceStatus.Draft, invoice.Status);
        Assert.Equal(customerId, invoice.CustomerId);
        Assert.Equal("1234567890", invoice.Party.TaxNumber);
        Assert.Null(invoice.Party.PkAlias);

        Assert.Equal(["IRS2026000000001", "IRS2026000000002"], invoice.DespatchReferences.Select(r => r.Number));
        Assert.Equal(new DateTime(2026, 12, 16), invoice.DespatchReferences[1].Date.Date);

        // Oldest despatch first; a line without its own price takes the product's, an unknown product is priced 0.
        Assert.Equal(["Pul", "Vida", "Somun"], invoice.Lines.Select(l => l.Description));
        var pul = invoice.Lines[0];
        Assert.Equal(0, pul.UnitPrice);
        Assert.Equal(DespatchInvoicing.DefaultVatRate, pul.VatRate);
        var vida = invoice.Lines[1];
        Assert.Equal(
            (ProductId, "V-1", 4m, 100m, 10m),
            (vida.ProductId!.Value, vida.ProductCode!, vida.Quantity, vida.UnitPrice, vida.VatRate)
        );
        var somun = invoice.Lines[2];
        Assert.Equal(("KGM", 2m, 7.5m), (somun.UnitCode, somun.Quantity, somun.UnitPrice));
        Assert.Equal(400 + 15 + 40 + 3, invoice.Total);

        Assert.All(new[] { first, second }, d => Assert.Equal(invoice.Id, d.InvoiceId));
    }

    [Fact]
    public void Invoice_RejectsDifferentReceivers()
    {
        var a = Issued("IRS2026000000001", Now);
        var b = Issued("IRS2026000000002", Now, Receiver("9876543210"));

        var error = Assert.Throws<DomainException>(() => DespatchInvoicing.CreateInvoice([a, b], NoProducts, Now));
        Assert.Contains("aynı alıcı", error.Message);
        Assert.Null(a.InvoiceId);
    }

    [Fact]
    public void Invoice_RejectsABilledDespatch_UntilItsInvoiceIsCancelled()
    {
        var despatch = Issued("IRS2026000000001", Now);
        DespatchInvoicing.CreateInvoice([despatch], NoProducts, Now);

        var error = Assert.Throws<DomainException>(() => DespatchInvoicing.CreateInvoice([despatch], NoProducts, Now));
        Assert.Contains("zaten faturalandırılmış", error.Message);

        despatch.ClearInvoice();
        Assert.NotEqual(Guid.Empty, DespatchInvoicing.CreateInvoice([despatch], NoProducts, Now).Id);
    }

    [Theory]
    // Despatched at 14:00 and shipped at 01:00 the same Turkish day.
    [InlineData("2027-01-10T11:00:00Z", "2027-01-09T22:00:00Z", false)]
    // Despatched at 00:30 and shipped at 05:00 the Turkish day before.
    [InlineData("2027-01-09T21:30:00Z", "2027-01-09T02:00:00Z", true)]
    public void ShipmentDate_IsHeldAgainstTheDespatchDayInTurkey(string despatched, string shipped, bool tooEarly)
    {
        static DateTime Utc(string value) => DateTime.Parse(value, null, System.Globalization.DateTimeStyles.AdjustToUniversal);
        var draft = Despatch.Create(new DespatchHeader(Utc(despatched), Utc(shipped), null, Receiver(), DespatchTransport.Empty));

        Assert.Equal(tooEarly, draft.GetIssueProblems().Contains("Mallar irsaliye tarihinden önce sevk edilemez."));
    }

    [Fact]
    public void Invoice_RejectsADraft_AndAnEmptySelection()
    {
        var draft = Despatch.Create(new DespatchHeader(Now, Now, null, Receiver(), DespatchTransport.Empty));
        draft.ReplaceLines([new DespatchLineData(null, "Ürün", 1)]);

        Assert.Throws<DomainException>(() => DespatchInvoicing.CreateInvoice([draft], NoProducts, Now));
        Assert.Throws<DomainException>(() => DespatchInvoicing.CreateInvoice([], NoProducts, Now));
        Assert.Throws<DomainException>(() => draft.MarkInvoiced(Guid.NewGuid()));
    }

    [Fact]
    public void ZeroVatProduct_BringsItsExemptionCode()
    {
        var despatch = Issued("IRS2026000000001", Now, lines: [new DespatchLineData(ProductId, "Kitap", 1)]);
        var invoice = DespatchInvoicing.CreateInvoice(
            [despatch],
            new Dictionary<Guid, ProductSalesTerms> { [ProductId] = new(50, 0, "351") },
            Now
        );

        Assert.Equal((0m, "351"), (invoice.Lines[0].VatRate, invoice.Lines[0].VatExemptionCode!));
    }

    [Fact]
    public void Invoice_PricesALineByItsUnit_WhenTheCardHasAPriceForIt()
    {
        var despatch = Issued(
            "IRS2026000000001",
            Now,
            lines: [new DespatchLineData(ProductId, "Su", 2, "BX"), new DespatchLineData(ProductId, "Su", 5, "C62"), new DespatchLineData(ProductId, "Su", 1, "KGM")]
        );
        var terms = new ProductSalesTerms(10, 20, null, new Dictionary<string, decimal> { ["BX"] = 110 });

        var invoice = DespatchInvoicing.CreateInvoice([despatch], new Dictionary<Guid, ProductSalesTerms> { [ProductId] = terms }, Now);

        Assert.Equal([110m, 10m, 10m], invoice.Lines.Select(l => l.UnitPrice));
    }
}
