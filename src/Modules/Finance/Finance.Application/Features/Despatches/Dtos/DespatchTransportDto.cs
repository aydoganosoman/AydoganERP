namespace Finance.Application.Features.Despatches.Dtos;

public record DespatchTransportDto(
    string? CarrierTaxNumber,
    string? CarrierName,
    string? DriverName,
    string? DriverSurname,
    string? DriverIdNumber,
    string? VehiclePlate,
    string? TrailerPlate,
    string? CarrierCity,
    string? CarrierDistrict);
