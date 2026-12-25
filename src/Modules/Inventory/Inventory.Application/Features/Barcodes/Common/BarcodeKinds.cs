using Inventory.Barcodes;
using Inventory.Domain.Entities;
using Inventory.Barcodes.Enums;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.Barcodes.Common;

/// <summary>Maps the kind stored on a product barcode to the generator's kind; null for a hand-entered value (no rules).</summary>
public static class BarcodeKinds
{
    public static BarcodeType? ToType(BarcodeSymbology symbology) =>
        symbology == BarcodeSymbology.Other ? null : Enum.Parse<BarcodeType>(symbology.ToString());

    public static BarcodeSymbology ToSymbology(BarcodeType type) => Enum.Parse<BarcodeSymbology>(type.ToString());

    /// <summary>The Turkish reason a value does not fit its kind, or null when it does (or the kind is free).</summary>
    public static string? Problem(BarcodeSymbology symbology, string? value)
    {
        if (ToType(symbology) is not { } type)
            return null;

        var result = BarcodeRules.Validate(type, value);
        if (result.IsValid)
            return null;

        return result.Error switch
        {
            BarcodeValidationError.Empty => "Barkod boş olamaz.",
            BarcodeValidationError.TooLong => $"'{value}' bu barkod türü için çok uzun.",
            BarcodeValidationError.InvalidLength => $"'{value}' bu barkod türü için yanlış uzunlukta.",
            BarcodeValidationError.InvalidCharacters => $"'{value}' bu barkod türünde bulunmayan karakterler içeriyor.",
            BarcodeValidationError.InvalidCheckDigit => $"'{value}' barkodunun kontrol hanesi yanlış.",
            _ => $"'{value}' barkodu geçersiz.",
        };
    }
}
