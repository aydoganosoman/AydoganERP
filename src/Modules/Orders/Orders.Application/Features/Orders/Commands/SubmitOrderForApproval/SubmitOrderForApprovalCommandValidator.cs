using FluentValidation;

namespace Orders.Application.Features.Orders.Commands.SubmitOrderForApproval;

public sealed class SubmitOrderForApprovalCommandValidator : AbstractValidator<SubmitOrderForApprovalCommand>
{
    public SubmitOrderForApprovalCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Summary).MaximumLength(300);
    }
}
