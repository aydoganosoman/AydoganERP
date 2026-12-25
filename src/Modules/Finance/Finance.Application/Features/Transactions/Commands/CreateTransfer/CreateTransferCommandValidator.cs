using BuildingBlocks.Domain.Common;
using FluentValidation;

namespace Finance.Application.Features.Transactions.Commands.CreateTransfer;

public sealed class CreateTransferCommandValidator : AbstractValidator<CreateTransferCommand>
{
    public CreateTransferCommandValidator()
    {
        RuleFor(c => c.SourceAccountId).NotEmpty();
        RuleFor(c => c.TargetAccountId).NotEmpty()
            .NotEqual(c => c.SourceAccountId).WithMessage("Kaynak ve hedef hesap aynı olamaz.");
        RuleFor(c => c.TransactionDate).NotEmpty();
        RuleFor(c => c.SourceAmount).GreaterThan(0);
        RuleFor(c => c.SourceCurrency).Must(CurrencyCodes.IsValid).WithMessage("Para birimi 3 harfli ISO 4217 kodu olmalı.");
        RuleFor(c => c.SourceExchangeRate).GreaterThan(0);
        RuleFor(c => c.TargetAmount).GreaterThan(0).When(c => c.TargetAmount.HasValue);
        RuleFor(c => c.TargetCurrency).Must(CurrencyCodes.IsValid).When(c => !string.IsNullOrWhiteSpace(c.TargetCurrency))
            .WithMessage("Hedef para birimi 3 harfli ISO 4217 kodu olmalı.");
        RuleFor(c => c.TargetExchangeRate).GreaterThan(0).When(c => c.TargetExchangeRate.HasValue);
        RuleFor(c => c.DocumentNumber).MaximumLength(50);
        RuleFor(c => c.Description).MaximumLength(500);
    }
}
