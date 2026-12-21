using Finance.Application.Abstractions;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Invoices.Common;

/// <summary>Remembers which product a supplier's code stands for.</summary>
public static class SupplierProducts
{
    public static async Task<Dictionary<string, Guid?>> LoadAsync(IFinanceDbContext db, string? supplierTaxNumber,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(supplierTaxNumber))
        {
            return [];
        }

        return await db.SupplierProducts.AsNoTracking()
            .Where(p => p.SupplierTaxNumber == supplierTaxNumber)
            .ToDictionaryAsync(p => p.SupplierKey, p => p.ProductId, cancellationToken);
    }

    /// <summary>Drops the links of these keys; the caller saves.</summary>
    public static async Task ForgetAsync(IFinanceDbContext db, string? supplierTaxNumber, IReadOnlyCollection<string> keys,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(supplierTaxNumber) || keys.Count == 0)
        {
            return;
        }

        db.SupplierProducts.RemoveRange(await db.SupplierProducts
            .Where(p => p.SupplierTaxNumber == supplierTaxNumber && keys.Contains(p.SupplierKey))
            .ToListAsync(cancellationToken));
    }

    /// <summary>Adds or changes the links; the caller saves. A later link for the same key wins.</summary>
    public static async Task RememberAsync(IFinanceDbContext db, string? supplierTaxNumber,
        IEnumerable<(string Key, Guid? ProductId)> links, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(supplierTaxNumber))
        {
            return;
        }

        var wanted = links.GroupBy(l => l.Key).ToDictionary(g => g.Key, g => g.Last().ProductId);
        if (wanted.Count == 0)
        {
            return;
        }

        var keys = wanted.Keys.ToList();
        var known = await db.SupplierProducts
            .Where(p => p.SupplierTaxNumber == supplierTaxNumber && keys.Contains(p.SupplierKey))
            .ToDictionaryAsync(p => p.SupplierKey, cancellationToken);
        foreach (var (key, productId) in wanted)
        {
            if (known.TryGetValue(key, out var link))
            {
                link.Link(productId);
            }
            else
            {
                db.SupplierProducts.Add(new SupplierProduct(supplierTaxNumber, key, productId));
            }
        }
    }
}
