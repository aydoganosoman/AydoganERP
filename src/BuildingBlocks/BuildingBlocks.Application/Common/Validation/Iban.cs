using System.Numerics;

namespace BuildingBlocks.Application.Common.Validation;

public static class Iban
{
    public static string Normalize(string? iban) => iban?.Replace(" ", string.Empty).ToUpperInvariant() ?? string.Empty;

    /// <summary>ISO 13616 check: move the first four characters to the end, then mod 97 must be 1.</summary>
    public static bool IsValid(string? iban)
    {
        var value = Normalize(iban);
        if (value.Length is < 15 or > 34 || !value.All(char.IsAsciiLetterOrDigit))
        {
            return false;
        }

        var rearranged = value[4..] + value[..4];
        var digits = string.Concat(rearranged.Select(c => char.IsAsciiDigit(c) ? c.ToString() : (c - 'A' + 10).ToString()));
        return BigInteger.Parse(digits) % 97 == 1;
    }
}
