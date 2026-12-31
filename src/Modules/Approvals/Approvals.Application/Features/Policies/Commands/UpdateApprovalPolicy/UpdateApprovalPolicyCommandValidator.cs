using Approvals.Domain.Entities;
using FluentValidation;

namespace Approvals.Application.Features.Policies.Commands.UpdateApprovalPolicy;

public sealed class UpdateApprovalPolicyCommandValidator : AbstractValidator<UpdateApprovalPolicyCommand>
{
    public UpdateApprovalPolicyCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Politika kimliği zorunludur.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Politika adı zorunludur.")
            .MaximumLength(ApprovalPolicy.NameMaxLength);

        RuleFor(x => x.DocumentType)
            .IsInEnum().WithMessage("Geçersiz belge türü.");

        RuleFor(x => x.MinAmount)
            .GreaterThanOrEqualTo(0).When(x => x.MinAmount.HasValue)
            .WithMessage("Minimum tutar negatif olamaz.");

        RuleFor(x => x.MaxAmount)
            .GreaterThanOrEqualTo(0).When(x => x.MaxAmount.HasValue)
            .WithMessage("Maksimum tutar negatif olamaz.");

        RuleFor(x => x)
            .Must(x => !x.MinAmount.HasValue || !x.MaxAmount.HasValue || x.MinAmount.Value <= x.MaxAmount.Value)
            .WithMessage("Minimum tutar maksimum tutardan büyük olamaz.");

        RuleFor(x => x.Currency)
            .Length(3).When(x => !string.IsNullOrWhiteSpace(x.Currency))
            .WithMessage("Para birimi 3 harfli ISO 4217 kodu olmalıdır.");

        RuleFor(x => x.Steps)
            .NotEmpty().WithMessage("En az bir onay adımı tanımlanmalıdır.");

        RuleForEach(x => x.Steps).ChildRules(step =>
        {
            step.RuleFor(s => s.Name)
                .NotEmpty().WithMessage("Onay adımı adı zorunludur.")
                .MaximumLength(ApprovalPolicyStep.NameMaxLength);

            step.RuleFor(s => s.ApproverRoleName)
                .MaximumLength(ApprovalPolicyStep.ApproverRoleNameMaxLength)
                .When(s => !string.IsNullOrWhiteSpace(s.ApproverRoleName));
        });
    }
}
