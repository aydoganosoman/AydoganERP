using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Products.Dtos;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.Products.Queries.ListProducts;

public record ListProductsQuery(
    string? Search = null,
    bool? IsActive = null,
    bool? TrackSerial = null,
    int Page = 1,
    int PageSize = 20,
    Guid? CategoryId = null,
    ProductType? ProductType = null,
    string? Brand = null,
    string? UnitCode = null,
    string? StockState = null,
    bool? TrackLot = null,
    string? SortBy = null,
    bool SortDesc = false,
    Guid? BrandId = null,
    string? OriginCountryCode = null
) : IQuery<PagedResult<ProductDto>>, IInventoryRequest;
