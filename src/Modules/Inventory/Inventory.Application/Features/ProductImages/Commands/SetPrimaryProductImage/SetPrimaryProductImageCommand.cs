using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.ProductImages.Dtos;

namespace Inventory.Application.Features.ProductImages.Commands.SetPrimaryProductImage;

public sealed record SetPrimaryProductImageCommand(Guid ProductId, Guid ImageId) : ICommand<ProductImageDto>, IInventoryRequest;
