using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Identity.Domain.Entities;
using Identity.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TenantManagement.Contracts;

namespace Identity.Infrastructure.Services;

public class TenantAdminOnboarding : ITenantAdminOnboarding
{
    private readonly IdentityDbContext _db;
    private readonly ITenantProvisioningService _tenants;

    public TenantAdminOnboarding(IdentityDbContext db, ITenantProvisioningService tenants)
    {
        _db = db;
        _tenants = tenants;
    }

    public async Task<OnboardedTenant?> CreateTenantAsync(NewTenant tenant, string adminEmail, Guid invitedByUserId,
        CancellationToken cancellationToken = default)
    {
        var email = Invitation.NormalizeEmail(adminEmail);
        var existing = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        // Tenant, role, membership or invitation, and the event commit together or not at all.
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var tenantId = await _tenants.CreateTenantAsync(tenant with { OwnerUserId = existing?.Id },
            transaction.GetDbTransaction(), cancellationToken);
        if (tenantId is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }

        // TenantCreatedConsumer finds all of this in place when the event arrives and adds nothing twice.
        var grant = await GrantAsync(tenantId.Value, email, existing, invitedByUserId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new OnboardedTenant(tenantId.Value, grant);
    }

    public async Task<TenantAdminGrant> GrantAdminAsync(Guid tenantId, string adminEmail, Guid invitedByUserId,
        CancellationToken cancellationToken = default)
    {
        var email = Invitation.NormalizeEmail(adminEmail);
        TenantAdminGrant grant = null!;

        // The same lock as the tenant's own access changes, so two grants cannot race.
        await _db.RunExclusiveAsync(tenantId, async () =>
        {
            var existing = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
            grant = await GrantAsync(tenantId, email, existing, invitedByUserId, cancellationToken);
        }, cancellationToken);

        return grant;
    }

    private async Task<TenantAdminGrant> GrantAsync(Guid tenantId, string email, User? existing, Guid invitedByUserId,
        CancellationToken cancellationToken)
    {
        var role = await TenantAdminRole.EnsureAsync(_db, tenantId, cancellationToken);

        // A new invitation replaces any open one for the address, and an account that joins needs none.
        var open = await _db.Invitations
            .Where(i => i.TenantId == tenantId && i.Email == email && i.AcceptedAt == null && i.RevokedAt == null)
            .ToListAsync(cancellationToken);
        open.ForEach(i => i.Revoke());

        if (existing != null)
        {
            if (!await _db.TenantUsers.AnyAsync(tu => tu.TenantId == tenantId && tu.UserId == existing.Id, cancellationToken))
            {
                _db.TenantUsers.Add(new TenantUser(tenantId, existing.Id, TenantUserStatus.Active));
            }

            if (!await _db.UserRoles.AnyAsync(ur => ur.TenantId == tenantId && ur.UserId == existing.Id && ur.RoleId == role.Id
                    && ur.CompanyId == null, cancellationToken))
            {
                _db.UserRoles.Add(new UserRole(existing.Id, role.Id, tenantId));
            }

            await _db.SaveChangesAsync(cancellationToken);
            return new TenantAdminGrant(email, AddedExistingUser: true, InvitationToken: null, InvitationExpiresAt: null);
        }

        var (invitation, token) = Invitation.Create(tenantId, email, invitedByUserId, [new InvitationAssignment(role.Id, null)]);
        _db.Invitations.Add(invitation);
        await _db.SaveChangesAsync(cancellationToken);

        return new TenantAdminGrant(email, AddedExistingUser: false, token, invitation.ExpiresAt);
    }
}
