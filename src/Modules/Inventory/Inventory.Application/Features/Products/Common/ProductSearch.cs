using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Products.Common;

internal static class ProductSearch
{
    /// <summary>Case-insensitive match on name, code or barcode.</summary>
    public static IQueryable<Product> Matching(this IQueryable<Product> products, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return products;

        var pattern = "%" + search.Trim().ToLowerInvariant().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
        return products.Where(p =>
            EF.Functions.Like(p.Name.ToLower(), pattern, "\\")
            || EF.Functions.Like(p.Sku.ToLower(), pattern, "\\")
            || p.Barcodes.Any(b => EF.Functions.Like(b.Value.ToLower(), pattern, "\\"))
        );
    }
}
