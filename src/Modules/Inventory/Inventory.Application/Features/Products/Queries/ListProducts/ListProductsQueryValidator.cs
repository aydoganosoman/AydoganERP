using FluentValidation;

namespace Inventory.Application.Features.Products.Queries.ListProducts;

public class ListProductsQueryValidator : AbstractValidator<ListProductsQuery>
{
    private static readonly HashSet<string> AllowedStockStates = new(StringComparer.OrdinalIgnoreCase)
    {
        "instock",
        "outstock"
    };

    private static readonly HashSet<string> AllowedSortFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "sku",
        "name",
        "brand",
        "stockQuantity",
        "salesPrice",
        "purchasePrice",
        "isActive"
    };

    public ListProductsQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
        RuleFor(q => q.Search).MaximumLength(100);
        RuleFor(q => q.ProductType).IsInEnum().When(q => q.ProductType.HasValue);
        RuleFor(q => q.Brand).MaximumLength(100);
        RuleFor(q => q.UnitCode).MaximumLength(10);
        RuleFor(q => q.OriginCountryCode).MaximumLength(2).When(q => !string.IsNullOrWhiteSpace(q.OriginCountryCode));
        RuleFor(q => q.StockState)
            .Must(s => AllowedStockStates.Contains(s!.Trim()))
            .When(q => !string.IsNullOrWhiteSpace(q.StockState))
            .WithMessage("Stok durumu yalnızca 'instock' veya 'outstock' olabilir.");
        RuleFor(q => q.SortBy)
            .Must(s => AllowedSortFields.Contains(s!.Trim()))
            .When(q => !string.IsNullOrWhiteSpace(q.SortBy))
            .WithMessage("Geçersiz sıralama alanı.");
    }
}
