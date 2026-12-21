using Finance.Domain.Entities;

namespace Finance.Application.Features.Invoices.Dtos;

public record InvoicePartyDto(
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
    public static InvoicePartyDto From(InvoiceParty party) =>
        new(party.TaxNumber, party.Name, party.TaxOffice, party.Country, party.City, party.District,
            party.AddressLine, party.Email, party.Phone, party.PkAlias);
}
