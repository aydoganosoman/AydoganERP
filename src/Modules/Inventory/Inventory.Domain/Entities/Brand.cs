using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace Inventory.Domain.Entities;

/// <summary>Company-scoped brand catalog card shared by all users and referenced from products.</summary>
public class Brand : ICompanyEntity
{
    public const int MaxNameLength = 100;
    public const int MaxCodeLength = 50;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; private set; } = null!;
    public string? Code { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private Brand() { }

    public static Brand Create(string name, string? code = null, bool isActive = true)
    {
        var now = DateTime.UtcNow;
        var brand = new Brand
        {
            Id = Guid.NewGuid(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        brand.Apply(name, code, isActive);
        return brand;
    }

    public void Update(string name, string? code = null, bool isActive = true)
    {
        Apply(name, code, isActive);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public static string? NormalizeCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var normalized = code.Trim().ToUpperInvariant();
        Guard.Against(normalized.Length > MaxCodeLength, $"Marka kodu en fazla {MaxCodeLength} karakter olabilir.");
        return normalized;
    }

    private void Apply(string name, string? code, bool isActive)
    {
        Guard.Against(string.IsNullOrWhiteSpace(name), "Marka adı boş olamaz.");
        var trimmedName = name.Trim();
        Guard.Against(trimmedName.Length > MaxNameLength, $"Marka adı en fazla {MaxNameLength} karakter olabilir.");

        Name = trimmedName;
        Code = NormalizeCode(code);
        IsActive = isActive;
    }
}
