using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using FluentValidation;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.SerialInventory;

public record RegisterSerialCommand(Guid ProductId, string SerialNumber)
    : IRequest<SerialInventoryDto>, IInventoryRequest;

public record UpdateSerialStatusCommand(Guid Id, SerialStatus Status)
    : IRequest<SerialInventoryDto>, IInventoryRequest;

public class RegisterSerialValidator : AbstractValidator<RegisterSerialCommand>
{
    public RegisterSerialValidator()
    {
        RuleFor(c => c.ProductId).NotEmpty();
        RuleFor(c => c.SerialNumber).NotEmpty().MaximumLength(100);
    }
}

public class RegisterSerialHandler(IInventoryDbContext db) : IRequestHandler<RegisterSerialCommand, SerialInventoryDto>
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

public class UpdateSerialStatusHandler(IInventoryDbContext db) : IRequestHandler<UpdateSerialStatusCommand, SerialInventoryDto>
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
