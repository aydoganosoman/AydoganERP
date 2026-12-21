using System.Text;
using System.Text.Json;
using FluentValidation;
using Identity.Application.Features.Preferences.Common;
using Identity.Domain.Entities;

namespace Identity.Application.Features.Preferences.Commands.SaveUserPreference;

public class SaveUserPreferenceCommandValidator : AbstractValidator<SaveUserPreferenceCommand>
{
    public SaveUserPreferenceCommandValidator()
    {
        RuleFor(c => c.Key).ValidPreferenceKey();

        RuleFor(c => c.Value)
            .Must(v => v.ValueKind != JsonValueKind.Undefined)
            .WithMessage("Tercih değeri boş olamaz.")
            .Must(v => v.ValueKind == JsonValueKind.Undefined || Encoding.UTF8.GetByteCount(v.GetRawText()) <= UserPreference.MaxValueBytes)
            .WithMessage("Tercih değeri 64 KB sınırını aşamaz.");
    }
}
