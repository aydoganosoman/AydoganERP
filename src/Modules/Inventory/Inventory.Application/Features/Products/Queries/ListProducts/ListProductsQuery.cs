using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Products.Dtos;

namespace Inventory.Application.Features.Products.Queries.ListProducts;

public record ListProductsQuery(
    string? Search = null,
    bool? IsActive = null,
    bool? TrackSerial = null,
    int Page = 1,
    int PageSize = 20,
    Guid? CategoryId = null
) : IQuery<PagedResult<ProductDto>>, IInventoryRequest;
