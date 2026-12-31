using FluentValidation;

namespace Orders.Application.Features.Quotes.Commands.SubmitQuoteForApproval;

public sealed class SubmitQuoteForApprovalCommandValidator : AbstractValidator<SubmitQuoteForApprovalCommand>
{
    public SubmitQuoteForApprovalCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Summary).MaximumLength(300);
    }
}
