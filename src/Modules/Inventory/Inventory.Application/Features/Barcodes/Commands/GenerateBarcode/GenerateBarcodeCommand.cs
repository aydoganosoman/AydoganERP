using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Barcodes.Dtos;
using Inventory.Barcodes;
using Inventory.Barcodes.Enums;

namespace Inventory.Application.Features.Barcodes.Commands.GenerateBarcode;

/// <summary>The next barcode of a kind that no product of the company has yet; the number is taken from the company's counter.</summary>
/// <param name="Prefix">Numeric prefix for the numeric kinds (default: the company's EAN-13 prefix, else the internal-use range), free text for the others.</param>
/// <param name="CartonIndicator">ITF-14 only: the packaging indicator digit.</param>
/// <param name="FromEan13">ITF-14 only: derive the carton number from this EAN-13 instead of counting.</param>
public record GenerateBarcodeCommand(BarcodeType Type, string? Prefix = null, int CartonIndicator = 1, string? FromEan13 = null)
    : ICommand<GeneratedBarcodeDto>,
        IInventoryRequest;
