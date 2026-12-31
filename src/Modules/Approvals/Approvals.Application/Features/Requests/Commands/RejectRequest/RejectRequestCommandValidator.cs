using Approvals.Domain.Entities;
using FluentValidation;

namespace Approvals.Application.Features.Requests.Commands.RejectRequest;

public sealed class RejectRequestCommandValidator : AbstractValidator<RejectRequestCommand>
{
    public RejectRequestCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Onay talebi kimliği zorunludur.");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Red gerekçesi zorunludur.")
            .MaximumLength(ApprovalRequest.RejectionReasonMaxLength)
            .WithMessage($"Red gerekçesi en fazla {ApprovalRequest.RejectionReasonMaxLength} karakter olabilir.");
    }
}
