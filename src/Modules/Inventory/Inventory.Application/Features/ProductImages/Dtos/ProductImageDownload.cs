using BuildingBlocks.Application.Common.Storage;

namespace Inventory.Application.Features.ProductImages.Dtos;

public sealed record ProductImageDownload(ProductImageDto Meta, FileDownloadResult? File);
