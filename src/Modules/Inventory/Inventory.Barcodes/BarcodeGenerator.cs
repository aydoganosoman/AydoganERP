using System.Globalization;
using Inventory.Barcodes.Enums;

namespace Inventory.Barcodes;

/// <summary>Builds the next barcode value for a type from a company prefix and a running counter.</summary>
public static class BarcodeGenerator
{
    /// <summary>GS1 reserves prefixes 20-29 for in-store / internal use; used when a company has none configured.</summary>
    public const string DefaultEan13Prefix = "20";

    public const string DefaultEan8Prefix = "2";

    /// <summary>UPC number system 4 is reserved for in-store use.</summary>
    public const string DefaultUpcAPrefix = "4";

    public const int DefaultTextCounterWidth = 8;

    /// <param name="type">Barcode symbology.</param>
    /// <param name="companyPrefix">
    /// Numeric prefix for the numeric types (null/empty selects the internal-use default); free text for
    /// Code 128, Code 39, QR and Data Matrix.
    /// </param>
    /// <param name="counter">Running number, zero or more; must fit the room left by the prefix.</param>
    /// <param name="cartonIndicator">Itf14 only: packaging indicator digit 0-9.</param>
    public static string Next(BarcodeType type, string? companyPrefix, long counter, int cartonIndicator = 1)
    {
        if (counter < 0)
            throw new ArgumentOutOfRangeException(nameof(counter), "Counter cannot be negative.");

        var prefix = companyPrefix?.Trim() ?? string.Empty;

        switch (type)
        {
            case BarcodeType.Ean13:
                return BarcodeRules.Complete(type, NumericBody(type, 12, prefix, DefaultEan13Prefix, counter));
            case BarcodeType.Ean8:
                return BarcodeRules.Complete(type, NumericBody(type, 7, prefix, DefaultEan8Prefix, counter));
            case BarcodeType.UpcA:
                return BarcodeRules.Complete(type, NumericBody(type, 11, prefix, DefaultUpcAPrefix, counter));
            case BarcodeType.Itf14:
                if (cartonIndicator is < 0 or > 9)
                    throw new ArgumentOutOfRangeException(nameof(cartonIndicator), "Indicator digit must be 0-9.");
                var ean13Body = NumericBody(type, 12, prefix, DefaultEan13Prefix, counter);
                return BarcodeRules.Complete(type, cartonIndicator.ToString(CultureInfo.InvariantCulture) + ean13Body);
            default:
                return TextValue(type, prefix, counter);
        }
    }

    /// <summary>Builds the carton (ITF-14) number for an existing EAN-13: indicator digit + first 12 digits + new check digit.</summary>
    public static string CartonFromEan13(string ean13, int cartonIndicator = 1)
    {
        var validation = BarcodeRules.Validate(BarcodeType.Ean13, ean13);
        if (!validation.IsValid)
            throw new ArgumentException(validation.Message, nameof(ean13));
        if (cartonIndicator is < 0 or > 9)
            throw new ArgumentOutOfRangeException(nameof(cartonIndicator), "Indicator digit must be 0-9.");
        return BarcodeRules.Complete(
            BarcodeType.Itf14,
            cartonIndicator.ToString(CultureInfo.InvariantCulture) + ean13[..12]
        );
    }

    /// <summary>The prefix <see cref="Next"/> works with: the given one, or the type's internal-use default.</summary>
    public static string EffectivePrefix(BarcodeType type, string? companyPrefix)
    {
        var prefix = companyPrefix?.Trim() ?? string.Empty;
        if (type == BarcodeType.Code39)
            return prefix.ToUpperInvariant();
        if (prefix.Length > 0)
            return prefix;
        return type switch
        {
            BarcodeType.Ean13 or BarcodeType.Itf14 => DefaultEan13Prefix,
            BarcodeType.Ean8 => DefaultEan8Prefix,
            BarcodeType.UpcA => DefaultUpcAPrefix,
            _ => string.Empty,
        };
    }

    /// <summary>The counter inside an existing value of this type and prefix; null when the value is not one of them.</summary>
    public static long? CounterOf(BarcodeType type, string prefix, string value)
    {
        // Where the counter sits: after the prefix (and the ITF-14 indicator), before the check digit of the numeric kinds.
        var (start, end, length) = type switch
        {
            BarcodeType.Ean13 => (prefix.Length, 12, 13),
            BarcodeType.Itf14 => (1 + prefix.Length, 13, 14),
            BarcodeType.Ean8 => (prefix.Length, 7, 8),
            BarcodeType.UpcA => (prefix.Length, 11, 12),
            _ => (prefix.Length, prefix.Length + DefaultTextCounterWidth, prefix.Length + DefaultTextCounterWidth),
        };
        var prefixAt = type == BarcodeType.Itf14 ? 1 : 0;
        if (value.Length != length || start >= end || string.CompareOrdinal(value, prefixAt, prefix, 0, prefix.Length) != 0)
            return null;
        return long.TryParse(value.AsSpan(start, end - start), NumberStyles.None, CultureInfo.InvariantCulture, out var counter) ? counter : null;
    }

    private static string NumericBody(BarcodeType type, int bodyLength, string prefix, string defaultPrefix, long counter)
    {
        if (prefix.Length == 0)
            prefix = defaultPrefix;
        if (!prefix.All(c => c is >= '0' and <= '9'))
            throw new ArgumentException($"{type} prefix must contain digits only.", nameof(prefix));

        var room = bodyLength - prefix.Length;
        if (room < 1)
            throw new ArgumentException($"{type} prefix is too long; at most {bodyLength - 1} digits are allowed.", nameof(prefix));

        var digits = counter.ToString(CultureInfo.InvariantCulture);
        if (digits.Length > room)
            throw new InvalidOperationException($"Counter {counter} does not fit in the {room} digits left after the {type} prefix.");

        return prefix + digits.PadLeft(room, '0');
    }

    private static string TextValue(BarcodeType type, string prefix, long counter)
    {
        if (type == BarcodeType.Code39)
            prefix = prefix.ToUpperInvariant();

        var value = prefix + counter.ToString("D" + DefaultTextCounterWidth, CultureInfo.InvariantCulture);
        var validation = BarcodeRules.Validate(type, value);
        if (!validation.IsValid)
            throw new ArgumentException($"Generated {type} value is invalid: {validation.Message}", nameof(prefix));
        return value;
    }
}
