using FluentValidation;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockVouchers.Commands.CreateStockVoucher;

public class CreateStockVoucherCommandValidator : AbstractValidator<CreateStockVoucherCommand>
{
    public CreateStockVoucherCommandValidator()
    {
        RuleFor(c => c.VoucherType).IsInEnum();
        RuleFor(c => c.WarehouseId).NotEmpty();
        RuleFor(c => c.VoucherNumber).MaximumLength(30).When(c => c.VoucherNumber != null);
        RuleFor(c => c.ReasonCode).MaximumLength(50).When(c => c.ReasonCode != null);
        RuleFor(c => c.ReferenceDocument).MaximumLength(100).When(c => c.ReferenceDocument != null);
        RuleFor(c => c.Notes).MaximumLength(1000).When(c => c.Notes != null);
        RuleFor(c => c.TargetWarehouseId)
            .NotEmpty()
            .NotEqual(c => c.WarehouseId)
            .When(c => c.VoucherType == StockVoucherType.Transfer)
            .WithMessage("Transfer fişinde kaynak ve hedef depo farklı ve zorunlu olmalıdır.");
        RuleFor(c => c.TargetWarehouseId)
            .Null()
            .When(c => c.VoucherType != StockVoucherType.Transfer)
            .WithMessage("Hedef depo yalnızca transfer fişlerinde seçilebilir.");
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
