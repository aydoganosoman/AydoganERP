namespace Customers.Application.Features.Customers.Dtos;

public sealed record CustomerCurrencyBalanceDto(
    string Currency,
    decimal DebitTotal,
    decimal CreditTotal,
    decimal Balance);
