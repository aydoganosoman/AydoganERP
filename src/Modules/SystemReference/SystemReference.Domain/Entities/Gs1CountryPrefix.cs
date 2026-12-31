namespace SystemReference.Domain.Entities;

/// <summary>GS1 barcode country prefix range (000-999) mapped to an ISO 3166-1 country.</summary>
public class Gs1CountryPrefix
{
    public int PrefixStart { get; private set; }
    public int PrefixEnd { get; private set; }
    public string CountryCode { get; private set; } = null!;
    public string? Description { get; private set; }
    public Country Country { get; private set; } = null!;

    private Gs1CountryPrefix() { }

    public Gs1CountryPrefix(int prefixStart, int prefixEnd, string countryCode, string? description = null)
    {
        if (prefixStart is < 0 or > 999)
            throw new ArgumentOutOfRangeException(nameof(prefixStart), "PrefixStart must be between 0 and 999.");
        if (prefixEnd is < 0 or > 999)
            throw new ArgumentOutOfRangeException(nameof(prefixEnd), "PrefixEnd must be between 0 and 999.");
        if (prefixEnd < prefixStart)
            throw new ArgumentException("PrefixEnd must be greater than or equal to PrefixStart.", nameof(prefixEnd));
        if (string.IsNullOrWhiteSpace(countryCode) || countryCode.Trim().Length != 2)
            throw new ArgumentException("CountryCode must be a 2-letter ISO 3166-1 alpha-2 code.", nameof(countryCode));

        PrefixStart = prefixStart;
        PrefixEnd = prefixEnd;
        CountryCode = countryCode.Trim().ToUpperInvariant();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}
