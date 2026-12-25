using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Transport.Common;

public interface IVehicleInput
{
    string PlateNumber { get; }
    VehicleKind Kind { get; }
}
