using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Products.Dtos;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.Products.Queries.LookupProducts;

/// <summary>Active products for picking on invoice and despatch lines; at most 20.</summary>
public record LookupProductsQuery(
    string? Search = null,
    Guid? PriceListId = null,
    PriceDirection? Direction = null,
    string? Currency = null) : IQuery<IReadOnlyList<ProductLookupDto>>, IInventoryRequest;
