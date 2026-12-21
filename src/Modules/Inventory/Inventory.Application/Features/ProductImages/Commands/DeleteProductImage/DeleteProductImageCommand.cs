using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;

namespace Inventory.Application.Features.ProductImages.Commands.DeleteProductImage;

public sealed record DeleteProductImageCommand(Guid ProductId, Guid ImageId) : ICommand<bool>, IInventoryRequest;
