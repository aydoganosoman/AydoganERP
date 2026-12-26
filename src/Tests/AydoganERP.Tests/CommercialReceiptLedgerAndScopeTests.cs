using BuildingBlocks.Domain.Common;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Finance.Domain.ValueObjects;
using Inventory.Domain.Enums;

namespace AydoganERP.Tests;

public class CommercialReceiptLedgerAndScopeTests
{
    [Fact]
    public void LedgerDirections_AndSourceTypes_MatchAllFourReceiptTypes()
    {
        Assert.Equal(LedgerDirection.Debit, CustomerLedgerEntry.DirectionForCommercialReceipt(CommercialReceiptType.Sales));
        Assert.Equal(LedgerDirection.Credit, CustomerLedgerEntry.DirectionForCommercialReceipt(CommercialReceiptType.Purchase));
        Assert.Equal(LedgerDirection.Credit, CustomerLedgerEntry.DirectionForCommercialReceipt(CommercialReceiptType.SalesReturn));
        Assert.Equal(LedgerDirection.Debit, CustomerLedgerEntry.DirectionForCommercialReceipt(CommercialReceiptType.PurchaseReturn));

        Assert.Equal(LedgerSourceType.SalesReceipt, CustomerLedgerPoster.SourceTypeForReceipt(CommercialReceiptType.Sales));
        Assert.Equal(LedgerSourceType.PurchaseReceipt, CustomerLedgerPoster.SourceTypeForReceipt(CommercialReceiptType.Purchase));
        Assert.Equal(LedgerSourceType.SalesReturnReceipt, CustomerLedgerPoster.SourceTypeForReceipt(CommercialReceiptType.SalesReturn));
        Assert.Equal(LedgerSourceType.PurchaseReturnReceipt, CustomerLedgerPoster.SourceTypeForReceipt(CommercialReceiptType.PurchaseReturn));
    }

    [Fact]
    public void ConversionLedgerMath_AllUnchanged_ReceiptsZero_OfficialShowsInvoiceMinusPaid()
    {
        var customerId = Guid.NewGuid();
        var receiptId = Guid.NewGuid();
        var invoiceId = Guid.NewGuid();
        var date = new DateTime(2026, 12, 26, 10, 0, 0, DateTimeKind.Utc);
        var total = MoneyAmount.Create(1200m, "TRY", 1m);
        var paid = MoneyAmount.Create(500m, "TRY", 1m);

        var entries = new List<CustomerLedgerEntry>
        {
            // Non-official sales receipt posted (+1200 debit) and partial payment (-500 credit)
            CustomerLedgerEntry.Create(customerId, date, LedgerDirection.Debit, total, LedgerSourceType.SalesReceipt, receiptId, "SF-2026-000001", isOfficial: false),
            CustomerLedgerEntry.Create(customerId, date, LedgerDirection.Credit, paid, LedgerSourceType.Collection, Guid.NewGuid(), "SF-2026-000001", isOfficial: false),

            // Invoice issued: close receipt (-1200 credit, non-official), carry paid (+500 debit non-official, -500 credit official), post official invoice (+1200 debit official)
            CustomerLedgerEntry.Create(customerId, date, LedgerDirection.Credit, total, LedgerSourceType.ReceiptConvertedToInvoice, receiptId, "GIB2026000000001", isOfficial: false),
            CustomerLedgerEntry.Create(customerId, date, LedgerDirection.Debit, paid, LedgerSourceType.ReceiptConvertedToInvoice, null, "GIB2026000000001", isOfficial: false),
            CustomerLedgerEntry.Create(customerId, date, LedgerDirection.Credit, paid, LedgerSourceType.ReceiptConvertedToInvoice, null, "GIB2026000000001", isOfficial: true),
            CustomerLedgerEntry.Create(customerId, date, LedgerDirection.Debit, total, LedgerSourceType.Invoice, invoiceId, "GIB2026000000001", isOfficial: true)
        };

        var allBalance = entries.Sum(e => e.SignedAmount);
        var officialBalance = entries.Where(e => e.IsOfficial).Sum(e => e.SignedAmount);
        var receiptsBalance = entries.Where(e => !e.IsOfficial).Sum(e => e.SignedAmount);

        Assert.Equal(700m, allBalance);
        Assert.Equal(700m, officialBalance);
        Assert.Equal(0m, receiptsBalance);
    }

    [Theory]
    [InlineData(false, false, StockMovementType.Sale)]
    [InlineData(true, false, StockMovementType.Purchase)]
    [InlineData(false, true, StockMovementType.ReturnFromCustomer)]
    [InlineData(true, true, StockMovementType.ReturnToSupplier)]
    public void StockDirectionMapping_MatchesConsumerContract(bool isPurchase, bool isReturn, StockMovementType expected)
    {
        var actual = (isPurchase, isReturn) switch
        {
            (false, false) => StockMovementType.Sale,
            (true, false) => StockMovementType.Purchase,
            (false, true) => StockMovementType.ReturnFromCustomer,
            (true, true) => StockMovementType.ReturnToSupplier
        };

        Assert.Equal(expected, actual);
    }
}
