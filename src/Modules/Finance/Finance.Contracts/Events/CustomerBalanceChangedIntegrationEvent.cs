namespace Finance.Contracts.Events;

public sealed record CustomerCurrencyBalanceItem(
    string Currency,
    decimal DebitTotal,
    decimal CreditTotal,
    decimal Balance);

public sealed record CustomerBalanceChangedIntegrationEvent(
    Guid TenantId,
    Guid CompanyId,
    Guid CustomerId,
    decimal DebitTotal,
    decimal CreditTotal,
    decimal Balance,
    IReadOnlyList<CustomerCurrencyBalanceItem> CurrencyBalances,
    long Version,
    DateTime UpdatedAtUtc);
