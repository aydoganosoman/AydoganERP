namespace Finance.Domain.Entities;

/// <summary>
/// The counterparty as printed on the invoice. It is a copy taken when the invoice is written,
/// so later edits to the customer card do not change an issued document.
/// </summary>
public sealed record InvoiceParty(
    string? TaxNumber,
    string? Name,
    string? TaxOffice,
    string? Country,
    string? City,
    string? District,
    string? AddressLine,
    string? Email,
    string? Phone,
    string? PkAlias)
{
    public static InvoiceParty Empty => new(null, null, null, null, null, null, null, null, null, null);

    /// <summary>Ten digits is a company tax number (VKN), eleven a personal id number (TCKN).</summary>
    public bool HasValidTaxNumber =>
        TaxNumber is { Length: 10 or 11 } && TaxNumber.All(char.IsAsciiDigit);

    public InvoiceParty Normalized() => new(
        Clean(TaxNumber), Clean(Name), Clean(TaxOffice), Clean(Country) ?? "Türkiye", Clean(City), Clean(District),
        Clean(AddressLine), Clean(Email), Clean(Phone), Clean(PkAlias));

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
