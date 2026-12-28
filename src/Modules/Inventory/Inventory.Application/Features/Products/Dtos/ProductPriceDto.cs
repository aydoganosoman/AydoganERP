using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.Products.Dtos;

/// <summary>A named sales or purchase price row bound to a product's base unit or an additional unit.</summary>
public sealed record ProductPriceDto(
    Guid Id,
    Guid? UnitId,
    string UnitCode,
    Guid? PriceListId,
    string PriceName,
    PriceDirection Direction,
    decimal Amount,
    string Currency,
    bool PriceIncludesVat,
    bool IsDefault,
    decimal? MinQuantity,
    DateOnly? ValidFrom,
    DateOnly? ValidTo)
{
    public static ProductPriceDto From(ProductPrice p) =>
        new(
            p.Id,
            p.ProductUnitId,
            p.UnitCode,
            p.PriceListId,
            p.PriceName,
            p.Direction,
            p.Amount,
            p.Currency,
            p.PriceIncludesVat,
            p.IsDefault,
            p.MinQuantity,
            p.ValidFrom,
            p.ValidTo);
}
