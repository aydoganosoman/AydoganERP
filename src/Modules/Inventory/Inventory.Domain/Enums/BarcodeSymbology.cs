namespace Inventory.Domain.Enums;

/// <summary>The kinds of barcode a product unit can carry; Other is a hand-entered value of a kind the system does not know.</summary>
public enum BarcodeSymbology
{
    Other = 0,
    Ean13 = 1,
    Ean8 = 2,
    UpcA = 3,
    Code128 = 4,
    Code39 = 5,
    Itf14 = 6,
    QrCode = 7,
    DataMatrix = 8,
}
