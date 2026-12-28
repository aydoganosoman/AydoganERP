using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;

namespace Inventory.Application.Features.Products.Queries.GetNextProductCode;

public sealed record GetNextProductCodeQuery(string? Prefix = null) : IQuery<string>, IInventoryRequest;
