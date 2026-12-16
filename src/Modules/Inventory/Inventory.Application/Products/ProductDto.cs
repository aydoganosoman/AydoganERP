using Inventory.Domain.Entities;

namespace Inventory.Application.Products;

public record ProductDto(
    Guid Id,
    string Name,
    string Sku,
    string? Description,
    string? Barcode,
    string? Unit,
    ProductType ProductType,
    Guid? CategoryId,
    decimal Price,
    int StockQuantity,
    bool IsActive)
{
    public static ProductDto From(Product product) =>
        new(product.Id, product.Name, product.Sku, product.Description, product.Barcode,
            product.Unit, product.ProductType, product.CategoryId,
            product.Price, product.StockQuantity, product.IsActive);
}
