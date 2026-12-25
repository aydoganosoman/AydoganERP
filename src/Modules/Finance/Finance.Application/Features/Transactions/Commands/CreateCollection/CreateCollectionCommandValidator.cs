using BuildingBlocks.Domain.Common;
using FluentValidation;

namespace Finance.Application.Features.Transactions.Commands.CreateCollection;

public sealed class CreateCollectionCommandValidator : AbstractValidator<CreateCollectionCommand>
{
    public CreateCollectionCommandValidator()
    {
        RuleFor(c => c.AccountId).NotEmpty();
        RuleFor(c => c.CustomerId).NotEmpty();
        RuleFor(c => c.TransactionDate).NotEmpty();
        RuleFor(c => c.PaymentChannel).IsInEnum();
        RuleFor(c => c.Amount).GreaterThan(0);
        RuleFor(c => c.Currency).Must(CurrencyCodes.IsValid).WithMessage("Para birimi 3 harfli ISO 4217 kodu olmalı.");
        RuleFor(c => c.ExchangeRate).GreaterThan(0);
        RuleFor(c => c.DocumentNumber).MaximumLength(50);
        RuleFor(c => c.Description).MaximumLength(500);
        RuleFor(c => c.Pos!.InstallmentCount).InclusiveBetween(1, 36).When(c => c.Pos?.InstallmentCount != null);
        RuleFor(c => c.Pos!.AcquirerId).MaximumLength(16).When(c => c.Pos?.AcquirerId != null);
        RuleFor(c => c.Pos!.ApprovalCode).MaximumLength(32).When(c => c.Pos?.ApprovalCode != null);
        RuleFor(c => c.Pos!.ExternalReference).MaximumLength(64).When(c => c.Pos?.ExternalReference != null);
        RuleForEach(c => c.Allocations).ChildRules(item =>
        {
            item.RuleFor(i => i.InvoiceId).NotEmpty();
            item.RuleFor(i => i.Amount).GreaterThan(0);
        }).When(c => c.Allocations is { Count: > 0 });
    }
}
