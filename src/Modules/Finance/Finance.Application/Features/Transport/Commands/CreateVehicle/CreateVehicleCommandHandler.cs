using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transport.Common;
using Finance.Application.Features.Transport.Dtos;
using Finance.Domain.Entities;

namespace Finance.Application.Features.Transport.Commands.CreateVehicle;

public class CreateVehicleCommandHandler : ICommandHandler<CreateVehicleCommand, VehicleDto>
{
    private readonly IFinanceDbContext _db;

    public CreateVehicleCommandHandler(IFinanceDbContext db) => _db = db;

    public async Task<VehicleDto> Handle(CreateVehicleCommand request, CancellationToken cancellationToken)
    {
        var vehicle = Vehicle.Create(request.PlateNumber, request.Kind, request.IsActive);
        await TransportRules.EnsureUniquePlateAsync(_db, vehicle.PlateNumber, null, cancellationToken);
        _db.Vehicles.Add(vehicle);
        await _db.SaveChangesAsync(cancellationToken);
        return VehicleDto.From(vehicle);
    }
}
