using System.Text.RegularExpressions;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Inventory.Domain.Enums;

namespace Inventory.Domain.Entities;

/// <summary>Optional hierarchical bin/rack location inside a warehouse (Zone -> Aisle -> Rack -> Bin).</summary>
public partial class WarehouseLocation : IBranchEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid WarehouseId { get; private set; }
    public Guid? ParentLocationId { get; private set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public LocationType Type { get; private set; }
    public string? Barcode { get; private set; }
    public bool IsPickable { get; private set; } = true;
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private WarehouseLocation() { }

    public static WarehouseLocation Create(
        Guid id,
        Guid warehouseId,
        string code,
        string name,
        LocationType type = LocationType.Standard,
        Guid? parentLocationId = null,
        string? barcode = null,
        bool isPickable = true)
    {
        Guard.Against(warehouseId == Guid.Empty, "Depo seçimi zorunludur.");
        Guard.Against(parentLocationId.HasValue && parentLocationId.Value == id, "Lokasyon kendisinin üst lokasyonu olamaz.");

        var normalizedCode = NormalizeCode(code);
        var now = DateTime.UtcNow;
        var location = new WarehouseLocation
        {
            Id = id,
            WarehouseId = warehouseId,
            Code = normalizedCode,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        location.Apply(name, type, parentLocationId, barcode, isPickable);
        return location;
    }

    public static string NormalizeCode(string code)
    {
        Guard.Against(string.IsNullOrWhiteSpace(code), "Lokasyon kodu boş olamaz.");
        var normalized = code.Trim().ToUpperInvariant();
        Guard.Against(!CodePattern().IsMatch(normalized),
            "Lokasyon kodu 1-30 karakter olmalı ve yalnızca harf, rakam, '-', '_', '.' veya '/' içerebilir.");
        return normalized;
    }

    public void Update(string name, LocationType type, Guid? parentLocationId, string? barcode, bool isPickable)
    {
        Guard.Against(parentLocationId.HasValue && parentLocationId.Value == Id, "Lokasyon kendisinin üst lokasyonu olamaz.");
        Apply(name, type, parentLocationId, barcode, isPickable);
        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    private void Apply(string name, LocationType type, Guid? parentLocationId, string? barcode, bool isPickable)
    {
        Guard.Against(string.IsNullOrWhiteSpace(name), "Lokasyon adı boş olamaz.");
        Guard.Against(name.Trim().Length > 150, "Lokasyon adı en fazla 150 karakter olabilir.");
        Guard.Against(!Enum.IsDefined(type), "Lokasyon türü geçersiz.");
        var cleanBarcode = string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim().ToUpperInvariant();
        Guard.Against(cleanBarcode is { Length: > 64 }, "Lokasyon barkodu en fazla 64 karakter olabilir.");

        Name = name.Trim();
        Type = type;
        ParentLocationId = parentLocationId;
        Barcode = cleanBarcode;
        IsPickable = isPickable;
    }

    [GeneratedRegex("^[A-Z0-9\\-_./]{1,30}$")]
    private static partial Regex CodePattern();
}
