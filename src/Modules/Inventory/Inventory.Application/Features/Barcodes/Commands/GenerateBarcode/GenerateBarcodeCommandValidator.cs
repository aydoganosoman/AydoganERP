using FluentValidation;

namespace Inventory.Application.Features.Barcodes.Commands.GenerateBarcode;

public class GenerateBarcodeCommandValidator : AbstractValidator<GenerateBarcodeCommand>
{
    public GenerateBarcodeCommandValidator()
    {
        RuleFor(q => q.Type).IsInEnum();
        RuleFor(q => q.CartonIndicator).InclusiveBetween(0, 9);
        RuleFor(q => q.Prefix).MaximumLength(20).When(q => q.Prefix != null);
    }
}
