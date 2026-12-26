using FluentValidation;

namespace TenantManagement.Application.Features.Branches.Commands.ChangeBranchStatus;

public sealed class ChangeBranchStatusCommandValidator : AbstractValidator<ChangeBranchStatusCommand>
{
    public ChangeBranchStatusCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Status).IsInEnum();
    }
}
