using Inventory.Domain.Entities;

namespace Inventory.Application.Features.Barcodes.Dtos;

public record GeneratedBarcodeDto(string Value, BarcodeSymbology Symbology);
