using Finance.Application.Abstractions;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CustomerLedger.Common;

/// <summary>
/// Shared helper that posts append-only customer ledger entries and keeps materialized per-currency balances in sync
/// inside the caller's DB transaction using row-level FOR UPDATE locks.
/// </summary>
public static class CustomerLedgerPoster
{
    public static async Task PostEntryAsync(
        IFinanceDbContext db,
        CustomerLedgerEntry entry,
        CancellationToken cancellationToken)
    {
        await db.LockCustomerBalanceAsync(entry.CustomerId, entry.Currency, cancellationToken);

        db.CustomerLedgerEntries.Add(entry);

        var now = DateTime.UtcNow;
        var balance = db.CustomerBalances.Local.FirstOrDefault(
                b => b.CustomerId == entry.CustomerId && b.Currency == entry.Currency)
            ?? await db.CustomerBalances.FirstOrDefaultAsync(
                b => b.CustomerId == entry.CustomerId && b.Currency == entry.Currency,
                cancellationToken);

        if (balance is null)
        {
            balance = CustomerBalance.Create(entry.CustomerId, entry.Currency, now);
            db.CustomerBalances.Add(balance);
        }

        balance.Apply(entry.Direction, entry.Amount, now);
    }

    public static async Task PostInvoiceIssuedAsync(
        IFinanceDbContext db,
        Invoice invoice,
        CancellationToken cancellationToken)
    {
        if (invoice.CustomerId is not { } customerId || invoice.PayableTotal <= 0m)
        {
            return;
        }

        var exists = await db.CustomerLedgerEntries
            .AsNoTracking()
            .AnyAsync(
                e => e.SourceType == LedgerSourceType.Invoice && e.SourceId == invoice.Id,
                cancellationToken);

        if (exists)
        {
            return;
        }

        var money = MoneyAmount.Create(invoice.PayableTotal, invoice.Currency, invoice.ExchangeRate);
        var direction = CustomerLedgerEntry.DirectionForInvoice(invoice.InvoiceType);
        var entryDate = TurkeyTime.InstantOf(invoice.InvoiceDate, invoice.IssueTime);
        var description = BuildInvoiceDescription(invoice, cancelled: false);

        var entry = CustomerLedgerEntry.Create(
            customerId,
            entryDate,
            direction,
            money,
            LedgerSourceType.Invoice,
            invoice.Id,
            invoice.DocumentNumber,
            description);
        entry.BranchId = invoice.BranchId;

        await PostEntryAsync(db, entry, cancellationToken);
    }

    public static async Task PostInvoiceCancelledAsync(
        IFinanceDbContext db,
        Invoice invoice,
        CancellationToken cancellationToken)
    {
        if (invoice.CustomerId is not { } customerId)
        {
            return;
        }

        var alreadyCancelled = await db.CustomerLedgerEntries
            .AsNoTracking()
            .AnyAsync(
                e => e.SourceType == LedgerSourceType.InvoiceCancellation && e.SourceId == invoice.Id,
                cancellationToken);

        if (alreadyCancelled)
        {
            return;
        }

        var original = await db.CustomerLedgerEntries
            .AsNoTracking()
            .FirstOrDefaultAsync(
                e => e.SourceType == LedgerSourceType.Invoice && e.SourceId == invoice.Id,
                cancellationToken);

        if (original is null)
        {
            return;
        }

        var money = MoneyAmount.Create(original.Amount, original.Currency, original.ExchangeRate);
        var reversalDirection = CustomerLedgerEntry.Opposite(original.Direction);
        var description = BuildInvoiceDescription(invoice, cancelled: true);

        var reversal = CustomerLedgerEntry.Create(
            customerId,
            DateTime.UtcNow,
            reversalDirection,
            money,
            LedgerSourceType.InvoiceCancellation,
            invoice.Id,
            invoice.DocumentNumber,
            description,
            reversalOfId: original.Id);
        reversal.BranchId = invoice.BranchId;

        await PostEntryAsync(db, reversal, cancellationToken);
    }

