namespace SystemReference.Domain.Entities;

/// <summary>ISO 3166-1 country reference entry shared across tenants.</summary>
public class Country
{
    public string Code { get; private set; } = null!;
    public string Iso3 { get; private set; } = null!;
    public string NumericCode { get; private set; } = null!;
    public string NameTr { get; private set; } = null!;
    public string NameEn { get; private set; } = null!;

    /// <summary>Lists common trade countries first.</summary>
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Country() { }

    public Country(
        string code,
        string iso3,
        string numericCode,
        string nameTr,
        string nameEn,
        int sortOrder,
        bool isActive = true
    )
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length != 2)
            throw new ArgumentException("Code must be a 2-letter ISO 3166-1 alpha-2 code.", nameof(code));
        if (string.IsNullOrWhiteSpace(iso3) || iso3.Trim().Length != 3)
            throw new ArgumentException("Iso3 must be a 3-letter ISO 3166-1 alpha-3 code.", nameof(iso3));
        if (string.IsNullOrWhiteSpace(numericCode) || numericCode.Trim().Length != 3 || !numericCode.Trim().All(char.IsAsciiDigit))
            throw new ArgumentException("NumericCode must be a 3-digit ISO 3166-1 numeric code.", nameof(numericCode));
        if (string.IsNullOrWhiteSpace(nameTr))
            throw new ArgumentException("Turkish name cannot be empty.", nameof(nameTr));
        if (string.IsNullOrWhiteSpace(nameEn))
            throw new ArgumentException("English name cannot be empty.", nameof(nameEn));

        Code = code.Trim().ToUpperInvariant();
        Iso3 = iso3.Trim().ToUpperInvariant();
        NumericCode = numericCode.Trim();
        NameTr = nameTr.Trim();
        NameEn = nameEn.Trim();
        SortOrder = sortOrder;
        IsActive = isActive;
    }
}
