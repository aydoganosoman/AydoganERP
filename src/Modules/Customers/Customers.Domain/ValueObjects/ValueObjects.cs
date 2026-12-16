namespace Customers.Domain.ValueObjects;

public sealed record TaxInfo(string? TaxNumber, string? TaxOffice)
{
    public static TaxInfo Empty => new(null, null);

    public bool IsValidForInvoice() =>
        !string.IsNullOrWhiteSpace(TaxNumber) && !string.IsNullOrWhiteSpace(TaxOffice);
}

public sealed record ContactInfo(string? Email, string? Phone, string? Fax = null, string? Website = null)
{
    public static ContactInfo Empty => new(null, null);
}

/// <summary>City and district ids refer to the SystemReference module.</summary>
public sealed record Address(Guid? CityId, Guid? DistrictId, string? Line)
{
    public static Address Empty => new(null, null, null);
}
