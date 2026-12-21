using BuildingBlocks.Application.Messaging;
using Identity.Application.Features.Preferences.Dtos;

namespace Identity.Application.Features.Preferences.Queries.ListUserPreferences;

public record ListUserPreferencesQuery(string? Prefix = null, bool GlobalOnly = false)
    : IQuery<IReadOnlyList<UserPreferenceDto>>;
