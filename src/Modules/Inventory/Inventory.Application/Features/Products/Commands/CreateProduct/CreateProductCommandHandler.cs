using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using CompanySettings.Contracts;
using CompanySettings.Contracts.Enums;
using FluentValidation.Results;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.Products.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using SystemReference.Contracts;
using Inventory.Domain.Enums;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Inventory.Application.Features.Products.Commands.CreateProduct;

public class CreateProductCommandHandler(
    IInventoryDbContext db,
    ITaxCodeDirectory taxCodes,
    ICountryDirectory countryDirectory,
    ICodeCounterService? codeCounters = null)
    : ICommandHandler<CreateProductCommand, ProductDto>
{
    public async Task<ProductDto> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var problem = await taxCodes.FindProblemAsync([request.VatExemptionCode], [request.WithholdingCode], cancellationToken);
        Guard.Against(problem is not null, problem!);

        var sku = await ResolveSkuAsync(request.Sku, cancellationToken);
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

        var product = new Product(Guid.NewGuid(), sku, data, request.StockQuantity);
        product.ApplyUnitsAndBarcodes(request.Units, request.Barcodes, request.Barcode);
        var (originCode, originName) = await OriginCountryResolver.ResolveAsync(
            countryDirectory,
            product.ProductType,
            request.OriginCountryCode,
            product.Barcodes,
            cancellationToken
        );
        product.SetOriginCountry(originCode, originName);
        if (request.Prices is not null)
        {
            var plIds = request.Prices.Where(p => p.PriceListId.HasValue).Select(p => p.PriceListId!.Value).Distinct().ToList();
            var priceLists = plIds.Count == 0
                ? new Dictionary<Guid, PriceList>()
                : await db.PriceLists.AsNoTracking().Where(pl => plIds.Contains(pl.Id)).ToDictionaryAsync(pl => pl.Id, cancellationToken);
            product.ReplacePrices(request.Prices, priceLists);
        }

        Guard.Against(product.ProductType == ProductType.Service && product.StockQuantity != 0, "Hizmet kartında başlangıç stoğu olmaz.");

        Warehouse? warehouse = null;
        var hasSerials = request.SerialNumbers is { Count: > 0 };
        if (product.ProductType == ProductType.Goods && (product.StockQuantity != 0 || hasSerials || request.WarehouseId.HasValue))
        {
            warehouse = await StockLedgerService.ResolveActiveWarehouseAsync(db, request.WarehouseId, cancellationToken);
        }

        db.Products.Add(product);
        await RegisterOpeningSerialsAsync(product, request.SerialNumbers, warehouse?.Id, cancellationToken);
        // The opening stock is a movement too, so the card's balance always equals the sum of its movements.
        if (product.StockQuantity != 0 && product.ProductType == ProductType.Goods)
        {
            var warehouseId = warehouse!.Id;
            db.WarehouseStocks.Add(new WarehouseStock(
                Guid.NewGuid(), warehouseId, product.Id, product.StockQuantity, product.PurchasePrice));
            db.StockMovements.Add(new StockMovement(
                Guid.NewGuid(), product.Id, product.StockQuantity, StockMovementType.Opening,
                notes: "Açılış stoğu", warehouseId: warehouseId, unitCost: product.PurchasePrice > 0 ? product.PurchasePrice : null,
                balanceAfter: product.StockQuantity));
        }
        await db.SaveChangesAsync(cancellationToken);

        return ProductDto.From(product);
    }

    private async Task<string> ResolveSkuAsync(string? requestedSku, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(requestedSku))
        {
            if (codeCounters is null || db.CurrentDbTransaction is not { } tx)
            {
                throw new ValidationException([new ValidationFailure("Sku", "Stok kodu boş olamaz.")]);
            }

            var config = await codeCounters.GetConfigAsync(CodeCounterType.Product, tx, cancellationToken);
            if (!config.AutoGenerate)
            {
                throw new ValidationException([new ValidationFailure("Sku", "Otomatik stok kodu üretimi kapalı; stok kodu girilmelidir.")]);
            }

            string candidate;
            do
            {
                candidate = await codeCounters.AllocateNextCodeAsync(CodeCounterType.Product, tx, cancellationToken);
            }
            while (await db.Products.AsNoTracking().AnyAsync(p => p.Sku == candidate, cancellationToken));

            return candidate;
        }

        var normalized = requestedSku.Trim().ToUpperInvariant();
        if (codeCounters is not null && db.CurrentDbTransaction is { } syncTx)
        {
            await codeCounters.SyncLastNumberIfHigherAsync(CodeCounterType.Product, normalized, syncTx, cancellationToken);
        }

        return normalized;
    }

    // A serial-tracked card opens with one serial for every unit it has, so its stock and its serials start equal.
    private async Task RegisterOpeningSerialsAsync(
        Product product,
        IReadOnlyList<string>? entered,
        Guid? warehouseId,
        CancellationToken cancellationToken)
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
            db.SerialInventories.Add(new Domain.Entities.SerialInventory(Guid.NewGuid(), product.Id, serial, warehouseId));
        }
    }
}
