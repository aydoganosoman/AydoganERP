using FluentValidation;

namespace CompanySettings.Application.Features.CodeCounters.Commands.UpsertCodeCounters;

public sealed class UpsertCodeCountersCommandValidator : AbstractValidator<UpsertCodeCountersCommand>
{
    public UpsertCodeCountersCommandValidator()
    {
        RuleFor(c => c.Counters).NotEmpty();
        RuleFor(c => c.Counters)
            .Must(items => items is null || items.Select(i => i.CounterType).Distinct().Count() == items.Count)
            .WithMessage("Aynı sayaç türü birden fazla kez gönderilemez.");
        RuleForEach(c => c.Counters).ChildRules(item =>
        {
            item.RuleFor(i => i.CounterType).IsInEnum();
            item.RuleFor(i => i.Prefix).NotEmpty().MaximumLength(20)
                .Matches("^[A-Za-z0-9\\-_./]{1,20}$")
                .WithMessage("Ön ek yalnızca harf, rakam, '-', '_', '.' veya '/' içerebilir.");
            item.RuleFor(i => i.DigitLength).InclusiveBetween(1, 12);
            item.RuleFor(i => i.LastNumber).GreaterThanOrEqualTo(0);
        });
    }
}
