using System.Text.Json;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Interfaces;
using Identity.Application.Features.Preferences.Dtos;
using Identity.Domain.Entities;

namespace Identity.Application.Features.Preferences.Common;

internal static class PreferenceHelpers
{
    public static (Guid UserId, Guid TenantId) RequireIdentity(
        ICurrentUserService currentUser,
        ITenantContext tenantContext)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenAccessException();
        var tenantId = tenantContext.TenantId ?? throw new ForbiddenAccessException();
        return (userId, tenantId);
    }

    public static UserPreferenceDto ToDto(this UserPreference entity)
    {
        using var doc = JsonDocument.Parse(entity.Value);
        return new UserPreferenceDto(
            entity.Key,
            doc.RootElement.Clone(),
            entity.CompanyId is null,
            entity.UpdatedAt);
    }
}
