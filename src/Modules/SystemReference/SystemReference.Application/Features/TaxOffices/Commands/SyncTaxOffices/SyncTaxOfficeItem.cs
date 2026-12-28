namespace SystemReference.Application.Features.TaxOffices.Commands.SyncTaxOffices;

public sealed record SyncTaxOfficeItem(
    string Code,
    string Name,
    string CityPlateCode,
    string? CityName = null);
