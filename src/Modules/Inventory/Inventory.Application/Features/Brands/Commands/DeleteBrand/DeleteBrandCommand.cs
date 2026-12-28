using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;

namespace Inventory.Application.Features.Brands.Commands.DeleteBrand;

public sealed record DeleteBrandCommand(Guid Id) : ICommand<bool>, IInventoryRequest;
