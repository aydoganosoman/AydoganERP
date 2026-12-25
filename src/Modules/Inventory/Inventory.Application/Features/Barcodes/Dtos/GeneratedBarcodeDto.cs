using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.Barcodes.Dtos;

public record GeneratedBarcodeDto(string Value, BarcodeSymbology Symbology);
