using FluentValidation;
using Identity.Application.Features.Preferences.Common;

namespace Identity.Application.Features.Preferences.Commands.DeleteUserPreference;

public class DeleteUserPreferenceCommandValidator : AbstractValidator<DeleteUserPreferenceCommand>
{
    public DeleteUserPreferenceCommandValidator()
    {
        RuleFor(c => c.Key).ValidPreferenceKey();
    }
}