    private static string BuildInvoiceDescription(Invoice invoice, bool cancelled)
    {
        var label = (invoice.InvoiceType, invoice.Kind) switch
        {
            (InvoiceType.Outgoing, InvoiceKind.Return) => "Alıştan İade Faturası",
            (InvoiceType.Incoming, InvoiceKind.Return) => "Satıştan İade Faturası",
            (InvoiceType.Outgoing, _) => "Satış Faturası",
            _ => "Alış Faturası"
        };

        var suffix = cancelled ? " (İptal)" : string.Empty;
        return string.IsNullOrWhiteSpace(invoice.DocumentNumber)
            ? $"{label}{suffix}"
            : $"{label} {invoice.DocumentNumber}{suffix}";
    }

    public static async Task PostCommercialReceiptPostedAsync(
        IFinanceDbContext db,
        CommercialReceipt receipt,
        CancellationToken cancellationToken)
    {
        if (receipt.CustomerId is not { } customerId || receipt.PayableTotal <= 0m)
        {
            return;
        }

        var sourceType = SourceTypeForReceipt(receipt.ReceiptType);
        var exists = await db.CustomerLedgerEntries
            .AsNoTracking()
            .AnyAsync(e => e.SourceType == sourceType && e.SourceId == receipt.Id, cancellationToken);

        if (exists)
        {
            return;
        }

        var money = MoneyAmount.Create(receipt.PayableTotal, receipt.Currency, receipt.ExchangeRate);
        var direction = CustomerLedgerEntry.DirectionForCommercialReceipt(receipt.ReceiptType);
        var entryDate = TurkeyTime.InstantOf(receipt.ReceiptDate, receipt.IssueTime);
        var description = BuildReceiptDescription(receipt, suffix: string.Empty);

        var entry = CustomerLedgerEntry.Create(
            customerId,
            entryDate,
            direction,
            money,
            sourceType,
            receipt.Id,
            receipt.ReceiptNumber,
            description,
            isOfficial: false);
        entry.BranchId = receipt.BranchId;

        await PostEntryAsync(db, entry, cancellationToken);
    }

    public static async Task PostCommercialReceiptCancelledAsync(
        IFinanceDbContext db,
        CommercialReceipt receipt,
        CancellationToken cancellationToken)
    {
        if (receipt.CustomerId is not { } customerId)
        {
            return;
        }

        var alreadyCancelled = await db.CustomerLedgerEntries
            .AsNoTracking()
            .AnyAsync(e => e.SourceType == LedgerSourceType.ReceiptCancellation && e.SourceId == receipt.Id, cancellationToken);

        if (alreadyCancelled)
        {
            return;
        }

        var sourceType = SourceTypeForReceipt(receipt.ReceiptType);
        var original = await db.CustomerLedgerEntries
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.SourceType == sourceType && e.SourceId == receipt.Id, cancellationToken);

        if (original is null)
        {
            return;
        }

        var money = MoneyAmount.Create(original.Amount, original.Currency, original.ExchangeRate);
        var reversal = CustomerLedgerEntry.Create(
            customerId,
            receipt.CancelledAtUtc ?? DateTime.UtcNow,
            CustomerLedgerEntry.Opposite(original.Direction),
            money,
            LedgerSourceType.ReceiptCancellation,
            receipt.Id,
            receipt.ReceiptNumber,
            BuildReceiptDescription(receipt, suffix: " (İptal)"),
            reversalOfId: original.Id,
            isOfficial: false);
        reversal.BranchId = receipt.BranchId;

