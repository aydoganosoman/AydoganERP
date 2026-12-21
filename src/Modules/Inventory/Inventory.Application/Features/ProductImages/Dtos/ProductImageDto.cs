using Inventory.Domain.Entities;

namespace Inventory.Application.Features.ProductImages.Dtos;

public sealed record ProductImageDto(
    Guid Id,
    Guid ProductId,
    string OriginalFileName,
    string ContentType,
    long SizeBytes,
    bool IsPrimary,
    int SortOrder,
    DateTime CreatedAt)
{
    public static ProductImageDto From(ProductImage image) => new(
        image.Id,
        image.ProductId,
        image.OriginalFileName,
        image.ContentType,
        image.SizeBytes,
        image.IsPrimary,
        image.SortOrder,
        image.CreatedAt);
}
