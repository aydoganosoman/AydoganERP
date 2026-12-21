using Finance.Domain.Entities;

namespace Finance.Application.Features.Transport.Dtos;

public record DriverDto(Guid Id, string FirstName, string LastName, string IdNumber, string? Phone, bool IsActive)
{
    public static DriverDto From(Driver d) => new(d.Id, d.FirstName, d.LastName, d.IdNumber, d.Phone, d.IsActive);
}
