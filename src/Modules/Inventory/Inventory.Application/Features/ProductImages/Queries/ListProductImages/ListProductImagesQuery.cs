using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.ProductImages.Dtos;

namespace Inventory.Application.Features.ProductImages.Queries.ListProductImages;

public sealed record ListProductImagesQuery(Guid ProductId) : IQuery<IReadOnlyList<ProductImageDto>>, IInventoryRequest;
