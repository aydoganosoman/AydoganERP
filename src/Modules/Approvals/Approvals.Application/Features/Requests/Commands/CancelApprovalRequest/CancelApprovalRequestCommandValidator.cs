using Approvals.Domain.Entities;
using FluentValidation;

namespace Approvals.Application.Features.Requests.Commands.CancelApprovalRequest;

public sealed class CancelApprovalRequestCommandValidator : AbstractValidator<CancelApprovalRequestCommand>
{
    public CancelApprovalRequestCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Onay talebi kimliği zorunludur.");

        RuleFor(x => x.Reason)
            .MaximumLength(ApprovalRequest.RejectionReasonMaxLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Reason))
            .WithMessage($"İptal gerekçesi en fazla {ApprovalRequest.RejectionReasonMaxLength} karakter olabilir.");
    }
}
