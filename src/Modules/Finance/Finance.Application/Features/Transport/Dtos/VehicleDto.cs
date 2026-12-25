using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Transport.Dtos;

public record VehicleDto(Guid Id, string PlateNumber, VehicleKind Kind, bool IsActive)
{
    public static VehicleDto From(Vehicle v) => new(v.Id, v.PlateNumber, v.Kind, v.IsActive);
}
