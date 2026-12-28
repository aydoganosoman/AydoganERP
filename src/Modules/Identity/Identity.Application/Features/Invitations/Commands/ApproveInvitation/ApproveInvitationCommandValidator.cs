using FluentValidation;

namespace Identity.Application.Features.Invitations.Commands.ApproveInvitation;

public sealed class ApproveInvitationCommandValidator : AbstractValidator<ApproveInvitationCommand>
{
    public ApproveInvitationCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
        RuleFor(c => c.Password)
            .MinimumLength(8)
            .MaximumLength(72)
            .When(c => !string.IsNullOrWhiteSpace(c.Password));
    }
}
