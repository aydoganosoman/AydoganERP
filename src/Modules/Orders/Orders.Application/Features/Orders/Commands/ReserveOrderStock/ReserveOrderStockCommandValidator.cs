using FluentValidation;

namespace Orders.Application.Features.Orders.Commands.ReserveOrderStock;

public sealed class ReserveOrderStockCommandValidator : AbstractValidator<ReserveOrderStockCommand>
{
    public ReserveOrderStockCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Sipariş kimliği zorunludur.");
        RuleFor(x => x.Notes).MaximumLength(500).WithMessage("Not en fazla 500 karakter olabilir.");
    }
}
