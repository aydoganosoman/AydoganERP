using BuildingBlocks.Domain.Common;
using FluentValidation;

namespace Finance.Application.Features.CheckNotes.Commands.CreateCheckNote;

public sealed class CreateCheckNoteCommandValidator : AbstractValidator<CreateCheckNoteCommand>
{
    public CreateCheckNoteCommandValidator()
    {
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.Direction).IsInEnum();
        RuleFor(c => c.DocumentNumber).NotEmpty().MaximumLength(50);
        RuleFor(c => c.CustomerId).NotEmpty();
        RuleFor(c => c.IssueDate).NotEmpty();
        RuleFor(c => c.DueDate).NotEmpty().GreaterThanOrEqualTo(c => c.IssueDate.Date)
            .WithMessage("Vade tarihi düzenleme tarihinden önce olamaz.");
        RuleFor(c => c.Amount).GreaterThan(0);
        RuleFor(c => c.Currency).Must(CurrencyCodes.IsValid).WithMessage("Para birimi 3 harfli ISO 4217 kodu olmalı.");
        RuleFor(c => c.ExchangeRate).GreaterThan(0);
        RuleFor(c => c.PortfolioNumber).MaximumLength(50);
        RuleFor(c => c.BankCode).MaximumLength(10);
        RuleFor(c => c.BankName).MaximumLength(100);
        RuleFor(c => c.BranchName).MaximumLength(100);
        RuleFor(c => c.DrawerName).MaximumLength(200);
        RuleFor(c => c.Notes).MaximumLength(1000);
    }
}
