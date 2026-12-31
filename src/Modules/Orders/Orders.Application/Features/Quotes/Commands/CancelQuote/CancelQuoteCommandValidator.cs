using FluentValidation;

namespace Orders.Application.Features.Quotes.Commands.CancelQuote;

public sealed class CancelQuoteCommandValidator : AbstractValidator<CancelQuoteCommand>
{
    public CancelQuoteCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}
