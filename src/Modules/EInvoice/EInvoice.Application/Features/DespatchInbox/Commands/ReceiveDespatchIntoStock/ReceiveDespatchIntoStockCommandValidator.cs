using FluentValidation;

namespace EInvoice.Application.Features.DespatchInbox.Commands.ReceiveDespatchIntoStock;

public class ReceiveDespatchIntoStockCommandValidator : AbstractValidator<ReceiveDespatchIntoStockCommand>
{
    public ReceiveDespatchIntoStockCommandValidator()
    {
        RuleFor(c => c.IncomingDespatchId).NotEmpty();
        RuleFor(c => c.WarehouseId).NotEmpty();
        RuleFor(c => c.Lines).NotEmpty().WithMessage("Mal kabul için en az bir satır gereklidir.");
        RuleForEach(c => c.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0);
        });
    }
}
