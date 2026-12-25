using System;
using BuildingBlocks.Domain.Common;

namespace TenantManagement.Domain.Entities;

public enum BillingPaymentStatus
{
    Pending = 0,
    Paid = 1,
    Overdue = 2,
    Waived = 3
}

public enum BillingPaymentMethod
{
    BankTransfer = 0,
    CreditCard = 1,
    Cash = 2,
    CompOrDemo = 3
}

/// <summary>Commercial subscription payment / invoice record for a tenant customer.</summary>
public class TenantBillingRecord
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public DateTime PeriodStart { get; private set; }
    public DateTime PeriodEnd { get; private set; }
    public decimal Amount { get; private set; }
    public decimal VatRate { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public BillingPaymentStatus PaymentStatus { get; private set; }
    public BillingPaymentMethod PaymentMethod { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public string? InvoiceNumber { get; private set; }
    public string? Ettn { get; private set; }
    public string? Notes { get; private set; }
    public Guid? CreatedByUserId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private TenantBillingRecord() { }

    public TenantBillingRecord(
        Guid tenantId,
        DateTime periodStart,
        DateTime periodEnd,
        decimal amount,
        decimal vatRate,
        string currency,
        BillingPaymentStatus paymentStatus,
        BillingPaymentMethod paymentMethod,
        DateTime? paidAt,
        string? invoiceNumber,
        string? ettn,
        string? notes,
        Guid? createdByUserId)
    {
        if (periodEnd < periodStart)
            throw new ArgumentException("Dönem bitiş tarihi başlangıç tarihinden önce olamaz.", nameof(periodEnd));
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Tutar negatif olamaz.");
        if (vatRate < 0 || vatRate > 100)
            throw new ArgumentOutOfRangeException(nameof(vatRate), "KDV oranı 0 ile 100 arasında olmalıdır.");

        Id = Guid.CreateVersion7();
        TenantId = tenantId;
        PeriodStart = DateTime.SpecifyKind(periodStart.ToUniversalTime(), DateTimeKind.Utc);
        PeriodEnd = DateTime.SpecifyKind(periodEnd.ToUniversalTime(), DateTimeKind.Utc);
        Amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        VatRate = Math.Round(vatRate, 2, MidpointRounding.AwayFromZero);
        TotalAmount = Math.Round(Amount * (1 + VatRate / 100m), 2, MidpointRounding.AwayFromZero);
        Currency = CurrencyCodes.Normalize(currency);
        PaymentStatus = paymentStatus;
        PaymentMethod = paymentMethod;
        PaidAt = paymentStatus == BillingPaymentStatus.Paid
            ? (paidAt.HasValue ? DateTime.SpecifyKind(paidAt.Value.ToUniversalTime(), DateTimeKind.Utc) : DateTime.UtcNow)
            : null;
        InvoiceNumber = TrimOrNull(invoiceNumber);
        Ettn = TrimOrNull(ettn);
        Notes = TrimOrNull(notes);
        CreatedByUserId = createdByUserId;
        CreatedAt = DateTime.UtcNow;
    }

    public void UpdatePayment(
        BillingPaymentStatus status,
        DateTime? paidAt,
        string? invoiceNumber,
        string? ettn,
        string? notes)
    {
        PaymentStatus = status;
        PaidAt = status == BillingPaymentStatus.Paid
            ? (paidAt.HasValue ? DateTime.SpecifyKind(paidAt.Value.ToUniversalTime(), DateTimeKind.Utc) : PaidAt ?? DateTime.UtcNow)
            : null;
        if (invoiceNumber is not null) InvoiceNumber = TrimOrNull(invoiceNumber);
        if (ettn is not null) Ettn = TrimOrNull(ettn);
        if (notes is not null) Notes = TrimOrNull(notes);
    }

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
