using Finance.Domain.Entities;

namespace Finance.Application.Features.CustomerLedger.Dtos;

public sealed record CustomerBalanceDto(
    Guid CustomerId,
    string Currency,
    decimal DebitTotal,
    decimal CreditTotal,
    decimal Balance,
    DateTime UpdatedAtUtc)
{
    public static CustomerBalanceDto From(CustomerBalance b) =>
        new(b.CustomerId, b.Currency, b.DebitTotal, b.CreditTotal, b.Balance, b.UpdatedAtUtc);
}
