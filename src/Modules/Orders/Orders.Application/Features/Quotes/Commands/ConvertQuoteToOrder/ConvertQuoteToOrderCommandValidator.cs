using FluentValidation;
using Orders.Domain.Entities;

namespace Orders.Application.Features.Quotes.Commands.ConvertQuoteToOrder;

public sealed class ConvertQuoteToOrderCommandValidator : AbstractValidator<ConvertQuoteToOrderCommand>
{
    public ConvertQuoteToOrderCommandValidator()
    {
        RuleFor(x => x.QuoteId).NotEmpty();
        RuleFor(x => x.OrderDocumentNumber).MaximumLength(Order.DocumentNumberMaxLength);
    }
}
