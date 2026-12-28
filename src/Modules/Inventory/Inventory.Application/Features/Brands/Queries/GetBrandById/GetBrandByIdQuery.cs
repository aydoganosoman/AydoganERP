using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Brands.Dtos;

namespace Inventory.Application.Features.Brands.Queries.GetBrandById;

public sealed record GetBrandByIdQuery(Guid Id) : IQuery<BrandDto>, IInventoryRequest;
