namespace Finance.Domain.Entities;

/// <summary>International bank account numbers as ISO 13616 writes them, checked by their mod-97 digits.</summary>
public static class Iban
{
    /// <summary>Drops spaces and upper-cases; blank gives null.</summary>
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return string.Concat(value.Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();
    }

    /// <summary>Country letters, two check digits and 11–30 letters or digits whose mod-97 remainder is 1.</summary>
    public static bool IsValid(string iban)
    {
        if (iban.Length is < 15 or > 34
            || !char.IsAsciiLetterUpper(iban[0]) || !char.IsAsciiLetterUpper(iban[1])
            || !char.IsAsciiDigit(iban[2]) || !char.IsAsciiDigit(iban[3])
            || !iban.All(char.IsAsciiLetterOrDigit)
            || (iban.StartsWith("TR", StringComparison.Ordinal) && iban.Length != 26))
        {
            return false;
        }

        var remainder = 0;
        foreach (var c in iban[4..] + iban[..4])
        {
            var value = char.IsAsciiDigit(c) ? c - '0' : c - 'A' + 10;
            remainder = value >= 10 ? (remainder * 100 + value) % 97 : (remainder * 10 + value) % 97;
        }

        return remainder == 1;
    }
}
