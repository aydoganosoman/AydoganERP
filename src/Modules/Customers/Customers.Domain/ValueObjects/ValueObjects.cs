using BuildingBlocks.Domain.Common;

namespace Customers.Domain.ValueObjects;

/// <summary>The office name is kept for display and for offices typed by hand; the code is set when picked from the GİB list.</summary>
public sealed record TaxInfo(string? TaxNumber, string? TaxOffice, string? TaxOfficeCode = null)
{
    public static TaxInfo Empty => new(null, null);

    public bool IsValidForInvoice() => !string.IsNullOrWhiteSpace(TaxNumber) && !string.IsNullOrWhiteSpace(TaxOffice);
}

public sealed record ContactInfo(string? Email, string? Phone, string? Fax = null, string? Website = null)
{
    public static ContactInfo Empty => new(null, null);
}

/// <summary>
/// City and district ids refer to the SystemReference module. <see cref="Line"/> is the free-text address;
/// the detailed parts are what e-documents need and may be left empty.
/// </summary>
public sealed record Address(
    Guid? CityId,
    Guid? DistrictId,
    string? Line,
    string? Neighborhood = null,
    string? Street = null,
    string? BuildingNumber = null,
    string? DoorNumber = null,
    string? PostalCode = null
)
{
    public static Address Empty => new(null, null, null);

    /// <summary>Trims every part and rejects a postal code that is not five digits.</summary>
    public Address Normalized()
    {
        var postalCode = TrimToNull(PostalCode);
        Guard.Against(
            postalCode != null && (postalCode.Length != 5 || !postalCode.All(char.IsAsciiDigit)),
            "Posta kodu 5 haneli olmalı."
        );

        return new Address(
            CityId,
            DistrictId,
            TrimToNull(Line),
            TrimToNull(Neighborhood),
            TrimToNull(Street),
            TrimToNull(BuildingNumber),
            TrimToNull(DoorNumber),
            postalCode
        );
    }

    private static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
