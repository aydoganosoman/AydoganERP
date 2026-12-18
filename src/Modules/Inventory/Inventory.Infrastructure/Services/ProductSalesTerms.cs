using Inventory.Contracts;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Services;

/// <summary>The current company's product cards, for modules that price document lines from them.</summary>
public class ProductSalesTerms : IProductSalesTerms
{
    private readonly InventoryDbContext _db;

    public ProductSalesTerms(InventoryDbContext db) => _db = db;

    public async Task<IReadOnlyList<ProductSalesInfo>> GetAsync(
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default
    )
    {
        if (productIds.Count == 0)
        {
            return [];
        }

        var ids = productIds.Distinct().ToList();

        // RLS only shows rows inside a transaction; join the caller's when there is one.
        var ownTransaction = _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            var products = await _db
                .Products.AsNoTracking()
                .Where(p => ids.Contains(p.Id))
                .Select(p => new
                {
                    p.Id,
                    p.SalesPrice,
                    p.PriceIncludesVat,
                    p.SalesVatRate,
                    p.VatExemptionCode,
                    p.Currency,
                    Units = p.Units.Select(u => new { u.UnitCode, u.SalesPrice }).ToList(),
                })
                .ToListAsync(cancellationToken);

            return products
                .Select(p => new ProductSalesInfo(
                    p.Id,
                    p.SalesPrice,
                    p.PriceIncludesVat,
                    p.SalesVatRate,
                    p.VatExemptionCode,
                    p.Currency.ToString().ToUpperInvariant(),
                    p.Units.Select(u => new ProductUnitPrice(u.UnitCode, u.SalesPrice)).ToList()
                ))
                .ToList();
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync();
            }
        }
    }
}
