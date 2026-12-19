using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using FluentValidation;
using Inventory.Application.Abstractions;
using Inventory.Application.Barcodes;
using Inventory.Domain.Entities;
using SystemReference.Contracts;
using Microsoft.EntityFrameworkCore;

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
    IReadOnlyList<ProductBarcodeInput>? Barcodes = null,
    IReadOnlyList<string>? SerialNumbers = null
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
        RuleForEach(c => c.SerialNumbers).MaximumLength(100);
    }
}

public class CreateProductHandler(IInventoryDbContext db, ITaxCodeDirectory taxCodes) : IRequestHandler<CreateProductCommand, ProductDto>
{
    public async Task<ProductDto> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var problem = await taxCodes.FindProblemAsync([request.VatExemptionCode], [request.WithholdingCode], cancellationToken);
        Guard.Against(problem is not null, problem!);

        var product = new Product(Guid.NewGuid(), request.Sku, request.ToData(), request.StockQuantity);
        product.ApplyUnitsAndBarcodes(request.Units, request.Barcodes, request.Barcode);

        Guard.Against(product.ProductType == ProductType.Service && product.StockQuantity != 0, "Hizmet kartında başlangıç stoğu olmaz.");

        db.Products.Add(product);
        await RegisterOpeningSerialsAsync(product, request.SerialNumbers, cancellationToken);
        // The opening stock is a movement too, so the card's balance always equals the sum of its movements.
        if (product.StockQuantity != 0 && product.ProductType == ProductType.Goods)
        {
            db.StockMovements.Add(new StockMovement(
                Guid.NewGuid(), product.Id, product.StockQuantity, StockMovementType.Opening, notes: "Açılış stoğu"));
        }
        await db.SaveChangesAsync(cancellationToken);

        return ProductDto.From(product);
    }

    // A serial-tracked card opens with one serial for every unit it has, so its stock and its serials start equal.
    private async Task RegisterOpeningSerialsAsync(Product product, IReadOnlyList<string>? entered, CancellationToken cancellationToken)
    {
        var serials = (entered ?? []).Where(s => !string.IsNullOrWhiteSpace(s)).Select(Domain.Entities.SerialInventory.Normalize).ToList();
        if (!product.TrackSerial)
        {
            Guard.Against(serials.Count > 0, "Seri numarası yalnızca seri takipli üründe girilir.");
            return;
        }

        Guard.Against(
            serials.Count != product.StockQuantity,
            $"Seri takipli üründe başlangıç stoğu kadar seri numarası girilmeli (stok {product.StockQuantity:0.####}, seri {serials.Count})."
        );
        var repeated = serials.GroupBy(s => s).Where(g => g.Count() > 1).Select(g => g.Key).FirstOrDefault();
        Guard.Against(repeated is not null, $"'{repeated}' seri numarası birden fazla girilmiş.");
        var taken = await db.SerialInventories.Where(s => serials.Contains(s.SerialNumber)).Select(s => s.SerialNumber).FirstOrDefaultAsync(cancellationToken);
        Guard.Against(taken is not null, $"'{taken}' seri numarası zaten kayıtlı.");

        foreach (var serial in serials)
        {
            db.SerialInventories.Add(new Domain.Entities.SerialInventory(Guid.NewGuid(), product.Id, serial));
        }
    }
}
