using Finance.Domain.Entities;

namespace Finance.Application.Features.Invoices.Common;

public record InvoicePartyInput(
    string? TaxNumber = null,
    string? Name = null,
    string? TaxOffice = null,
    string? Country = null,
    string? City = null,
    string? District = null,
    string? AddressLine = null,
    string? Email = null,
    string? Phone = null,
    string? PkAlias = null)
{
    public InvoiceParty ToDomain() =>
        new(TaxNumber, Name, TaxOffice, Country, City, District, AddressLine, Email, Phone, PkAlias);
}
