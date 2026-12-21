using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Products.Dtos;

namespace Inventory.Application.Features.Products.Queries.ScanProduct;

/// <summary>The active product that owns a scanned barcode, shaped for a document line in the unit the barcode belongs to.</summary>
public record ScanProductQuery(string Code) : IQuery<ProductLookupDto>, IInventoryRequest;
