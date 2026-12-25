using FluentValidation;

namespace Inventory.Application.Features.StockVouchers.Commands.UpdateStockVoucher;

public class UpdateStockVoucherCommandValidator : AbstractValidator<UpdateStockVoucherCommand>
{
    public UpdateStockVoucherCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
        RuleFor(c => c.WarehouseId).NotEmpty();
        RuleFor(c => c.ReasonCode).MaximumLength(50).When(c => c.ReasonCode != null);
        RuleFor(c => c.ReferenceDocument).MaximumLength(100).When(c => c.ReferenceDocument != null);
        RuleFor(c => c.Notes).MaximumLength(1000).When(c => c.Notes != null);
        RuleFor(c => c.Lines).NotEmpty().WithMessage("Fişte en az bir kalem bulunmalıdır.");
        RuleFor(c => c.Lines)
            .Must(lines => lines.Select(l => l.ProductId).Distinct().Count() == lines.Count)
            .When(c => c.Lines != null)
            .WithMessage("Aynı fişte aynı ürün birden fazla satırda yer alamaz.");
        RuleForEach(c => c.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.Quantity).NotEqual(0).PrecisionScale(14, 4, false);
            line.RuleFor(l => l.UnitCode).MaximumLength(10).When(l => l.UnitCode != null);
            line.RuleFor(l => l.UnitCost).GreaterThanOrEqualTo(0).When(l => l.UnitCost.HasValue);
            line.RuleFor(l => l.Notes).MaximumLength(500).When(l => l.Notes != null);
        });
    }
}
