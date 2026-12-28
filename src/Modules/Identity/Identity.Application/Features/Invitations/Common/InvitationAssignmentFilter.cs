using Identity.Application.Abstractions;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;

namespace Identity.Application.Features.Invitations.Common;

internal static class InvitationAssignmentFilter
{
    public static async Task<List<InvitationAssignment>> GetStillValidAsync(
        IIdentityDbContext db,
        ITenantDirectory directory,
        IBranchDirectory branches,
        Invitation invitation,
        CancellationToken cancellationToken)
    {
        var roleIds = invitation.Assignments.Select(a => a.RoleId).ToList();
        var roles = (await db.Roles.Where(r => roleIds.Contains(r.Id)).Select(r => r.Id).ToListAsync(cancellationToken)).ToHashSet();
        var companies = (await directory.GetActiveCompaniesAsync(invitation.TenantId, cancellationToken))
            .Select(c => c.Id)
            .ToHashSet();
        var activeBranches = (await branches.GetActiveBranchesForTenantAsync(invitation.TenantId, cancellationToken))
            .ToDictionary(b => b.Id, b => b.CompanyId);

        return invitation.Assignments
            .Where(a => roles.Contains(a.RoleId)
                && (a.CompanyId == null || companies.Contains(a.CompanyId.Value))
                && (a.BranchId == null || (a.CompanyId.HasValue
                    && activeBranches.TryGetValue(a.BranchId.Value, out var branchCompanyId)
                    && branchCompanyId == a.CompanyId.Value)))
            .ToList();
    }
}
