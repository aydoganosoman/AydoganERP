using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using FluentValidation;
using Inventory.Application.Abstractions;
using Inventory.Application.Barcodes;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Products;

public record UpdateProductCommand(
    Guid Id,
    string Name,
    bool IsActive = true,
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

public class UpdateProductValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductValidator()
    {
        Include(new ProductFieldsValidator());
        RuleFor(c => c.Barcodes).MustFitTheirKind();
    }
}

public class UpdateProductHandler(IInventoryDbContext db) : IRequestHandler<UpdateProductCommand, ProductDto>
{
    public async Task<ProductDto> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product =
            await db.Products.Include(p => p.Units).Include(p => p.Barcodes).FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), request.Id);

        product.Update(request.ToData());
        product.ApplyUnitsAndBarcodes(request.Units, request.Barcodes, request.Barcode);
        product.SetActive(request.IsActive);

        await db.SaveChangesAsync(cancellationToken);
        return ProductDto.From(product);
    }
}
