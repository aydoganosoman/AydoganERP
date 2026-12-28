using BuildingBlocks.Application.Messaging;
using SystemReference.Application.Features.TaxOffices.Dtos;

namespace SystemReference.Application.Features.TaxOffices.Commands.UpdateTaxOffice;

public sealed record UpdateTaxOfficeCommand(
    string Code,
    string Name,
    string CityPlateCode,
    string? CityName = null) : ICommand<TaxOfficeDto>;
