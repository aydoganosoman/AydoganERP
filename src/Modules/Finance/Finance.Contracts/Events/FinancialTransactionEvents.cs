namespace Finance.Contracts.Events;

public record FinancialTransactionPostedIntegrationEvent(
    Guid TenantId,
    Guid CompanyId,
    Guid TransactionId,
    short TransactionType,
    Guid AccountId,
    Guid? CounterAccountId,
    Guid? CustomerId,
    decimal Amount,
    string Currency,
    decimal TryAmount,
    DateTime TransactionDate);

public record FinancialTransactionReversedIntegrationEvent(
    Guid TenantId,
    Guid CompanyId,
    Guid OriginalTransactionId,
    Guid ReversalTransactionId,
    DateTime ReversedAtUtc);
