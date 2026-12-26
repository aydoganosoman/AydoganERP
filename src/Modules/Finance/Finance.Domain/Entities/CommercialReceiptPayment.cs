using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Domain.Enums;
using Finance.Domain.ValueObjects;

namespace Finance.Domain.Entities;

/// <summary>Links a financial settlement transaction (cash, POS card, meal card, transfer) to a commercial receipt.</summary>
public class CommercialReceiptPayment : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid ReceiptId { get; private set; }
    public Guid TransactionId { get; private set; }
    public Guid AccountId { get; private set; }
    public PaymentChannel PaymentChannel { get; private set; }
    /// <summary>Net settled amount applied to the receipt.</summary>
    public decimal Amount { get; private set; }
    /// <summary>Optional cash amount handed over by the customer (Cash channel only).</summary>
    public decimal? TenderedAmount { get; private set; }
    /// <summary>Cash change returned to the customer (TenderedAmount - Amount).</summary>
    public decimal ChangeAmount { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public decimal ExchangeRate { get; private set; }
    public DateTime PaidAtUtc { get; private set; }

    // Optional POS / ÖKC traceability fields.
    public string? AcquirerId { get; private set; }
    public int? InstallmentCount { get; private set; }
    public string? ApprovalCode { get; private set; }
    public string? ExternalReference { get; private set; }

    private CommercialReceiptPayment() { }

    public static CommercialReceiptPayment Create(
        Guid receiptId,
        Guid transactionId,
        Guid accountId,
        PaymentChannel paymentChannel,
        MoneyAmount money,
        DateTime paidAtUtc,
        decimal? tenderedAmount = null,
        PosMetadata? pos = null)
    {
        Guard.Against(receiptId == Guid.Empty, "Fiş kimliği boş olamaz.");
        Guard.Against(transactionId == Guid.Empty, "Finans hareket kimliği boş olamaz.");
        Guard.Against(accountId == Guid.Empty, "Hesap kimliği boş olamaz.");
        Guard.Against(!Enum.IsDefined(paymentChannel), "Bilinmeyen ödeme kanalı.");

        decimal? normalizedTendered = null;
        var change = 0m;
        if (tenderedAmount.HasValue)
        {
            Guard.Against(paymentChannel != PaymentChannel.Cash, "Verilen tutar / para üstü yalnızca nakit ödemelerde girilebilir.");
            normalizedTendered = MoneyAmount.Round2(tenderedAmount.Value);
            Guard.Against(normalizedTendered < money.Amount, "Verilen nakit tutarı ödeme tutarından küçük olamaz.");
            change = MoneyAmount.Round2(normalizedTendered.Value - money.Amount);
        }

        return new CommercialReceiptPayment
        {
            Id = Guid.NewGuid(),
            ReceiptId = receiptId,
            TransactionId = transactionId,
            AccountId = accountId,
            PaymentChannel = paymentChannel,
            Amount = money.Amount,
            TenderedAmount = normalizedTendered,
            ChangeAmount = change,
            Currency = money.Currency,
            ExchangeRate = money.ExchangeRate,
            PaidAtUtc = DateTime.SpecifyKind(paidAtUtc, DateTimeKind.Utc),
            AcquirerId = Clean(pos?.AcquirerId),
            InstallmentCount = pos?.InstallmentCount,
            ApprovalCode = Clean(pos?.ApprovalCode),
            ExternalReference = Clean(pos?.ExternalReference)
        };
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
