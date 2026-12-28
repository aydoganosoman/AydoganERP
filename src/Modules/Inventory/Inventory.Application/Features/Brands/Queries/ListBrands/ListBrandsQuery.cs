using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Brands.Dtos;

namespace Inventory.Application.Features.Brands.Queries.ListBrands;

public sealed record ListBrandsQuery(
    string? Q = null,
    bool? IsActive = null,
    bool SortDesc = false) : IQuery<IReadOnlyList<BrandDto>>, IInventoryRequest;
