using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Transport.Commands.DeleteVehicle;

public class DeleteVehicleCommandHandler : ICommandHandler<DeleteVehicleCommand, bool>
{
    private readonly IFinanceDbContext _db;

    public DeleteVehicleCommandHandler(IFinanceDbContext db) => _db = db;

    public async Task<bool> Handle(DeleteVehicleCommand request, CancellationToken cancellationToken)
    {
        var vehicle =
            await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Vehicle), request.Id);
        _db.Vehicles.Remove(vehicle);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
