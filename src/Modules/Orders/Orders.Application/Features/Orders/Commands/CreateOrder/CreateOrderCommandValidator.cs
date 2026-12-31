using FluentValidation;
using Orders.Domain.Entities;

namespace Orders.Application.Features.Orders.Commands.CreateOrder;

public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.DocumentNumber).NotEmpty().MaximumLength(Order.DocumentNumberMaxLength);
        RuleFor(x => x.Direction).IsInEnum();
        RuleFor(x => x.SourceChannel).IsInEnum();
        RuleFor(x => x.Currency).NotEmpty().Length(3);
        RuleFor(x => x.ExchangeRate).GreaterThan(0);
        RuleFor(x => x)
            .Must(x => (x.CustomerId.HasValue && x.CustomerId.Value != Guid.Empty) || !string.IsNullOrWhiteSpace(x.ProspectName))
            .WithMessage("Cari veya serbest müşteri adı belirtilmelidir.");
        RuleFor(x => x.ProspectName).MaximumLength(Order.ProspectNameMaxLength);
        RuleFor(x => x.ProspectTaxNumber).MaximumLength(Order.ProspectTaxNumberMaxLength);
        RuleFor(x => x.ProspectPhone).MaximumLength(Order.ProspectPhoneMaxLength);
        RuleFor(x => x.ProspectEmail).MaximumLength(Order.ProspectEmailMaxLength);
        RuleFor(x => x.ProspectAddress).MaximumLength(Order.ProspectAddressMaxLength);
        RuleFor(x => x.ExternalOrderId).MaximumLength(Order.ExternalOrderIdMaxLength);
        RuleFor(x => x.ExternalOrderNumber).MaximumLength(Order.ExternalOrderNumberMaxLength);
        RuleFor(x => x.CargoCompany).MaximumLength(Order.CargoCompanyMaxLength);
        RuleFor(x => x.CargoTrackingNumber).MaximumLength(Order.CargoTrackingNumberMaxLength);
        RuleFor(x => x.ShippingAddress).MaximumLength(Order.ShippingAddressMaxLength);
        RuleFor(x => x.Notes).MaximumLength(Order.NotesMaxLength);
        RuleFor(x => x.Lines).NotNull();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Description).NotEmpty().MaximumLength(OrderLine.DescriptionMaxLength);
            line.RuleFor(l => l.ProductCode).MaximumLength(OrderLine.ProductCodeMaxLength);
            line.RuleFor(l => l.UnitCode).MaximumLength(OrderLine.UnitCodeMaxLength);
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.DiscountRate).InclusiveBetween(0, 100);
            line.RuleFor(l => l.VatRate).InclusiveBetween(0, 100);
        });
    }
}
