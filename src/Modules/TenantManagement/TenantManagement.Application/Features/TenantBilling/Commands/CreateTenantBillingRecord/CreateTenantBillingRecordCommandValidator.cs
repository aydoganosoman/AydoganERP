using BuildingBlocks.Domain.Common;
using FluentValidation;

namespace TenantManagement.Application.Features.TenantBilling.Commands.CreateTenantBillingRecord;

public class CreateTenantBillingRecordCommandValidator : AbstractValidator<CreateTenantBillingRecordCommand>
{
    public CreateTenantBillingRecordCommandValidator()
    {
        RuleFor(c => c.PeriodEnd)
            .GreaterThanOrEqualTo(c => c.PeriodStart)
            .WithMessage("Dönem bitiş tarihi başlangıç tarihinden önce olamaz.");
        RuleFor(c => c.Amount).GreaterThanOrEqualTo(0);
        RuleFor(c => c.VatRate).InclusiveBetween(0, 100);
        RuleFor(c => c.Currency).Must(CurrencyCodes.IsValid).WithMessage("Para birimi 3 harfli ISO 4217 kodu olmalı.");
        RuleFor(c => c.PaymentStatus).IsInEnum();
        RuleFor(c => c.PaymentMethod).IsInEnum();
        RuleFor(c => c.InvoiceNumber).MaximumLength(50);
        RuleFor(c => c.Ettn).MaximumLength(50);
        RuleFor(c => c.Notes).MaximumLength(500);
    }
}
