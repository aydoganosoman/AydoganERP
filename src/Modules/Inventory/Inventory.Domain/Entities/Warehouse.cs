using System.Text.RegularExpressions;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Inventory.Domain.Enums;

namespace Inventory.Domain.Entities;

/// <summary>The editable fields of a warehouse card; the code is fixed at creation.</summary>
public sealed record WarehouseData(
    string Name,
    WarehouseType Type = WarehouseType.Standard,
    string? Description = null,
    string? City = null,
    string? District = null,
    string? AddressLine = null,
    string? PostalCode = null,
    string? ManagerName = null,
    string? Phone = null,
    bool UseLocations = false,
    bool? AllowNegativeStock = null,
    Guid? CityId = null,
    Guid? DistrictId = null,
    decimal? Latitude = null,
    decimal? Longitude = null);

public partial class Warehouse : IBranchEntity
{
    public const string DefaultCode = "MERKEZ";
    public const string DefaultName = "Ana Depo";

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public WarehouseType Type { get; private set; }
    public string? Description { get; private set; }
    public string? City { get; private set; }
    public string? District { get; private set; }
    public Guid? CityId { get; private set; }
    public Guid? DistrictId { get; private set; }
    public decimal? Latitude { get; private set; }
    public decimal? Longitude { get; private set; }
    public string? AddressLine { get; private set; }
    public string? PostalCode { get; private set; }
    public string? ManagerName { get; private set; }
    public string? Phone { get; private set; }
    public bool IsDefault { get; private set; }
    public bool UseLocations { get; private set; }
    /// <summary>Optional per-warehouse override for negative stock handling; null falls back to company settings.</summary>
    public bool? AllowNegativeStock { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Warehouse() { }

    public static Warehouse Create(Guid id, string code, WarehouseData data, bool isDefault = false)
    {
        var normalizedCode = NormalizeCode(code);
        var now = DateTime.UtcNow;
        var warehouse = new Warehouse
        {
            Id = id,
            Code = normalizedCode,
            IsDefault = isDefault,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        warehouse.Apply(data);
        return warehouse;
    }

    public static Warehouse CreateDefault(Guid id) =>
        Create(id, DefaultCode, new WarehouseData(DefaultName), isDefault: true);

    public static string NormalizeCode(string code)
    {
        Guard.Against(string.IsNullOrWhiteSpace(code), "Depo kodu boş olamaz.");
        var normalized = code.Trim().ToUpperInvariant();
        Guard.Against(!CodePattern().IsMatch(normalized), "Depo kodu 1-20 karakter olmalı ve yalnızca harf, rakam, '-' veya '_' içerebilir.");
        return normalized;
    }

    public void Update(WarehouseData data)
    {
        Apply(data);
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetDefault(bool isDefault)
    {
        Guard.Against(isDefault && !IsActive, "Pasif depo varsayılan yapılamaz.");
        IsDefault = isDefault;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        Guard.Against(IsDefault, "Varsayılan depo pasife alınamaz; önce başka bir depoyu varsayılan yapın.");
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    private void Apply(WarehouseData data)
    {
        Guard.Against(string.IsNullOrWhiteSpace(data.Name), "Depo adı boş olamaz.");
        Guard.Against(data.Name.Trim().Length > 150, "Depo adı en fazla 150 karakter olabilir.");
        Guard.Against(!Enum.IsDefined(data.Type), "Depo türü geçersiz.");
        Guard.Against(data.Latitude.HasValue != data.Longitude.HasValue, "Enlem ve boylam birlikte girilmelidir.");
        Guard.Against(data.Latitude is < -90m or > 90m, "Enlem -90 ile 90 arasında olmalıdır.");
        Guard.Against(data.Longitude is < -180m or > 180m, "Boylam -180 ile 180 arasında olmalıdır.");

        Name = data.Name.Trim();
        Type = data.Type;
        Description = Clean(data.Description);
        City = Clean(data.City);
        District = Clean(data.District);
        CityId = data.CityId;
        DistrictId = data.DistrictId;
        Latitude = data.Latitude.HasValue ? Math.Round(data.Latitude.Value, 6, MidpointRounding.AwayFromZero) : null;
        Longitude = data.Longitude.HasValue ? Math.Round(data.Longitude.Value, 6, MidpointRounding.AwayFromZero) : null;
        AddressLine = Clean(data.AddressLine);
        PostalCode = Clean(data.PostalCode);
        ManagerName = Clean(data.ManagerName);
        Phone = Clean(data.Phone);
        UseLocations = data.UseLocations;
        AllowNegativeStock = data.AllowNegativeStock;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    [GeneratedRegex("^[A-Z0-9\\-_]{1,20}$")]
    private static partial Regex CodePattern();
}
