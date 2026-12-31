namespace SystemReference.Contracts;

/// <summary>Extracts the 3-digit GS1 prefix (0..999) from EAN-8, UPC-A, EAN-13, or GTIN-14 barcodes.</summary>
public static class Gs1BarcodeParser
{
    public static int? ExtractPrefix(string? barcode)
    {
        if (string.IsNullOrWhiteSpace(barcode))
            return null;

        Span<char> digits = stackalloc char[16];
        var count = 0;

        foreach (var ch in barcode.AsSpan().Trim())
        {
            if (ch is ' ' or '-')
                continue;

            if (!char.IsAsciiDigit(ch))
                return null;

            if (count >= 14)
                return null;

            digits[count++] = ch;
        }

        return count switch
        {
            13 or 8 => (digits[0] - '0') * 100 + (digits[1] - '0') * 10 + (digits[2] - '0'),
            12 => (digits[0] - '0') * 10 + (digits[1] - '0'),
            14 => (digits[1] - '0') * 100 + (digits[2] - '0') * 10 + (digits[3] - '0'),
            _ => null,
        };
    }
}
