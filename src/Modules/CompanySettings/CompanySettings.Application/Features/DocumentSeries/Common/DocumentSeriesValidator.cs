using FluentValidation;

namespace CompanySettings.Application.Features.DocumentSeries.Common;

public abstract class DocumentSeriesValidator<T> : AbstractValidator<T>
{
    protected void ValidatePrefix(Func<T, string> prefix) =>
        RuleFor(c => prefix(c))
            .Matches("^[A-Za-z0-9]{3}$").WithMessage("Seri öneki tam olarak üç harf ya da rakam olmalı.")
            .OverridePropertyName("Prefix");
}
