using FluentValidation;
using Orders.Application.Features.Orders.Common;

namespace Orders.Application.Features.Orders.Commands.ConvertOrdersToDespatch;

public sealed class ConvertOrdersToDespatchCommandValidator : AbstractValidator<ConvertOrdersToDespatchCommand>
{
    public ConvertOrdersToDespatchCommandValidator()
    {
        RuleFor(x => x.OrderIds)
            .NotEmpty().WithMessage("En az bir sipariş seçilmelidir.")
            .Must(ids => ids.Where(id => id != Guid.Empty).Distinct().Count() is >= 1 and <= OrderConversionHelpers.MaxOrdersPerConversion)
            .WithMessage($"Tek seferde 1 ile {OrderConversionHelpers.MaxOrdersPerConversion} arasında benzersiz sipariş dönüştürülebilir.");

        RuleFor(x => x.Notes).MaximumLength(1000).WithMessage("Notlar en fazla 1000 karakter olabilir.");
    }
}
