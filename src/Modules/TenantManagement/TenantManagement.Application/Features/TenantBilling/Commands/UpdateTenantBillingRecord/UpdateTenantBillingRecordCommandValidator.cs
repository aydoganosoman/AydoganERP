using FluentValidation;

namespace TenantManagement.Application.Features.TenantBilling.Commands.UpdateTenantBillingRecord;

public class UpdateTenantBillingRecordCommandValidator : AbstractValidator<UpdateTenantBillingRecordCommand>
{
    public UpdateTenantBillingRecordCommandValidator()
    {
        RuleFor(c => c.PaymentStatus).IsInEnum();
        RuleFor(c => c.InvoiceNumber).MaximumLength(50);
        RuleFor(c => c.Ettn).MaximumLength(50);
        RuleFor(c => c.Notes).MaximumLength(500);
    }
}
