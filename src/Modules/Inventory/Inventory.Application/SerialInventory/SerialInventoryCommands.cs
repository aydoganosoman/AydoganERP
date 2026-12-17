using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;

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
        var productExists = await db.Products.FindAsync([request.ProductId], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.ProductId} numaralı ürün bulunamadı.");

        var serial = new Domain.Entities.SerialInventory(Guid.NewGuid(), request.ProductId, request.SerialNumber);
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
