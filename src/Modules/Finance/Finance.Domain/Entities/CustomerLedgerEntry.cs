using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Domain.ValueObjects;
using Finance.Domain.Enums;

namespace Finance.Domain.Entities;

/// <summary>
/// Append-only customer ledger entry. Posted rows are never mutated or deleted; cancellations append a reversal entry.
/// </summary>
public class CustomerLedgerEntry : IBranchEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid CustomerId { get; private set; }
    public DateTime EntryDate { get; private set; }
    public LedgerDirection Direction { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public decimal ExchangeRate { get; private set; }
    public decimal TryAmount { get; private set; }
    public LedgerSourceType SourceType { get; private set; }
    public Guid? SourceId { get; private set; }
    public Guid? ReversalOfId { get; private set; }
    public string? DocumentNumber { get; private set; }
    public string? Description { get; private set; }
    /// <summary>True for official invoices and financial entries; false for non-official commercial/retail receipt entries.</summary>
    public bool IsOfficial { get; private set; } = true;
    public DateTime CreatedAtUtc { get; private set; }

    private CustomerLedgerEntry() { }

    public static CustomerLedgerEntry Create(
        Guid customerId,
        DateTime entryDate,
        LedgerDirection direction,
        MoneyAmount money,
        LedgerSourceType sourceType,
        Guid? sourceId = null,
        string? documentNumber = null,
        string? description = null,
        Guid? reversalOfId = null,
        bool isOfficial = true)
    {
        Guard.Against(customerId == Guid.Empty, "Cari kimliği boş olamaz.");
        Guard.Against(!Enum.IsDefined(direction), "Bilinmeyen hareket yönü.");
        Guard.Against(!Enum.IsDefined(sourceType), "Bilinmeyen kaynak türü.");

        return new CustomerLedgerEntry
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            EntryDate = DateTime.SpecifyKind(entryDate, DateTimeKind.Utc),
            Direction = direction,
            Amount = money.Amount,
            Currency = money.Currency,
            ExchangeRate = money.ExchangeRate,
            TryAmount = money.TryAmount,
            SourceType = sourceType,
            SourceId = sourceId,
            ReversalOfId = reversalOfId,
            DocumentNumber = string.IsNullOrWhiteSpace(documentNumber) ? null : documentNumber.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            IsOfficial = isOfficial,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    /// <summary>Outgoing invoices (sales, purchase returns) debit the customer; incoming invoices (purchases, sales returns) credit it.</summary>
    public static LedgerDirection DirectionForInvoice(InvoiceType invoiceType) =>
        invoiceType == InvoiceType.Outgoing ? LedgerDirection.Debit : LedgerDirection.Credit;

    /// <summary>Sales and purchase return receipts debit the customer; purchase and sales return receipts credit it.</summary>
    public static LedgerDirection DirectionForCommercialReceipt(CommercialReceiptType type) =>
        type is CommercialReceiptType.Sales or CommercialReceiptType.PurchaseReturn
            ? LedgerDirection.Debit
            : LedgerDirection.Credit;

    public static LedgerDirection Opposite(LedgerDirection direction) =>
        direction == LedgerDirection.Debit ? LedgerDirection.Credit : LedgerDirection.Debit;

    public decimal SignedAmount => Direction == LedgerDirection.Debit ? Amount : -Amount;
}
