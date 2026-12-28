using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.PriceLists.Dtos;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.PriceLists.Queries.ListPriceLists;

public sealed record ListPriceListsQuery(
    string? Q = null,
    PriceDirection? Direction = null,
    string? Currency = null,
    bool? IsActive = null,
    string? SortBy = null,
    bool SortDesc = false) : IQuery<IReadOnlyList<PriceListDto>>, IInventoryRequest;
