using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.ProductImages.Dtos;

namespace Inventory.Application.Features.ProductImages.Queries.DownloadProductImage;

public sealed record DownloadProductImageQuery(Guid ProductId, Guid ImageId) : IQuery<ProductImageDownload>, IInventoryRequest;
