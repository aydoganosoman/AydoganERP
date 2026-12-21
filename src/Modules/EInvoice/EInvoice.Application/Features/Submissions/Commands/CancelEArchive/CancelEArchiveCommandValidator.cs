using FluentValidation;

namespace EInvoice.Application.Features.Submissions.Commands.CancelEArchive;

public class CancelEArchiveCommandValidator : AbstractValidator<CancelEArchiveCommand>
{
    public CancelEArchiveCommandValidator() => RuleFor(c => c.Reason).MaximumLength(500);
}
