using Approvals.Domain.Entities;
using FluentValidation;

namespace Approvals.Application.Features.Requests.Commands.ApproveRequest;

public sealed class ApproveRequestCommandValidator : AbstractValidator<ApproveRequestCommand>
{
    public ApproveRequestCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Onay talebi kimliği zorunludur.");

        RuleFor(x => x.Comment)
            .MaximumLength(ApprovalDecision.CommentMaxLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Comment))
            .WithMessage($"Açıklama en fazla {ApprovalDecision.CommentMaxLength} karakter olabilir.");
    }
}
