using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Allocations.Common;

/// <summary>
/// Allocates and releases collection/payment transactions against issued invoices, keeping invoice PaidAmount
/// and PaymentStatus consistent inside the caller's DB transaction.
/// </summary>
public static class PaymentAllocationService
{
    public static async Task<IReadOnlyList<PaymentAllocation>> AllocateAsync(
        IFinanceDbContext db,
        FinancialTransaction tx,
        IReadOnlyList<AllocationItem> items,
        CancellationToken ct)
    {
        Guard.Against(
            tx.TransactionType is not (FinancialTransactionType.Collection or FinancialTransactionType.Payment),
            "Yalnızca tahsilat veya ödeme hareketleri faturaya kapatılabilir.");
        Guard.Against(tx.IsReversed, "Ters kayıt ile iptal edilmiş hareket faturaya kapatılamaz.");
        Guard.Against(items.Count == 0, "En az bir fatura kapama satırı girilmelidir.");

        var duplicateInvoiceId = items
            .GroupBy(i => i.InvoiceId)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .FirstOrDefault();
        Guard.Against(duplicateInvoiceId != Guid.Empty, "Aynı fatura tek kapama isteğinde birden fazla kez yer alamaz.");

        var normalizedItems = items
            .Select(i => new AllocationItem(i.InvoiceId, MoneyAmount.Round2(i.Amount)))
            .ToList();
        Guard.Against(normalizedItems.Any(i => i.Amount <= 0m), "Kapama tutarı pozitif olmalıdır.");

        var alreadyAllocated = await db.PaymentAllocations
            .AsNoTracking()
            .Where(a => a.TransactionId == tx.Id)
            .SumAsync(a => a.AllocatedAmount, ct);

        var requestedTotal = MoneyAmount.Round2(normalizedItems.Sum(i => i.Amount));
        var unallocated = MoneyAmount.Round2(tx.Amount - alreadyAllocated);
        Guard.Against(
            requestedTotal > unallocated,
            $"Toplam kapama tutarı ({requestedTotal}) hareketin kapatılmamış bakiyesini ({unallocated}) aşamaz.");

        var invoiceIds = normalizedItems.Select(i => i.InvoiceId).ToList();
        var invoices = await db.Invoices
            .Where(i => invoiceIds.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id, ct);

        var expectedInvoiceType = tx.TransactionType == FinancialTransactionType.Collection
            ? InvoiceType.Outgoing
            : InvoiceType.Incoming;

        var created = new List<PaymentAllocation>(normalizedItems.Count);
        foreach (var item in normalizedItems)
        {
            if (!invoices.TryGetValue(item.InvoiceId, out var invoice))
            {
                throw new NotFoundException(nameof(Invoice), item.InvoiceId);
            }

            Guard.Against(
                invoice.InvoiceType != expectedInvoiceType,
                tx.TransactionType == FinancialTransactionType.Collection
                    ? "Tahsilat yalnızca satış (giden) faturasına kapatılabilir."
                    : "Ödeme yalnızca alış (gelen) faturasına kapatılabilir.");

            Guard.Against(
                invoice.CustomerId != tx.CustomerId,
                $"'{invoice.DocumentNumber ?? invoice.Id.ToString()}' faturası bu hareketin carisine ait değildir.");

            Guard.Against(
                !string.Equals(invoice.Currency, tx.Currency, StringComparison.OrdinalIgnoreCase),
                $"'{invoice.DocumentNumber ?? invoice.Id.ToString()}' faturası {invoice.Currency} para birimindedir; {tx.Currency} hareket ile kapatılamaz.");

            invoice.ApplyPaymentAllocation(item.Amount);

            var allocation = PaymentAllocation.Create(invoice.Id, tx.Id, item.Amount, tx.Currency);
            db.PaymentAllocations.Add(allocation);
            created.Add(allocation);
        }

        return created;
    }

    public static async Task RemoveAllocationAsync(
        IFinanceDbContext db,
        Guid allocationId,
        CancellationToken ct)
    {
        var allocation = await db.PaymentAllocations
            .FirstOrDefaultAsync(a => a.Id == allocationId, ct)
            ?? throw new NotFoundException(nameof(PaymentAllocation), allocationId);

        var invoice = await db.Invoices
            .FirstOrDefaultAsync(i => i.Id == allocation.InvoiceId, ct)
            ?? throw new NotFoundException(nameof(Invoice), allocation.InvoiceId);

        invoice.ReleasePaymentAllocation(allocation.AllocatedAmount);
        db.PaymentAllocations.Remove(allocation);
    }

    public static async Task ReleaseByTransactionAsync(
        IFinanceDbContext db,
        Guid transactionId,
        CancellationToken ct)
    {
        var allocations = await db.PaymentAllocations
            .Where(a => a.TransactionId == transactionId)
            .ToListAsync(ct);

        if (allocations.Count == 0)
        {
            return;
        }

        var invoiceIds = allocations.Select(a => a.InvoiceId).Distinct().ToList();
        var invoices = await db.Invoices
            .Where(i => invoiceIds.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id, ct);

        foreach (var allocation in allocations)
        {
            if (invoices.TryGetValue(allocation.InvoiceId, out var invoice))
            {
                invoice.ReleasePaymentAllocation(allocation.AllocatedAmount);
            }
        }

        db.PaymentAllocations.RemoveRange(allocations);
    }

    public static async Task ReleaseByInvoiceAsync(
        IFinanceDbContext db,
        Guid invoiceId,
        CancellationToken ct)
    {
        var allocations = await db.PaymentAllocations
            .Where(a => a.InvoiceId == invoiceId)
            .ToListAsync(ct);

        if (allocations.Count == 0)
        {
            return;
        }

        var invoice = await db.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId, ct);
        if (invoice is not null)
        {
            foreach (var allocation in allocations)
            {
                invoice.ReleasePaymentAllocation(allocation.AllocatedAmount);
            }
        }

        db.PaymentAllocations.RemoveRange(allocations);
    }
}
