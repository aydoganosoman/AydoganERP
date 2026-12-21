using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.SerialInventory.Dtos;

namespace Inventory.Application.Features.SerialInventory.Commands.UpdateSerialStatus;

public class UpdateSerialStatusCommandHandler(IInventoryDbContext db)
    : ICommandHandler<UpdateSerialStatusCommand, SerialInventoryDto>
{
    public async Task<SerialInventoryDto> Handle(UpdateSerialStatusCommand request, CancellationToken cancellationToken)
    {
        var serial = await db.SerialInventories.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı seri no kaydı bulunamadı.");
        serial.UpdateStatus(request.Status);
        await db.SaveChangesAsync(cancellationToken);
        return SerialInventoryDto.From(serial);
    }
}
