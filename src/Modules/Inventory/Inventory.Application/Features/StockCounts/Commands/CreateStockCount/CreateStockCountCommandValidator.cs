using FluentValidation;

namespace Inventory.Application.Features.StockCounts.Commands.CreateStockCount;

public class CreateStockCountCommandValidator : AbstractValidator<CreateStockCountCommand>
{
    public CreateStockCountCommandValidator()
    {
        RuleFor(c => c.WarehouseId).NotEmpty();
        RuleFor(c => c.Notes).MaximumLength(1000).When(c => c.Notes != null);
    }
}
