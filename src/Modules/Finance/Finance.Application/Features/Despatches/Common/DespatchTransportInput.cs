using Finance.Domain.Entities;

namespace Finance.Application.Features.Despatches.Common;

public record DespatchTransportInput(
    string? CarrierTaxNumber = null,
    string? CarrierName = null,
    string? DriverName = null,
    string? DriverSurname = null,
    string? DriverIdNumber = null,
    string? VehiclePlate = null,
    string? TrailerPlate = null,
    string? CarrierCity = null,
    string? CarrierDistrict = null)
{
    public DespatchTransport ToDomain() =>
        new(CarrierTaxNumber, CarrierName, DriverName, DriverSurname, DriverIdNumber, VehiclePlate, TrailerPlate, CarrierCity,
            CarrierDistrict);
}
