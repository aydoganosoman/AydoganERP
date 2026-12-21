using System.Text.Json;

namespace Identity.Application.Features.Preferences.Dtos;

public record UserPreferenceDto(string Key, JsonElement Value, bool IsGlobal, DateTime UpdatedAt);
