using FluentValidation;
using Identity.Domain.Entities;

namespace Identity.Application.Features.Users.Commands.ChangeUserStatus;

public class ChangeUserStatusCommandValidator : AbstractValidator<ChangeUserStatusCommand>
{
    public ChangeUserStatusCommandValidator()
    {
        RuleFor(c => c.Status).Must(s => s is TenantUserStatus.Active or TenantUserStatus.Suspended)
            .WithMessage("Durum Active ya da Suspended olmalı.");
    }
}
