using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Products.Common;
using Inventory.Application.Features.Products.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.Products.Commands.CreateProduct;

public record CreateProductCommand(
    string Name,
    string? Sku = null,
    decimal StockQuantity = 0,
    string? UnitCode = Product.DefaultUnitCode,
    decimal PurchasePrice = 0,
    decimal SalesPrice = 0,
    string Currency = CurrencyCodes.Default,
    bool PriceIncludesVat = false,
    decimal PurchaseVatRate = Product.DefaultVatRate,
    decimal SalesVatRate = Product.DefaultVatRate,
    string? VatExemptionCode = null,
    string? WithholdingCode = null,
    string? Name2 = null,
    string? Description = null,
    string? Barcode = null,
    string? Brand = null,
    string? Gtip = null,
    ProductType ProductType = ProductType.Goods,
    Guid? CategoryId = null,
    bool TrackSerial = false,
    bool TrackLot = false,
    IReadOnlyList<ProductUnitInput>? Units = null,
    IReadOnlyList<ProductBarcodeInput>? Barcodes = null,
    IReadOnlyList<string>? SerialNumbers = null,
    Guid? WarehouseId = null,
    Guid? BrandId = null,
    IReadOnlyList<ProductPriceInput>? Prices = null,
    string? OriginCountryCode = null
) : ICommand<ProductDto>, IInventoryRequest, IProductFields
{
    public ProductData ToData() =>
        new(
            Name,
            UnitCode ?? Product.DefaultUnitCode,
            SalesPrice,
            PurchasePrice,
            Currency,
            PriceIncludesVat,
            PurchaseVatRate,
            SalesVatRate,
            VatExemptionCode,
            WithholdingCode,
            Name2,
            Description,
            Brand,
            Gtip,
            ProductType,
            CategoryId,
            TrackSerial,
            TrackLot,
            BrandId,
            OriginCountryCode
        );
}
