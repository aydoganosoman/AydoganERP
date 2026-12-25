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
        var balance = await db.CustomerBalances
            .FirstOrDefaultAsync(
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
}
