using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;

namespace Inventory.Application.StockMovements;

public record CreateStockMovementCommand(
    Guid ProductId,
    int Quantity,
    StockMovementType MovementType,
    string? ReferenceDocument = null,
    string? Notes = null)
    : IRequest<StockMovementDto>, IInventoryRequest;

public class CreateStockMovementValidator : AbstractValidator<CreateStockMovementCommand>
{
    public CreateStockMovementValidator()
    {
        RuleFor(c => c.ProductId).NotEmpty();
        RuleFor(c => c.Quantity).NotEqual(0).WithMessage("Miktar sıfır olamaz.");
        RuleFor(c => c.ReferenceDocument).MaximumLength(100).When(c => c.ReferenceDocument != null);
        RuleFor(c => c.Notes).MaximumLength(500).When(c => c.Notes != null);
    }
}

public class CreateStockMovementHandler(IInventoryDbContext db) : IRequestHandler<CreateStockMovementCommand, StockMovementDto>
{
    public async Task<StockMovementDto> Handle(CreateStockMovementCommand request, CancellationToken cancellationToken)
    {
        var product = await db.Products.FindAsync([request.ProductId], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.ProductId} numaralı ürün bulunamadı.");

        product.AdjustStock(request.Quantity);

        var movement = new StockMovement(
            Guid.NewGuid(), request.ProductId, request.Quantity,
            request.MovementType, request.ReferenceDocument, request.Notes);

        db.StockMovements.Add(movement);
        await db.SaveChangesAsync(cancellationToken);

        return StockMovementDto.From(movement);
    }
}
