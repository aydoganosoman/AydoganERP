using FluentValidation;

namespace Identity.Application.Features.Invitations.Commands.InviteUser;

public class InviteUserCommandValidator : AbstractValidator<InviteUserCommand>
{
    public InviteUserCommandValidator()
    {
        RuleFor(c => c.Email).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(c => c.Assignments).NotEmpty();
    }
}
