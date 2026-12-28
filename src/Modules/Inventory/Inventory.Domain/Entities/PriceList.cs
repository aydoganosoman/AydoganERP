using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Inventory.Domain.Enums;

namespace Inventory.Domain.Entities;

/// <summary>Company-scoped named price list definition (e.g. Perakende, Toptan, Bayi).</summary>
public class PriceList : ICompanyEntity
{
    public const int MaxCodeLength = 30;
    public const int MaxNameLength = 100;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public PriceDirection Direction { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public bool PriceIncludesVat { get; private set; }
    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; } = true;
    public int SortOrder { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private PriceList() { }

    public static PriceList Create(
        string code,
        string name,
        PriceDirection direction = PriceDirection.Sales,
        string currency = CurrencyCodes.Default,
        bool priceIncludesVat = false,
        bool isDefault = false,
        bool isActive = true,
        int sortOrder = 0)
    {
        var now = DateTime.UtcNow;
        var list = new PriceList
        {
            Id = Guid.NewGuid(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        list.Apply(code, name, direction, currency, priceIncludesVat, isDefault, isActive, sortOrder);
        return list;
    }

    public void Update(
        string code,
        string name,
        PriceDirection direction,
        string currency,
        bool priceIncludesVat,
        bool isDefault,
        bool isActive,
        int sortOrder)
    {
        Apply(code, name, direction, currency, priceIncludesVat, isDefault, isActive, sortOrder);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void SetDefault(bool isDefault)
    {
        Guard.Against(isDefault && !IsActive, "Pasif fiyat listesi varsayılan yapılamaz.");
        IsDefault = isDefault;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public static string NormalizeCode(string code)
    {
        Guard.Against(string.IsNullOrWhiteSpace(code), "Fiyat listesi kodu boş olamaz.");
        var normalized = code.Trim().ToUpperInvariant();
        Guard.Against(normalized.Length > MaxCodeLength, $"Fiyat listesi kodu en fazla {MaxCodeLength} karakter olabilir.");
        return normalized;
    }

    private void Apply(
        string code,
        string name,
        PriceDirection direction,
        string currency,
        bool priceIncludesVat,
        bool isDefault,
        bool isActive,
        int sortOrder)
    {
        Guard.Against(string.IsNullOrWhiteSpace(name), "Fiyat listesi adı boş olamaz.");
        var trimmedName = name.Trim();
        Guard.Against(trimmedName.Length > MaxNameLength, $"Fiyat listesi adı en fazla {MaxNameLength} karakter olabilir.");
        Guard.Against(!Enum.IsDefined(direction), "Fiyat yönü geçersiz.");
        Guard.Against(isDefault && !isActive, "Pasif fiyat listesi varsayılan yapılamaz.");

        Code = NormalizeCode(code);
        Name = trimmedName;
        Direction = direction;
        Currency = CurrencyCodes.Normalize(currency);
        PriceIncludesVat = priceIncludesVat;
        IsDefault = isDefault;
        IsActive = isActive;
        SortOrder = sortOrder;
    }
}
