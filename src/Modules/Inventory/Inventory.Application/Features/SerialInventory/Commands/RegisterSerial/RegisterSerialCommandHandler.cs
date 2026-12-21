using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.SerialInventory.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.SerialInventory.Commands.RegisterSerial;

public class RegisterSerialCommandHandler(IInventoryDbContext db)
    : ICommandHandler<RegisterSerialCommand, SerialInventoryDto>
{
    public async Task<SerialInventoryDto> Handle(RegisterSerialCommand request, CancellationToken cancellationToken)
    {
        var product = await db.Products.FindAsync([request.ProductId], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.ProductId} numaralı ürün bulunamadı.");
        Guard.Against(!product.TrackSerial, "Bu ürün kartında seri takibi açık değil.");

        var number = Domain.Entities.SerialInventory.Normalize(request.SerialNumber);
        Guard.Against(await db.SerialInventories.AnyAsync(s => s.SerialNumber == number, cancellationToken), $"'{number}' seri numarası zaten kayıtlı.");

        var serial = new Domain.Entities.SerialInventory(Guid.NewGuid(), request.ProductId, number);
        db.SerialInventories.Add(serial);
        await db.SaveChangesAsync(cancellationToken);
        return SerialInventoryDto.From(serial);
    }
}
