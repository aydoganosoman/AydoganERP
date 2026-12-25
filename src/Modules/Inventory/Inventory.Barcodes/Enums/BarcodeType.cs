namespace Inventory.Barcodes.Enums;

/// <summary>The barcode symbologies the system can generate, validate and render.</summary>
public enum BarcodeType
{
    Ean13 = 0,
    Ean8 = 1,
    UpcA = 2,
    Code128 = 3,
    Code39 = 4,

    /// <summary>ITF-14 (GTIN-14), used on cartons.</summary>
    Itf14 = 5,
    QrCode = 6,
    DataMatrix = 7,
}
