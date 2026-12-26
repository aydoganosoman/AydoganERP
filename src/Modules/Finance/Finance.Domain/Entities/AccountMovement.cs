using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Domain.ValueObjects;
using Finance.Domain.Enums;

namespace Finance.Domain.Entities;

/// <summary>
/// Append-only movement row for a financial account. Transfers create one Out and one In row.
/// </summary>
public class AccountMovement : IBranchEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid AccountId { get; private set; }
    public Guid TransactionId { get; private set; }
    public DateTime MovementDate { get; private set; }
    public AccountMovementDirection Direction { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public decimal ExchangeRate { get; private set; }
    public decimal TryAmount { get; private set; }
    public decimal BalanceAfter { get; private set; }
    public Guid? ReversalOfMovementId { get; private set; }
    public string? DocumentNumber { get; private set; }
    public string? Description { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private AccountMovement() { }

    public static AccountMovement Create(
        Guid accountId,
        Guid transactionId,
        DateTime movementDate,
        AccountMovementDirection direction,
        MoneyAmount money,
        decimal balanceAfter,
        string? documentNumber = null,
        string? description = null,
        Guid? reversalOfMovementId = null)
    {
        Guard.Against(accountId == Guid.Empty, "Hesap kimliği boş olamaz.");
        Guard.Against(transactionId == Guid.Empty, "İşlem kimliği boş olamaz.");
        Guard.Against(!Enum.IsDefined(direction), "Bilinmeyen hareket yönü.");

        return new AccountMovement
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            TransactionId = transactionId,
            MovementDate = DateTime.SpecifyKind(movementDate, DateTimeKind.Utc),
            Direction = direction,
            Amount = money.Amount,
            Currency = money.Currency,
            ExchangeRate = money.ExchangeRate,
            TryAmount = money.TryAmount,
            BalanceAfter = MoneyAmount.Round2(balanceAfter),
            ReversalOfMovementId = reversalOfMovementId,
            DocumentNumber = string.IsNullOrWhiteSpace(documentNumber) ? null : documentNumber.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public static AccountMovementDirection Opposite(AccountMovementDirection direction) =>
        direction == AccountMovementDirection.In ? AccountMovementDirection.Out : AccountMovementDirection.In;

    public decimal SignedAmount => Direction == AccountMovementDirection.In ? Amount : -Amount;
}
