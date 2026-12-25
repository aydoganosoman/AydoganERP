using FluentValidation;

namespace Inventory.Application.Features.StockCounts.Commands.RecordStockCountLines;

public class RecordStockCountLinesCommandValidator : AbstractValidator<RecordStockCountLinesCommand>
{
    public RecordStockCountLinesCommandValidator()
    {
        RuleFor(c => c.CountId).NotEmpty();
        RuleFor(c => c.Lines).NotEmpty();
        RuleForEach(c => c.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.CountedQuantity).GreaterThanOrEqualTo(0).PrecisionScale(14, 4, false);
            line.RuleFor(l => l.Notes).MaximumLength(500).When(l => l.Notes != null);
        });
    }
}
