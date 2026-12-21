using FluentValidation;
using Identity.Domain.Entities;

namespace Identity.Application.Features.Preferences.Common;

internal static class PreferenceValidationExtensions
{
    public static IRuleBuilderOptions<T, string> ValidPreferenceKey<T>(this IRuleBuilder<T, string> ruleBuilder) =>
        ruleBuilder
            .NotEmpty().WithMessage("Tercih anahtarı boş olamaz.")
            .Must(key => !string.IsNullOrWhiteSpace(key) && key.Trim().Length <= UserPreference.MaxKeyLength)
            .WithMessage($"Tercih anahtarı en fazla {UserPreference.MaxKeyLength} karakter olabilir.")
            .Must(UserPreference.IsValidKey)
            .WithMessage("Tercih anahtarı yalnızca harf, rakam, nokta, tire ve alt çizgi içerebilir.");
}
