using FluentValidation;
using Orders.Domain.Entities;

namespace Orders.Application.Features.Quotes.Commands.CreateQuote;

public sealed class CreateQuoteCommandValidator : AbstractValidator<CreateQuoteCommand>
{
    public CreateQuoteCommandValidator()
    {
        RuleFor(x => x.DocumentNumber).NotEmpty().MaximumLength(Quote.DocumentNumberMaxLength);
        RuleFor(x => x.Direction).IsInEnum();
        RuleFor(x => x.Currency).NotEmpty().Length(3);
        RuleFor(x => x.ExchangeRate).GreaterThan(0);
        RuleFor(x => x)
            .Must(x => (x.CustomerId.HasValue && x.CustomerId.Value != Guid.Empty) || !string.IsNullOrWhiteSpace(x.ProspectName))
            .WithMessage("Cari veya serbest müşteri adı belirtilmelidir.");
        RuleFor(x => x.ProspectName).MaximumLength(Quote.ProspectNameMaxLength);
        RuleFor(x => x.ProspectTaxNumber).MaximumLength(Quote.ProspectTaxNumberMaxLength);
        RuleFor(x => x.ProspectPhone).MaximumLength(Quote.ProspectPhoneMaxLength);
        RuleFor(x => x.ProspectEmail).MaximumLength(Quote.ProspectEmailMaxLength);
        RuleFor(x => x.ProspectAddress).MaximumLength(Quote.ProspectAddressMaxLength);
        RuleFor(x => x.Notes).MaximumLength(Quote.NotesMaxLength);
        RuleFor(x => x.Lines).NotNull();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Description).NotEmpty().MaximumLength(QuoteLine.DescriptionMaxLength);
            line.RuleFor(l => l.ProductCode).MaximumLength(QuoteLine.ProductCodeMaxLength);
            line.RuleFor(l => l.UnitCode).MaximumLength(QuoteLine.UnitCodeMaxLength);
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.DiscountRate).InclusiveBetween(0, 100);
            line.RuleFor(l => l.VatRate).InclusiveBetween(0, 100);
        });
    }
}
