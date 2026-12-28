using BuildingBlocks.Application.Messaging;
using SystemReference.Application.Features.TaxOffices.Dtos;

namespace SystemReference.Application.Features.TaxOffices.Commands.CreateTaxOffice;

public sealed record CreateTaxOfficeCommand(
    string Code,
    string Name,
    string CityPlateCode,
    string? CityName = null) : ICommand<TaxOfficeDto>;
