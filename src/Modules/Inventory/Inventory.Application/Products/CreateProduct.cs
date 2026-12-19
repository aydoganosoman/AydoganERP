using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using FluentValidation;
using Inventory.Application.Abstractions;
using Inventory.Application.Barcodes;
using Inventory.Domain.Entities;

namespace Inventory.Application.Products;

public record CreateProductCommand(
    string Name,
    string Sku,
    decimal StockQuantity = 0,
    string? UnitCode = Product.DefaultUnitCode,
    decimal PurchasePrice = 0,
    decimal SalesPrice = 0,
    CurrencyCode Currency = CurrencyCode.Try,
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
    IReadOnlyList<ProductBarcodeInput>? Barcodes = null
) : IRequest<ProductDto>, IInventoryRequest, IProductFields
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
            TrackLot
        );
}

public class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        Include(new ProductFieldsValidator());
        RuleFor(c => c.Barcodes).MustFitTheirKind();
        RuleFor(c => c.Sku).NotEmpty().MaximumLength(50);
        RuleFor(c => c.StockQuantity).GreaterThanOrEqualTo(0);
    }
}

public class CreateProductHandler(IInventoryDbContext db) : IRequestHandler<CreateProductCommand, ProductDto>
{
    public async Task<ProductDto> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var product = new Product(Guid.NewGuid(), request.Sku, request.ToData(), request.StockQuantity);
        product.ApplyUnitsAndBarcodes(request.Units, request.Barcodes, request.Barcode);

        db.Products.Add(product);
        // The opening stock is a movement too, so the card's balance always equals the sum of its movements.
        if (product.StockQuantity != 0 && product.ProductType == ProductType.Goods)
        {
            db.StockMovements.Add(new StockMovement(
                Guid.NewGuid(), product.Id, product.StockQuantity, StockMovementType.Opening, notes: "Açılış stoğu"));
        }
        await db.SaveChangesAsync(cancellationToken);

        return ProductDto.From(product);
    }
}
