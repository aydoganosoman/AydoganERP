using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Domain.ValueObjects;

namespace Finance.Domain.Entities;

/// <summary>
/// Links a posted collection or payment transaction to an issued invoice, recording how much of that invoice
/// the transaction settles.
/// </summary>
public class PaymentAllocation : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid InvoiceId { get; private set; }
    public Guid TransactionId { get; private set; }
    public decimal AllocatedAmount { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public DateTime AllocatedAtUtc { get; private set; }

    private PaymentAllocation() { }

    public static PaymentAllocation Create(
        Guid invoiceId,
        Guid transactionId,
        decimal allocatedAmount,
        string currency,
        DateTime? allocatedAtUtc = null)
    {
        Guard.Against(invoiceId == Guid.Empty, "Fatura kimliği boş olamaz.");
        Guard.Against(transactionId == Guid.Empty, "Finans hareket kimliği boş olamaz.");

        var rounded = MoneyAmount.Round2(allocatedAmount);
        Guard.Against(rounded <= 0m, "Kapama tutarı pozitif olmalıdır.");

        var normalizedCurrency = CurrencyCodes.Normalize(currency);

        return new PaymentAllocation
        {
            Id = Guid.NewGuid(),
            InvoiceId = invoiceId,
            TransactionId = transactionId,
            AllocatedAmount = rounded,
            Currency = normalizedCurrency,
            AllocatedAtUtc = allocatedAtUtc.HasValue
                ? DateTime.SpecifyKind(allocatedAtUtc.Value, DateTimeKind.Utc)
                : DateTime.UtcNow
        };
    }
}
