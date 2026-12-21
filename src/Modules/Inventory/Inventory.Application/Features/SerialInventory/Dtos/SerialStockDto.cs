namespace Inventory.Application.Features.SerialInventory.Dtos;

/// <summary>A serial-tracked product's stock beside the serials not yet sold; the two differ when stock moved without them.</summary>
public record SerialStockDto(Guid ProductId, string Sku, string Name, decimal StockQuantity, int SerialCount);
