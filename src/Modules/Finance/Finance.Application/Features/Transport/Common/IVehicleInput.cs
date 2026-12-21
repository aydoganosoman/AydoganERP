using Finance.Domain.Entities;

namespace Finance.Application.Features.Transport.Common;

public interface IVehicleInput
{
    string PlateNumber { get; }
    VehicleKind Kind { get; }
}
