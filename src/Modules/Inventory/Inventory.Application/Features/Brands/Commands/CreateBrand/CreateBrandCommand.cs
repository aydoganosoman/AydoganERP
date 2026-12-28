using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Brands.Dtos;

namespace Inventory.Application.Features.Brands.Commands.CreateBrand;

public sealed record CreateBrandCommand(
    string Name,
    string? Code = null,
    bool IsActive = true) : ICommand<BrandDto>, IInventoryRequest;
