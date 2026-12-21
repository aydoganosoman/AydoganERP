using System.Text.Json;
using BuildingBlocks.Application.Messaging;
using Identity.Application.Features.Preferences.Dtos;

namespace Identity.Application.Features.Preferences.Commands.SaveUserPreference;

public record SaveUserPreferenceCommand(string Key, JsonElement Value, bool IsGlobal = false)
    : ICommand<UserPreferenceDto>;
