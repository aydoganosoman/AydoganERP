using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Products.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Products.Queries.ScanProduct;

public class ScanProductQueryHandler(IInventoryDbContext db) : IQueryHandler<ScanProductQuery, ProductLookupDto>
{
    public async Task<ProductLookupDto> Handle(ScanProductQuery request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim();
        var barcode =
            await db.ProductBarcodes.AsNoTracking().FirstOrDefaultAsync(b => b.Value == code, cancellationToken)
            ?? throw new NotFoundException("Barkod", code);

        var product =
            await db.Products.AsNoTracking()
                .Include(p => p.Units)
                .Include(p => p.Barcodes)
                .Include(p => p.Prices)
                .FirstOrDefaultAsync(p => p.Id == barcode.ProductId && p.IsActive, cancellationToken)
            ?? throw new NotFoundException("Barkod", code);

        // A further unit's barcode brings that unit's code and price; the base unit's brings the card's own.
        var unit = barcode.ProductUnitId is { } unitId ? product.Units.FirstOrDefault(u => u.Id == unitId) : null;

        return ProductLookupDto.Of(product, code, unit?.UnitCode ?? product.UnitCode, unit?.SalesPrice ?? product.SalesPrice,
            unit?.PurchasePrice ?? product.PurchasePrice, product.Units.OrderBy(u => u.Multiplier).ToList(),
            product.Barcodes.OrderByDescending(b => b.IsPrimary).ThenBy(b => b.Value).ToList(), product.Prices);
    }
}
