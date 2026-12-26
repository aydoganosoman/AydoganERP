using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Application.Features.Invitations.Dtos;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;

namespace Identity.Application.Features.Invitations.Commands.AcceptInvitation;

public class AcceptInvitationCommandHandler : ICommandHandler<AcceptInvitationCommand, AcceptedInvitationDto>
{
    private readonly IIdentityDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITenantDirectory _directory;
    private readonly IBranchDirectory _branches;

    public AcceptInvitationCommandHandler(
        IIdentityDbContext db,
        IPasswordHasher passwordHasher,
        ITenantDirectory directory,
        IBranchDirectory branches)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _directory = directory;
        _branches = branches;
    }

    public async Task<AcceptedInvitationDto> Handle(AcceptInvitationCommand request, CancellationToken cancellationToken)
    {
        var hash = Invitation.HashToken(request.Token);
        var tenantId = await _db.Invitations.Where(i => i.TokenHash == hash).Select(i => (Guid?)i.TenantId)
            .FirstOrDefaultAsync(cancellationToken) ?? throw Invalid();

        Guid userId = default;
        await _db.RunExclusiveAsync(tenantId, async () =>
        {
            var invitation = await _db.Invitations.FirstAsync(i => i.TokenHash == hash, cancellationToken);
            if (!invitation.IsUsable)
            {
                throw Invalid();
            }

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == invitation.Email, cancellationToken);
            if (user == null)
            {
                user = new User(Guid.NewGuid(), invitation.Email, _passwordHasher.HashPassword(request.Password));
                _db.Users.Add(user);
            }
            else if (!_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
            {
                throw Invalid();
            }

            userId = user.Id;
            if (await _db.TenantUsers.AnyAsync(tu => tu.TenantId == tenantId && tu.UserId == user.Id, cancellationToken))
            {
                throw Invalid();
            }

            var limit = await _directory.GetUserLimitAsync(tenantId, cancellationToken);
            if (limit.HasValue && await _db.TenantUsers.CountAsync(tu => tu.TenantId == tenantId, cancellationToken) >= limit.Value)
            {
                throw AccessGuard.Rejected("Token", "Kiracının kullanıcı sınırına ulaşıldı; yöneticisiyle görüşün.");
            }

            _db.TenantUsers.Add(new TenantUser(tenantId, user.Id, TenantUserStatus.Active));
            var assignments = await GetStillValidAssignmentsAsync(invitation, cancellationToken);
            _db.UserRoles.AddRange(assignments.Select(a => new UserRole(user.Id, a.RoleId, tenantId, a.CompanyId, a.BranchId)));

            invitation.Accept();
            await _db.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        return new AcceptedInvitationDto(userId, tenantId);
    }

    private async Task<List<InvitationAssignment>> GetStillValidAssignmentsAsync(Invitation invitation, CancellationToken cancellationToken)
    {
        var roleIds = invitation.Assignments.Select(a => a.RoleId).ToList();
        var roles = (await _db.Roles.Where(r => roleIds.Contains(r.Id)).Select(r => r.Id).ToListAsync(cancellationToken)).ToHashSet();
        var companies = (await _directory.GetActiveCompaniesAsync(invitation.TenantId, cancellationToken)).Select(c => c.Id).ToHashSet();
        var activeBranches = (await _branches.GetActiveBranchesForTenantAsync(invitation.TenantId, cancellationToken))
            .ToDictionary(b => b.Id, b => b.CompanyId);

        return invitation.Assignments
            .Where(a => roles.Contains(a.RoleId)
                && (a.CompanyId == null || companies.Contains(a.CompanyId.Value))
                && (a.BranchId == null || (a.CompanyId.HasValue
                    && activeBranches.TryGetValue(a.BranchId.Value, out var branchCompanyId)
                    && branchCompanyId == a.CompanyId.Value)))
            .ToList();
    }

    private static Exception Invalid() => AccessGuard.Rejected("Token", "Davet geçersiz ya da süresi dolmuş.");
}
