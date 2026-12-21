using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.ProductImages.Dtos;

namespace Inventory.Application.Features.ProductImages.Commands.UploadProductImage;

public sealed record UploadProductImageCommand(
    Guid ProductId,
    Stream Content,
    string FileName,
    string ContentType,
    long Length) : ICommand<ProductImageDto>, IInventoryRequest;
