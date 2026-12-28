using FluentValidation;
using Inventory.Domain.Entities;

namespace Inventory.Application.Features.PriceLists.Commands.UpdatePriceList;

public sealed class UpdatePriceListCommandValidator : AbstractValidator<UpdatePriceListCommand>
{
    public UpdatePriceListCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(PriceList.MaxCodeLength);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(PriceList.MaxNameLength);
        RuleFor(x => x.Currency).NotEmpty().MaximumLength(3);
    }
}
