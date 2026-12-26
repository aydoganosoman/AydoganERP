using BuildingBlocks.Domain.Common;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Finance.Domain.Events;
using Finance.Domain.ValueObjects;

namespace AydoganERP.Tests;

public class CommercialReceiptDomainTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
    private static readonly InvoiceParty BuyerParty = new(
        "1234567890", "Müşteri A.Ş.", "Kadıköy", "Türkiye", "İstanbul", "Kadıköy", "Adres", null, null, null);

    [Fact]
    public void VatExcluded_LineAndReceiptDiscount_ComputesExactTotals()
    {
        var receipt = CommercialReceipt.Create(
            CommercialReceiptType.Sales,
            new CommercialReceiptHeader(
                ReceiptDate: NowUtc,
                Channel: CommercialReceiptChannel.Trade,
                CustomerId: Guid.NewGuid(),
                CustomerName: "Müşteri A.Ş.",
                ReceiptDiscountAmount: 10m,
                RoundingAmount: 0.01m));

        receipt.ReplaceLines([
            new CommercialReceiptLineData(null, "Ürün A", 2m, 100m, 20m,
                Discounts: [new LineDiscount(DiscountType.Percentage, 10m)]),
            new CommercialReceiptLineData(null, "Ürün B", 1m, 50m, 10m)
        ]);

        // Line 1: gross 200, discount 20, discounted 180
        // Line 2: gross 50, discount 0, discounted 50
        // Total discounted = 230; header discount 10 shared proportionally
        Assert.Equal(PriceMode.VatExcluded, receipt.PriceMode);
        Assert.Equal(250m, receipt.SubTotal);
        Assert.Equal(30m, receipt.DiscountTotal);
        Assert.Equal(receipt.Lines.Sum(l => l.VatAmount), receipt.VatTotal);
        Assert.Equal(receipt.Lines.Sum(l => l.LineTotal), receipt.Total);
        Assert.Equal(receipt.Total + 0.01m, receipt.PayableTotal);
    }

    [Fact]
    public void VatIncluded_RetailPos_DefaultsToVatIncludedAndZeroCentDrift()
    {
        var receipt = CommercialReceipt.Create(
            CommercialReceiptType.Sales,
            new CommercialReceiptHeader(
                ReceiptDate: NowUtc,
                Channel: CommercialReceiptChannel.RetailPos,
                ReceiptDiscountAmount: 15m));

        receipt.ReplaceLines([
            new CommercialReceiptLineData(null, "Süt 1L", 3m, 40m, 1m),
            new CommercialReceiptLineData(null, "Kahve 250g", 1m, 120m, 20m,
                Discounts: [new LineDiscount(DiscountType.Amount, 20m)])
        ]);

        Assert.Equal(PriceMode.VatIncluded, receipt.PriceMode);
        Assert.Equal("Perakende Müşteri", receipt.CustomerName);

        // Line 1: gross 120, discounted 120
        // Line 2: gross 120, discount 20, discounted 100
        // Header discount 15 -> Total = 205 exact!
        Assert.Equal(240m, receipt.SubTotal);
        Assert.Equal(35m, receipt.DiscountTotal);
        Assert.Equal(205m, receipt.Total);
        Assert.Equal(205m, receipt.PayableTotal);
        Assert.All(receipt.Lines, l => Assert.Equal(l.LineTotal, l.NetAmount + l.VatAmount));
    }

    [Fact]
    public void Payment_CashChangeAndNonCashTenderedValidation()
    {
        var receiptId = Guid.NewGuid();
        var txId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var money = MoneyAmount.Create(175.50m, "TRY", 1m);

        var cashPayment = CommercialReceiptPayment.Create(
            receiptId, txId, accountId, PaymentChannel.Cash, money, NowUtc, tenderedAmount: 200m);
        Assert.Equal(200m, cashPayment.TenderedAmount);
        Assert.Equal(24.50m, cashPayment.ChangeAmount);

        Assert.Throws<DomainException>(() => CommercialReceiptPayment.Create(
            receiptId, txId, accountId, PaymentChannel.CreditCardPos, money, NowUtc, tenderedAmount: 200m));

        Assert.Throws<DomainException>(() => CommercialReceiptPayment.Create(
            receiptId, txId, accountId, PaymentChannel.Cash, money, NowUtc, tenderedAmount: 100m));
    }

    [Theory]
    [InlineData(CommercialReceiptType.Sales, CommercialReceiptChannel.Trade, "SF", false, false, true)]
    [InlineData(CommercialReceiptType.Purchase, CommercialReceiptChannel.Trade, "AF", true, false, false)]
    [InlineData(CommercialReceiptType.SalesReturn, CommercialReceiptChannel.Trade, "SIF", false, true, false)]
    [InlineData(CommercialReceiptType.PurchaseReturn, CommercialReceiptChannel.Trade, "AIF", true, true, true)]
    [InlineData(CommercialReceiptType.Sales, CommercialReceiptChannel.RetailPos, "PSF", false, false, true)]
    [InlineData(CommercialReceiptType.SalesReturn, CommercialReceiptChannel.RetailPos, "PIF", false, true, false)]
    public void PrefixesAndDirectionFlags_MatchReceiptTypeAndChannel(
        CommercialReceiptType type,
        CommercialReceiptChannel channel,
        string expectedPrefix,
        bool expectedIsPurchase,
        bool expectedIsReturn,
        bool expectedIsMoneyIn)
    {
        Assert.Equal(expectedPrefix, CommercialReceiptPrefixes.For(type, channel));

        var receipt = CommercialReceipt.Create(type, new CommercialReceiptHeader(NowUtc, channel));
        Assert.Equal(expectedIsPurchase, receipt.IsPurchase);
        Assert.Equal(expectedIsReturn, receipt.IsReturn);
        Assert.Equal(expectedIsMoneyIn, receipt.IsMoneyIn);
    }

    [Fact]
    public void PostAndCancel_RaisesDomainEventsAndBlocksCancelWhenConverted()
    {
        var receipt = CommercialReceipt.Create(
            CommercialReceiptType.Sales,
            new CommercialReceiptHeader(NowUtc, CommercialReceiptChannel.Trade, CustomerId: Guid.NewGuid()));
        receipt.ReplaceLines([new CommercialReceiptLineData(Guid.NewGuid(), "Ürün", 1m, 100m, 20m)]);

        receipt.Post("SF-2026-000001", NowUtc);
        Assert.Equal(CommercialReceiptStatus.Posted, receipt.Status);
        Assert.Single(receipt.DomainEvents);
        Assert.True(receipt.DomainEvents.TryTake(out var postedEvent));
        Assert.IsType<CommercialReceiptPosted>(postedEvent);

        var invoiceId = Guid.NewGuid();
        receipt.MarkConverted(invoiceId, NowUtc);
        Assert.Throws<DomainException>(() => receipt.Cancel(NowUtc, "test"));

        receipt.ClearConvertedInvoice();
        receipt.Cancel(NowUtc, "Hatalı fiş");
        Assert.Equal(CommercialReceiptStatus.Cancelled, receipt.Status);
        Assert.True(receipt.DomainEvents.TryTake(out var cancelledEvent));
        Assert.IsType<CommercialReceiptCancelled>(cancelledEvent);
    }

    [Fact]
    public void Invoicing_MergesMultipleVatIncludedReceiptsAndPreventsReuse()
    {
        var customerId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();

        var r1 = CommercialReceipt.Create(
            CommercialReceiptType.Sales,
            new CommercialReceiptHeader(NowUtc, CommercialReceiptChannel.RetailPos, CustomerId: customerId, WarehouseId: warehouseId));
        r1.ReplaceLines([new CommercialReceiptLineData(Guid.NewGuid(), "Mal A", 2m, 120m, 20m)]);
        r1.Post("PSF-2026-000001", NowUtc);

        var r2 = CommercialReceipt.Create(
            CommercialReceiptType.Sales,
            new CommercialReceiptHeader(NowUtc.AddMinutes(5), CommercialReceiptChannel.RetailPos, CustomerId: customerId, WarehouseId: warehouseId));
        r2.ReplaceLines([new CommercialReceiptLineData(Guid.NewGuid(), "Mal B", 1m, 110m, 10m)]);
        r2.Post("PSF-2026-000002", NowUtc.AddMinutes(5));

        var invoice = CommercialReceiptInvoicing.CreateInvoice(
            [r1, r2], BuyerParty, customerId, EDocumentType.EArchive, InvoiceScenario.EArchive, NowUtc.AddDays(1));

        Assert.Equal(InvoiceType.Outgoing, invoice.InvoiceType);
        Assert.Equal(InvoiceKind.Sale, invoice.Kind);
        Assert.Equal(warehouseId, invoice.WarehouseId);
        Assert.Equal(2, invoice.Lines.Count);
        Assert.Equal(350m, invoice.PayableTotal);
        Assert.Equal(invoice.Id, r1.ConvertedInvoiceId);
        Assert.Equal(invoice.Id, r2.ConvertedInvoiceId);

        Assert.Throws<DomainException>(() =>
            CommercialReceiptInvoicing.CreateInvoice([r1], BuyerParty, customerId, EDocumentType.EArchive, null, NowUtc));
    }

    [Fact]
    public void Invoicing_RejectsMixedTypesOrCurrenciesOrCustomers()
    {
        var c1 = Guid.NewGuid();
        var c2 = Guid.NewGuid();

        var sale = CommercialReceipt.Create(
            CommercialReceiptType.Sales, new CommercialReceiptHeader(NowUtc, CustomerId: c1));
        sale.ReplaceLines([new CommercialReceiptLineData(null, "A", 1m, 10m, 20m)]);
        sale.Post("SF-2026-000001", NowUtc);

        var purchase = CommercialReceipt.Create(
            CommercialReceiptType.Purchase, new CommercialReceiptHeader(NowUtc, CustomerId: c1));
        purchase.ReplaceLines([new CommercialReceiptLineData(null, "B", 1m, 10m, 20m)]);
        purchase.Post("AF-2026-000001", NowUtc);

        var otherCustomer = CommercialReceipt.Create(
            CommercialReceiptType.Sales, new CommercialReceiptHeader(NowUtc, CustomerId: c2));
        otherCustomer.ReplaceLines([new CommercialReceiptLineData(null, "C", 1m, 10m, 20m)]);
        otherCustomer.Post("SF-2026-000002", NowUtc);

        var usdSale = CommercialReceipt.Create(
            CommercialReceiptType.Sales, new CommercialReceiptHeader(NowUtc, CustomerId: c1, Currency: "USD", ExchangeRate: 35m));
        usdSale.ReplaceLines([new CommercialReceiptLineData(null, "D", 1m, 10m, 20m)]);
        usdSale.Post("SF-2026-000003", NowUtc);

        Assert.Throws<DomainException>(() => CommercialReceiptInvoicing.CreateInvoice([sale, purchase], BuyerParty, c1, EDocumentType.EArchive, null, NowUtc));
        Assert.Throws<DomainException>(() => CommercialReceiptInvoicing.CreateInvoice([sale, otherCustomer], BuyerParty, c1, EDocumentType.EArchive, null, NowUtc));
        Assert.Throws<DomainException>(() => CommercialReceiptInvoicing.CreateInvoice([sale, usdSale], BuyerParty, c1, EDocumentType.EArchive, null, NowUtc));
    }
}
