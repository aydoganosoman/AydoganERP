using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Inventory.Domain.Enums;

namespace Inventory.Domain.Entities;

/// <summary>A named sales or purchase price row attached to a product unit (ProductUnitId null = base unit).</summary>
public class ProductPrice : ICompanyEntity
{
    public const int MaxPriceNameLength = 100;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid ProductId { get; private set; }
    public Guid? ProductUnitId { get; private set; }
    public string UnitCode { get; private set; } = null!;
    public Guid? PriceListId { get; private set; }
    public string PriceName { get; private set; } = null!;
    public PriceDirection Direction { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public bool PriceIncludesVat { get; private set; }
    public bool IsDefault { get; private set; }
    public decimal? MinQuantity { get; private set; }
    public DateOnly? ValidFrom { get; private set; }
    public DateOnly? ValidTo { get; private set; }

    private ProductPrice() { }

    internal ProductPrice(
        Guid id,
        Guid productId,
        Guid? productUnitId,
        string unitCode,
        Guid? priceListId,
        string priceName,
        PriceDirection direction,
        decimal amount,
        string currency,
        bool priceIncludesVat,
        bool isDefault,
        decimal? minQuantity,
        DateOnly? validFrom,
        DateOnly? validTo)
    {
        Id = id;
        ProductId = productId;
        Apply(productUnitId, unitCode, priceListId, priceName, direction, amount, currency, priceIncludesVat, isDefault, minQuantity, validFrom, validTo);
    }

    internal void Apply(
        Guid? productUnitId,
        string unitCode,
        Guid? priceListId,
        string priceName,
        PriceDirection direction,
        decimal amount,
        string currency,
        bool priceIncludesVat,
        bool isDefault,
        decimal? minQuantity,
        DateOnly? validFrom,
        DateOnly? validTo)
    {
        ProductUnitId = productUnitId;
        UnitCode = unitCode;
        PriceListId = priceListId;
        PriceName = priceName;
        Direction = direction;
        Amount = Math.Round(amount, 4, MidpointRounding.AwayFromZero);
        Currency = currency;
        PriceIncludesVat = priceIncludesVat;
        IsDefault = isDefault;
        MinQuantity = minQuantity.HasValue ? Math.Round(minQuantity.Value, 4, MidpointRounding.AwayFromZero) : null;
        ValidFrom = validFrom;
        ValidTo = validTo;
    }

    public void DetachPriceList() => PriceListId = null;
}

/// <summary>Client payload for a named price row on a product unit.</summary>
public sealed record ProductPriceInput(
    Guid? Id,
    Guid? UnitId,
    string? UnitCode,
    Guid? PriceListId,
    string? PriceName,
    PriceDirection? Direction = null,
    decimal Amount = 0,
    string? Currency = null,
    bool? PriceIncludesVat = null,
    bool IsDefault = false,
    decimal? MinQuantity = null,
    DateOnly? ValidFrom = null,
    DateOnly? ValidTo = null);
