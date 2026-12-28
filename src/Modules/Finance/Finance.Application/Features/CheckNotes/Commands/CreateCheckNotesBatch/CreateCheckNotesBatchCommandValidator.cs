using BuildingBlocks.Domain.Common;
using FluentValidation;

namespace Finance.Application.Features.CheckNotes.Commands.CreateCheckNotesBatch;

public sealed class CreateCheckNotesBatchCommandValidator : AbstractValidator<CreateCheckNotesBatchCommand>
{
    public CreateCheckNotesBatchCommandValidator()
    {
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.Direction).IsInEnum();
        RuleFor(c => c.CustomerId).NotEmpty();
        RuleFor(c => c.IssueDate).NotEmpty();
        RuleFor(c => c.Currency).Must(CurrencyCodes.IsValid).WithMessage("Para birimi 3 harfli ISO 4217 kodu olmalı.");
        RuleFor(c => c.ExchangeRate).GreaterThan(0);
        RuleFor(c => c.BankCode).MaximumLength(10);
        RuleFor(c => c.BankName).MaximumLength(100);
        RuleFor(c => c.BranchName).MaximumLength(100);
        RuleFor(c => c.DrawerName).MaximumLength(200);

        RuleFor(c => c.Items)
            .NotNull()
            .Must(items => items is { Count: >= 2 and <= 60 })
            .WithMessage("Seri çek/senet girişinde en az 2, en fazla 60 satır gönderilebilir.");

        RuleFor(c => c.Items)
            .Must(items => items is null || items
                .Where(i => !string.IsNullOrWhiteSpace(i.DocumentNumber))
                .Select(i => i.DocumentNumber.Trim().ToUpperInvariant())
                .Distinct()
                .Count() == items.Count(i => !string.IsNullOrWhiteSpace(i.DocumentNumber)))
            .WithMessage("Aynı seri içinde mükerrer çek/senet numarası bulunamaz.");

        RuleForEach(c => c.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.DocumentNumber).NotEmpty().MaximumLength(50);
            item.RuleFor(i => i.Amount).GreaterThan(0);
            item.RuleFor(i => i.PortfolioNumber).MaximumLength(50);
            item.RuleFor(i => i.Notes).MaximumLength(1000);
        });

        RuleFor(c => c)
            .Must(c => c.Items is null || c.Items.All(i => i.DueDate != default && i.DueDate.Date >= c.IssueDate.Date))
            .WithMessage("Tüm satırlarda vade tarihi zorunludur ve düzenleme tarihinden önce olamaz.");
    }
}
