using FluentValidation;
using Inventory.Domain.Entities;

namespace Inventory.Application.Features.PriceLists.Commands.CreatePriceList;

public sealed class CreatePriceListCommandValidator : AbstractValidator<CreatePriceListCommand>
{
    public CreatePriceListCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(PriceList.MaxCodeLength);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(PriceList.MaxNameLength);
        RuleFor(x => x.Currency).NotEmpty().MaximumLength(3);
    }
}