        await PostEntryAsync(db, reversal, cancellationToken);
    }

    /// <summary>
    /// Reclassifies converted receipt ledger balances from non-official to official when their invoice is issued,
    /// so All balance stays unchanged, ReceiptsOnly nets to zero, and OfficialOnly shows the invoice minus carried payments.
    /// </summary>
    public static async Task PostCommercialReceiptsConvertedAsync(
        IFinanceDbContext db,
        Invoice invoice,
        IReadOnlyList<CommercialReceipt> receipts,
        CancellationToken cancellationToken)
    {
        if (invoice.CustomerId is not { } invoiceCustomerId)
        {
            return;
        }

        var entryDate = TurkeyTime.InstantOf(invoice.InvoiceDate, invoice.IssueTime);
        foreach (var receipt in receipts.Where(r => r.CustomerId == invoiceCustomerId && r.PayableTotal > 0m))
        {
            var alreadyConverted = await db.CustomerLedgerEntries
                .AsNoTracking()
                .AnyAsync(
                    e => e.SourceType == LedgerSourceType.ReceiptConvertedToInvoice && e.SourceId == receipt.Id,
                    cancellationToken);

            if (alreadyConverted)
            {
                continue;
            }

            var receiptDirection = CustomerLedgerEntry.DirectionForCommercialReceipt(receipt.ReceiptType);
            var receiptMoney = MoneyAmount.Create(receipt.PayableTotal, receipt.Currency, receipt.ExchangeRate);

            // Offset the non-official receipt entry (invoice's own official entry will replace it).
            var closeReceiptEntry = CustomerLedgerEntry.Create(
                invoiceCustomerId,
                entryDate,
                CustomerLedgerEntry.Opposite(receiptDirection),
                receiptMoney,
                LedgerSourceType.ReceiptConvertedToInvoice,
                receipt.Id,
                invoice.DocumentNumber ?? receipt.ReceiptNumber,
                BuildReceiptDescription(receipt, suffix: $" (Faturaya aktarıldı: {invoice.DocumentNumber})"),
                isOfficial: false);
            closeReceiptEntry.BranchId = receipt.BranchId;
            await PostEntryAsync(db, closeReceiptEntry, cancellationToken);

            // Move settled non-official payments onto the official side so OfficialOnly matches the invoice settlement.
            var carriedPaid = receipt.PaidAmount;
            if (carriedPaid > 0m)
            {
                var paidMoney = MoneyAmount.Create(carriedPaid, receipt.Currency, receipt.ExchangeRate);
                var description = $"Fiş ödemesi faturaya devredildi ({receipt.ReceiptNumber} -> {invoice.DocumentNumber})";

                var closePaidEntry = CustomerLedgerEntry.Create(
                    invoiceCustomerId,
                    entryDate,
                    receiptDirection,
                    paidMoney,
                    LedgerSourceType.ReceiptConvertedToInvoice,
                    sourceId: null,
                    documentNumber: invoice.DocumentNumber ?? receipt.ReceiptNumber,
                    description: $"{description} [Fiş kapatma]",
                    isOfficial: false);
                closePaidEntry.BranchId = receipt.BranchId;
                await PostEntryAsync(db, closePaidEntry, cancellationToken);

                var openInvoicePaidEntry = CustomerLedgerEntry.Create(
                    invoiceCustomerId,
                    entryDate,
                    CustomerLedgerEntry.Opposite(receiptDirection),
                    paidMoney,
                    LedgerSourceType.ReceiptConvertedToInvoice,
                    sourceId: null,
                    documentNumber: invoice.DocumentNumber ?? receipt.ReceiptNumber,
                    description: $"{description} [Resmî devir]",
                    isOfficial: true);
                openInvoicePaidEntry.BranchId = invoice.BranchId;
                await PostEntryAsync(db, openInvoicePaidEntry, cancellationToken);
            }
        }
    }

    public static LedgerSourceType SourceTypeForReceipt(CommercialReceiptType type) => type switch
    {
        CommercialReceiptType.Sales => LedgerSourceType.SalesReceipt,
        CommercialReceiptType.Purchase => LedgerSourceType.PurchaseReceipt,
        CommercialReceiptType.SalesReturn => LedgerSourceType.SalesReturnReceipt,
        CommercialReceiptType.PurchaseReturn => LedgerSourceType.PurchaseReturnReceipt,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Desteklenmeyen fiş türü.")
    };

    private static string BuildReceiptDescription(CommercialReceipt receipt, string suffix)
    {
        var label = (receipt.ReceiptType, receipt.Channel) switch
        {
            (CommercialReceiptType.Sales, CommercialReceiptChannel.RetailPos) => "Perakende Satış Fişi",
            (CommercialReceiptType.SalesReturn, CommercialReceiptChannel.RetailPos) => "Perakende Satış İade Fişi",
            (CommercialReceiptType.Sales, _) => "Satış Fişi",
            (CommercialReceiptType.Purchase, _) => "Alış Fişi",
            (CommercialReceiptType.SalesReturn, _) => "Satıştan İade Fişi",
            _ => "Alıştan İade Fişi"
        };

        return string.IsNullOrWhiteSpace(receipt.ReceiptNumber)
            ? $"{label}{suffix}"
            : $"{label} {receipt.ReceiptNumber}{suffix}";
    }
}
