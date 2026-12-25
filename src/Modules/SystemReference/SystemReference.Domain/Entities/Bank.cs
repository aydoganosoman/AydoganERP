using SystemReference.Domain.Enums;

namespace SystemReference.Domain.Entities;

/// <summary>
/// Turkish bank (TCMB EFT / BKM Acquirer ID) or meal card / payment institution reference entry.
/// </summary>
public class Bank
{
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? AcquirerId { get; private set; }
    public string? CardNetwork { get; private set; }
    public BankKind Kind { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Bank() { }

    public Bank(
        string code,
        string name,
        string? acquirerId,
        string? cardNetwork,
        BankKind kind,
        int sortOrder,
        bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Bank code cannot be empty.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Bank name cannot be empty.", nameof(name));

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        AcquirerId = string.IsNullOrWhiteSpace(acquirerId) ? null : acquirerId.Trim().ToUpperInvariant();
        CardNetwork = string.IsNullOrWhiteSpace(cardNetwork) ? null : cardNetwork.Trim();
        Kind = kind;
        SortOrder = sortOrder;
        IsActive = isActive;
    }
}
