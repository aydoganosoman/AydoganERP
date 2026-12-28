using BuildingBlocks.Domain.Interfaces;

namespace Customers.Domain.Entities;

/// <summary>
/// Eventual read-model snapshot of a customer's Finance balances (TRY totals + per-currency breakdown),
/// populated via Outbox/Inbox for server-side sorting and filtering on GET /api/customers.
/// </summary>
public class CustomerBalanceSnapshot : ICompanyEntity
{
    public Guid CustomerId { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public decimal DebitTotal { get; private set; }
    public decimal CreditTotal { get; private set; }
    public decimal Balance { get; private set; }
    public string CurrencyBalancesJson { get; private set; } = "[]";
    public long Version { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private CustomerBalanceSnapshot() { }

    public static CustomerBalanceSnapshot Create(
        Guid customerId,
        decimal debitTotal,
        decimal creditTotal,
        decimal balance,
        string currencyBalancesJson,
        long version,
        DateTime updatedAtUtc) =>
        new()
        {
            CustomerId = customerId,
            DebitTotal = debitTotal,
            CreditTotal = creditTotal,
            Balance = balance,
            CurrencyBalancesJson = string.IsNullOrWhiteSpace(currencyBalancesJson) ? "[]" : currencyBalancesJson,
            Version = version,
            UpdatedAtUtc = DateTime.SpecifyKind(updatedAtUtc, DateTimeKind.Utc)
        };

    /// <summary>Returns true when applied; stale/replayed events with older versions are ignored.</summary>
    public bool Apply(
        decimal debitTotal,
        decimal creditTotal,
        decimal balance,
        string currencyBalancesJson,
        long version,
        DateTime updatedAtUtc)
    {
        if (version < Version)
        {
            return false;
        }

        DebitTotal = debitTotal;
        CreditTotal = creditTotal;
        Balance = balance;
        CurrencyBalancesJson = string.IsNullOrWhiteSpace(currencyBalancesJson) ? "[]" : currencyBalancesJson;
        Version = version;
        UpdatedAtUtc = DateTime.SpecifyKind(updatedAtUtc, DateTimeKind.Utc);
        return true;
    }
}
