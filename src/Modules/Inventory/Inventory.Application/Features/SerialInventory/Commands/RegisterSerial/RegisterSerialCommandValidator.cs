using FluentValidation;

namespace Inventory.Application.Features.SerialInventory.Commands.RegisterSerial;

public class RegisterSerialCommandValidator : AbstractValidator<RegisterSerialCommand>
{
    public RegisterSerialCommandValidator()
    {
        RuleFor(c => c.ProductId).NotEmpty();
        RuleFor(c => c.SerialNumber).NotEmpty().MaximumLength(100);
    }
}
