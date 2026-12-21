using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Identity.Application.Abstractions;
using Identity.Application.Features.Preferences.Common;
using Identity.Application.Features.Preferences.Dtos;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Preferences.Commands.SaveUserPreference;

public class SaveUserPreferenceCommandHandler : ICommandHandler<SaveUserPreferenceCommand, UserPreferenceDto>
{
    private readonly IIdentityDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantContext _tenantContext;

    public SaveUserPreferenceCommandHandler(
        IIdentityDbContext db,
        ICurrentUserService currentUser,
        ITenantContext tenantContext)
    {
        _db = db;
        _currentUser = currentUser;
        _tenantContext = tenantContext;
    }

    public async Task<UserPreferenceDto> Handle(
        SaveUserPreferenceCommand request,
        CancellationToken cancellationToken)
    {
        var (userId, tenantId) = PreferenceHelpers.RequireIdentity(_currentUser, _tenantContext);
        var key = UserPreference.NormalizeAndValidateKey(request.Key);
        var companyId = request.IsGlobal ? null : _tenantContext.CompanyId;
        var jsonValue = request.Value.GetRawText();

        var existing = await _db.UserPreferences
            .FirstOrDefaultAsync(
                p => p.TenantId == tenantId && p.UserId == userId && p.CompanyId == companyId && p.Key == key,
                cancellationToken);

        if (existing is not null)
        {
            existing.UpdateValue(jsonValue);
        }
        else
        {
            existing = UserPreference.Create(tenantId, userId, companyId, key, jsonValue);
            _db.UserPreferences.Add(existing);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return existing.ToDto();
    }
}
