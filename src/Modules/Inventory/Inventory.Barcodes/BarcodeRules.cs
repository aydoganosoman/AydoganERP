namespace Inventory.Barcodes;

public enum BarcodeValidationError
{
    None = 0,
    Empty,
    TooLong,
    InvalidLength,
    InvalidCharacters,
    InvalidCheckDigit,
}

public sealed record BarcodeValidationResult(bool IsValid, BarcodeValidationError Error, string? Message)
{
    public static readonly BarcodeValidationResult Ok = new(true, BarcodeValidationError.None, null);

    public static BarcodeValidationResult Fail(BarcodeValidationError error, string message) => new(false, error, message);
}

/// <summary>Per-symbology rules: validation, check digit calculation and completing a number without its check digit.</summary>
public static class BarcodeRules
{
    public const int MaxCode128Length = 80;
    public const int MaxCode39Length = 43;
    public const int MaxQrCodeLength = 1000;
    public const int MaxDataMatrixLength = 500;

    public const string Code39Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%";

    /// <summary>True for the GS1 numeric symbologies whose last digit is a mod-10 check digit.</summary>
    public static bool HasCheckDigit(BarcodeType type) =>
        type is BarcodeType.Ean13 or BarcodeType.Ean8 or BarcodeType.UpcA or BarcodeType.Itf14;

    /// <summary>Total length of a fixed-length numeric type (including the check digit); null for variable-length types.</summary>
    public static int? FixedLength(BarcodeType type) =>
        type switch
        {
            BarcodeType.Ean13 => 13,
            BarcodeType.Ean8 => 8,
            BarcodeType.UpcA => 12,
            BarcodeType.Itf14 => 14,
            _ => null,
        };

    /// <summary>Length of the number without its check digit; null for types without a check digit.</summary>
    public static int? BodyLength(BarcodeType type) => HasCheckDigit(type) ? FixedLength(type) - 1 : null;

    /// <summary>Maximum value length for variable-length types; null for fixed-length types.</summary>
    public static int? MaxLength(BarcodeType type) =>
        type switch
        {
            BarcodeType.Code128 => MaxCode128Length,
            BarcodeType.Code39 => MaxCode39Length,
            BarcodeType.QrCode => MaxQrCodeLength,
            BarcodeType.DataMatrix => MaxDataMatrixLength,
            _ => null,
        };

    public static bool IsValid(BarcodeType type, string? value) => Validate(type, value).IsValid;

    public static BarcodeValidationResult Validate(BarcodeType type, string? value)
    {
        if (string.IsNullOrEmpty(value))
            return BarcodeValidationResult.Fail(BarcodeValidationError.Empty, "Barcode value is required.");

        if (HasCheckDigit(type))
        {
            var length = FixedLength(type)!.Value;
            if (!IsAllDigits(value))
                return BarcodeValidationResult.Fail(BarcodeValidationError.InvalidCharacters, $"{type} accepts digits only.");
            if (value.Length != length)
                return BarcodeValidationResult.Fail(
                    BarcodeValidationError.InvalidLength,
                    $"{type} must be exactly {length} digits."
                );
            var expected = CheckDigitOf(value.AsSpan(0, length - 1));
            if (value[^1] != expected)
                return BarcodeValidationResult.Fail(
                    BarcodeValidationError.InvalidCheckDigit,
                    $"Check digit is wrong; expected {expected}."
                );
            return BarcodeValidationResult.Ok;
        }

        var max = MaxLength(type)!.Value;
        if (value.Length > max)
            return BarcodeValidationResult.Fail(BarcodeValidationError.TooLong, $"{type} value can be at most {max} characters.");

        switch (type)
        {
            case BarcodeType.Code128:
                if (!value.All(c => c is >= ' ' and <= '~'))
                    return BarcodeValidationResult.Fail(
                        BarcodeValidationError.InvalidCharacters,
                        "Code 128 accepts printable ASCII characters only."
                    );
                break;
            case BarcodeType.Code39:
                if (!value.All(c => Code39Alphabet.Contains(c)))
                    return BarcodeValidationResult.Fail(
                        BarcodeValidationError.InvalidCharacters,
                        "Code 39 accepts 0-9, A-Z (upper case), space and - . $ / + % only."
                    );
                break;
            default:
                // QR and Data Matrix carry any text; reject only control characters other than whitespace.
                if (value.Any(c => char.IsControl(c) && c is not ('\n' or '\r' or '\t')))
                    return BarcodeValidationResult.Fail(BarcodeValidationError.InvalidCharacters, "Control characters are not allowed.");
                break;
        }

        return BarcodeValidationResult.Ok;
    }

    /// <summary>Computes the check digit for a number without its check digit.</summary>
    /// <exception cref="ArgumentException">The type has no check digit or the body is malformed.</exception>
    public static char ComputeCheckDigit(BarcodeType type, string body)
    {
        if (!TryComputeCheckDigit(type, body, out var digit))
            throw new ArgumentException(
                HasCheckDigit(type)
                    ? $"{type} body must be exactly {BodyLength(type)} digits."
                    : $"{type} has no check digit.",
                nameof(body)
            );
        return digit;
    }

    public static bool TryComputeCheckDigit(BarcodeType type, string? body, out char digit)
    {
        digit = '\0';
        if (!HasCheckDigit(type) || body is null || body.Length != BodyLength(type) || !IsAllDigits(body))
            return false;
        digit = CheckDigitOf(body);
        return true;
    }

    /// <summary>Appends the check digit to a number that lacks it.</summary>
    public static string Complete(BarcodeType type, string body) => body + ComputeCheckDigit(type, body);

    /// <summary>GS1 mod-10: weights 3,1,3,1... starting from the digit next to the check digit.</summary>
    private static char CheckDigitOf(ReadOnlySpan<char> body)
    {
        var sum = 0;
        for (var i = 0; i < body.Length; i++)
        {
            var weight = (body.Length - 1 - i) % 2 == 0 ? 3 : 1;
            sum += (body[i] - '0') * weight;
        }
        return (char)('0' + (10 - sum % 10) % 10);
    }

    private static bool IsAllDigits(string value) => value.All(c => c is >= '0' and <= '9');
}
