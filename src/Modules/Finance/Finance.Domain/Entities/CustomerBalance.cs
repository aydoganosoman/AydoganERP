using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Domain.ValueObjects;
using Finance.Domain.Enums;

namespace Finance.Domain.Entities;

/// <summary>
/// Materialized per-currency balance for a customer. Updated atomically inside the same DB transaction as ledger entries.
/// Positive Balance means the customer owes us (debit &gt; credit).
/// </summary>
public class CustomerBalance : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid CustomerId { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public decimal DebitTotal { get; private set; }
    public decimal CreditTotal { get; private set; }
    public decimal Balance { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private CustomerBalance() { }

    public static CustomerBalance Create(Guid customerId, string currency, DateTime nowUtc) =>
        new()
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            Currency = CurrencyCodes.Normalize(currency),
            DebitTotal = 0m,
            CreditTotal = 0m,
            Balance = 0m,
            UpdatedAtUtc = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc)
        };

    public void Apply(LedgerDirection direction, decimal amount, DateTime nowUtc)
    {
        var rounded = MoneyAmount.Round2(amount);
        if (direction == LedgerDirection.Debit)
        {
            DebitTotal = MoneyAmount.Round2(DebitTotal + rounded);
        }
        else
        {
            CreditTotal = MoneyAmount.Round2(CreditTotal + rounded);
        }

        Balance = MoneyAmount.Round2(DebitTotal - CreditTotal);
        UpdatedAtUtc = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);
    }
}
