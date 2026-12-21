using BuildingBlocks.Application.Messaging;

namespace Identity.Application.Features.Preferences.Commands.DeleteUserPreference;

public record DeleteUserPreferenceCommand(string Key, bool IsGlobal = false) : ICommand<bool>;
