using FluentValidation;

namespace Finance.Application.Features.Banks.Commands.CreateCompanyBank;

public sealed class CreateCompanyBankCommandValidator : AbstractValidator<CreateCompanyBankCommand>
{
    public CreateCompanyBankCommandValidator()
    {
        RuleFor(c => c.BankCode).NotEmpty().MaximumLength(10);
        RuleFor(c => c.BankName).NotEmpty().MaximumLength(150);
        RuleFor(c => c.BranchName).MaximumLength(150).When(c => c.BranchName != null);
        RuleFor(c => c.BranchCode).MaximumLength(30).When(c => c.BranchCode != null);
        RuleFor(c => c.OfficerName).MaximumLength(150).When(c => c.OfficerName != null);
        RuleFor(c => c.Phone).MaximumLength(50).When(c => c.Phone != null);
        RuleFor(c => c.Email).MaximumLength(150).EmailAddress().When(c => !string.IsNullOrWhiteSpace(c.Email));
        RuleFor(c => c.CreditLimit).GreaterThanOrEqualTo(0m);
        RuleFor(c => c.PosLimit).GreaterThanOrEqualTo(0m);
        RuleFor(c => c.Notes).MaximumLength(1000).When(c => c.Notes != null);
    }
}
