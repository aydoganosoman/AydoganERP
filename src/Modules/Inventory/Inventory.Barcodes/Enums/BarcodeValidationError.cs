namespace Inventory.Barcodes.Enums;

public enum BarcodeValidationError
{
    None = 0,
    Empty,
    TooLong,
    InvalidLength,
    InvalidCharacters,
    InvalidCheckDigit,
}
