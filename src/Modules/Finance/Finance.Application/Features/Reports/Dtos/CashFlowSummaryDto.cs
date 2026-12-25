using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Reports.Dtos;

public sealed record CashAccountBalanceDto(
    Guid Id,
    string Name,
    FinancialAccountType AccountType,
    string Currency,
    decimal CurrentBalance);

public sealed record CurrencyAccountTotalDto(
    string Currency,
    int AccountCount,
    decimal TotalBalance);

public sealed record CurrencyCashFlowDto(
    string Currency,
    decimal Collections,
    decimal Payments,
    decimal Income,
    decimal Expense,
    decimal NetFlow);

public sealed record CashFlowSummaryDto(
    DateOnly From,
    DateOnly To,
    DateOnly AsOf,
    decimal TotalCollectionsTry,
    decimal TotalPaymentsTry,
    decimal TotalIncomeTry,
    decimal TotalExpenseTry,
    decimal TotalInflowsTry,
    decimal TotalOutflowsTry,
    decimal NetCashFlowTry,
    decimal TotalReceivablesTry,
    decimal TotalPayablesTry,
    decimal OverdueReceivablesTry,
    decimal OverduePayablesTry,
    IReadOnlyList<CurrencyAccountTotalDto> AccountBalancesByCurrency,
    IReadOnlyList<CashAccountBalanceDto> Accounts,
    IReadOnlyList<CurrencyCashFlowDto> PeriodByCurrency);
