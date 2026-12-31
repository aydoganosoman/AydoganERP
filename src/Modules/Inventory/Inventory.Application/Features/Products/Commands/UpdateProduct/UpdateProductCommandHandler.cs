using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.Products.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using SystemReference.Contracts;

namespace Inventory.Application.Features.Products.Commands.UpdateProduct;

public class UpdateProductCommandHandler(
    IInventoryDbContext db,
    ITaxCodeDirectory taxCodes,
    ICountryDirectory countryDirectory)
    : ICommandHandler<UpdateProductCommand, ProductDto>
{
    public async Task<ProductDto> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product =
            await db.Products
                .Include(p => p.Units)
                .Include(p => p.Barcodes)
                .Include(p => p.Prices)
                .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), request.Id);

        var problem = await taxCodes.FindProblemAsync([request.VatExemptionCode], [request.WithholdingCode], cancellationToken);
        Guard.Against(problem is not null, problem!);

        var data = request.ToData() with { OriginCountryCode = null, OriginCountryName = null };
        if (request.BrandId is { } brandId && brandId != Guid.Empty)
        {
            var brand = await db.Brands.AsNoTracking().FirstOrDefaultAsync(b => b.Id == brandId, cancellationToken);
            Guard.Against(brand is null, "Seçilen marka bulunamadı.");
            if (string.IsNullOrWhiteSpace(data.Brand))
            {
                data = data with { Brand = brand!.Name };
            }
        }

        product.Update(data);
        product.ApplyUnitsAndBarcodes(request.Units, request.Barcodes, request.Barcode);
        if (request.Prices is not null)
        {
            var plIds = request.Prices.Where(p => p.PriceListId.HasValue).Select(p => p.PriceListId!.Value).Distinct().ToList();
            var priceLists = plIds.Count == 0
                ? new Dictionary<Guid, PriceList>()
                : await db.PriceLists.AsNoTracking().Where(pl => plIds.Contains(pl.Id)).ToDictionaryAsync(pl => pl.Id, cancellationToken);
            product.ReplacePrices(request.Prices, priceLists);
        }

        var (originCode, originName) = await OriginCountryResolver.ResolveAsync(
            countryDirectory,
            product.ProductType,
            request.OriginCountryCode,
            product.Barcodes,
            cancellationToken
        );
        product.SetOriginCountry(originCode, originName);
        product.SetActive(request.IsActive);

        await db.SaveChangesAsync(cancellationToken);
        return ProductDto.From(product);
    }
}
