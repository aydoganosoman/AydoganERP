using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transport.Common;
using Finance.Application.Features.Transport.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Transport.Commands.UpdateVehicle;

public class UpdateVehicleCommandHandler : ICommandHandler<UpdateVehicleCommand, VehicleDto>
{
    private readonly IFinanceDbContext _db;

    public UpdateVehicleCommandHandler(IFinanceDbContext db) => _db = db;

    public async Task<VehicleDto> Handle(UpdateVehicleCommand request, CancellationToken cancellationToken)
    {
        var vehicle =
            await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Vehicle), request.Id);
        vehicle.Update(request.PlateNumber, request.Kind, request.IsActive);
        await TransportRules.EnsureUniquePlateAsync(_db, vehicle.PlateNumber, vehicle.Id, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return VehicleDto.From(vehicle);
    }
}
