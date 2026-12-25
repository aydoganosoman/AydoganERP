using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.Products.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using SystemReference.Contracts;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.Products.Commands.CreateProduct;

public class CreateProductCommandHandler(IInventoryDbContext db, ITaxCodeDirectory taxCodes)
    : ICommandHandler<CreateProductCommand, ProductDto>
{
    public async Task<ProductDto> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var problem = await taxCodes.FindProblemAsync([request.VatExemptionCode], [request.WithholdingCode], cancellationToken);
        Guard.Against(problem is not null, problem!);

        var product = new Product(Guid.NewGuid(), request.Sku, request.ToData(), request.StockQuantity);
        product.ApplyUnitsAndBarcodes(request.Units, request.Barcodes, request.Barcode);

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
