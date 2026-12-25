using System.Text.Json;
using BuildingBlocks.Domain.Common;
using CompanySettings.Contracts;
using CompanySettings.Domain.Entities;
using Finance.Domain.Entities;
using Inventory.Domain.Entities;
using CompanySettings.Contracts.Enums;
using Finance.Domain.Enums;

namespace AydoganERP.Tests;

public class WarehouseAndDocumentIntegrationUnitTests
{
    [Fact]
    public void CompanyDefaults_SupportsNegativeStockPolicy_AndRejectsInvalidValue()
    {
        var defaults = CompanyDefaults.Standard();
        Assert.Equal(NegativeStockPolicy.Warn, defaults.NegativeStockPolicy);

        defaults.Update(20, false, "C62", "TRY", DefaultInvoiceScenario.Basic, null, true, null, NegativeStockPolicy.Block);
        Assert.Equal(NegativeStockPolicy.Block, defaults.NegativeStockPolicy);

        defaults.Update(20, false, "C62", "TRY", DefaultInvoiceScenario.Basic, null, true, null, NegativeStockPolicy.Allow);
        Assert.Equal(NegativeStockPolicy.Allow, defaults.NegativeStockPolicy);

        Assert.Throws<DomainException>(() =>
            defaults.Update(20, false, "C62", "TRY", DefaultInvoiceScenario.Basic, null, true, null, (NegativeStockPolicy)99));
    }

    [Fact]
    public void InvoiceAndDespatch_KeepHeaderWarehouseAndLineOverride()
    {
        var headerWarehouseId = Guid.NewGuid();
        var lineOverrideWarehouseId = Guid.NewGuid();
        var party = new InvoiceParty("1234567890", "Test A.Ş.", "Kadıköy", "Türkiye", "İstanbul", "Kadıköy", "Adres", null, null, "urn:mail:defaultpk");

        var invoice = Invoice.Create(
            InvoiceType.Outgoing,
            new InvoiceHeader(DateTime.UtcNow, null, party, EDocumentType.EInvoice, InvoiceScenario.Basic, WarehouseId: headerWarehouseId));
        invoice.ReplaceLines([
            new InvoiceLineData(Guid.NewGuid(), "Ürün 1", 2, 100, 20),
            new InvoiceLineData(Guid.NewGuid(), "Ürün 2", 1, 50, 20, WarehouseId: lineOverrideWarehouseId)
        ]);

        Assert.Equal(headerWarehouseId, invoice.WarehouseId);
        Assert.Null(invoice.Lines[0].WarehouseId);
        Assert.Equal(lineOverrideWarehouseId, invoice.Lines[1].WarehouseId);

        var despatch = Despatch.Create(
            new DespatchHeader(
                DateTime.UtcNow, DateTime.UtcNow, null, party,
                new DespatchTransport(DriverName: "Ali", DriverSurname: "Veli", DriverIdNumber: "12345678901", VehiclePlate: "34ABC123"),
                DeliveryPostalCode: "34710",
                WarehouseId: headerWarehouseId));
        despatch.ReplaceLines([
            new DespatchLineData(Guid.NewGuid(), "Ürün 1", 3),
            new DespatchLineData(Guid.NewGuid(), "Ürün 2", 4, WarehouseId: lineOverrideWarehouseId)
        ]);

        Assert.Equal(headerWarehouseId, despatch.WarehouseId);
        Assert.Null(despatch.Lines[0].WarehouseId);
        Assert.Equal(lineOverrideWarehouseId, despatch.Lines[1].WarehouseId);
    }

    [Fact]
    public void DespatchInvoicing_PropagatesSharedHeaderWarehouse_AndClearsHeaderWhenMixed()
    {
        var wh1 = Guid.NewGuid();
        var wh2 = Guid.NewGuid();
        var whOverride = Guid.NewGuid();
        var party = new InvoiceParty("1234567890", "Alıcı A.Ş.", "Kadıköy", "Türkiye", "İstanbul", "Kadıköy", "Adres", null, null, "urn:mail:defaultpk");
        var transport = new DespatchTransport(DriverName: "Ali", DriverSurname: "Veli", DriverIdNumber: "12345678901", VehiclePlate: "34ABC123");

        var d1 = Despatch.Create(new DespatchHeader(DateTime.UtcNow, DateTime.UtcNow, null, party, transport, DeliveryPostalCode: "34710", WarehouseId: wh1));
        d1.ReplaceLines([new DespatchLineData(Guid.NewGuid(), "Ürün A", 2, UnitPrice: 100)]);
        d1.Issue("IRS2026000000001");

        var d2Same = Despatch.Create(new DespatchHeader(DateTime.UtcNow, DateTime.UtcNow, null, party, transport, DeliveryPostalCode: "34710", WarehouseId: wh1));
        d2Same.ReplaceLines([new DespatchLineData(Guid.NewGuid(), "Ürün B", 1, UnitPrice: 200, WarehouseId: whOverride)]);
        d2Same.Issue("IRS2026000000002");

        var sameInvoice = DespatchInvoicing.CreateInvoice([d1, d2Same], new Dictionary<Guid, ProductSalesTerms>(), DateTime.UtcNow);
        Assert.Equal(wh1, sameInvoice.WarehouseId);
        Assert.Equal(wh1, sameInvoice.Lines[0].WarehouseId);
        Assert.Equal(whOverride, sameInvoice.Lines[1].WarehouseId);

        var d3 = Despatch.Create(new DespatchHeader(DateTime.UtcNow, DateTime.UtcNow, null, party, transport, DeliveryPostalCode: "34710", WarehouseId: wh1));
        d3.ReplaceLines([new DespatchLineData(Guid.NewGuid(), "Ürün C", 1, UnitPrice: 50)]);
        d3.Issue("IRS2026000000003");

        var d4Other = Despatch.Create(new DespatchHeader(DateTime.UtcNow, DateTime.UtcNow, null, party, transport, DeliveryPostalCode: "34710", WarehouseId: wh2));
        d4Other.ReplaceLines([new DespatchLineData(Guid.NewGuid(), "Ürün D", 5, UnitPrice: 30)]);
        d4Other.Issue("IRS2026000000004");

        var mixedInvoice = DespatchInvoicing.CreateInvoice([d3, d4Other], new Dictionary<Guid, ProductSalesTerms>(), DateTime.UtcNow);
        Assert.Null(mixedInvoice.WarehouseId);
        Assert.Equal(wh1, mixedInvoice.Lines[0].WarehouseId);
        Assert.Equal(wh2, mixedInvoice.Lines[1].WarehouseId);
    }

    [Fact]
    public void StockDocumentLine_DeserializesLegacyJsonWithoutWarehouseId()
    {
        var productId = Guid.NewGuid();
        var legacyJson = $$"""[{"ProductId":"{{productId}}","UnitCode":"C62","Quantity":7.5}]""";

        var lines = JsonSerializer.Deserialize<List<StockDocumentLine>>(legacyJson);

        Assert.NotNull(lines);
        var line = Assert.Single(lines);
        Assert.Equal(productId, line.ProductId);
        Assert.Equal("C62", line.UnitCode);
        Assert.Equal(7.5m, line.Quantity);
        Assert.Null(line.WarehouseId);
    }
}
