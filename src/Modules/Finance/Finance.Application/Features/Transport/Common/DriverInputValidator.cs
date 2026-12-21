using Finance.Domain.Entities;
using FluentValidation;

namespace Finance.Application.Features.Transport.Common;

public abstract class DriverInputValidator<T> : AbstractValidator<T>
    where T : IDriverInput
{
    protected DriverInputValidator()
    {
        RuleFor(c => c.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(c => c.LastName).NotEmpty().MaximumLength(100);
        RuleFor(c => c.IdNumber)
            .NotEmpty()
            .Must(id => Tckn.IsValid(id?.Trim()))
            .WithMessage("Şoförün T.C. kimlik numarası geçerli değil.");
        RuleFor(c => c.Phone).MaximumLength(50);
    }
}
