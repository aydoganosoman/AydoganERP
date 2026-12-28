using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using FluentValidation.Results;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Application.Features.Invitations.Common;
using Identity.Application.Features.Invitations.Dtos;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Identity.Application.Features.Invitations.Commands.ApproveInvitation;

public sealed class ApproveInvitationCommandHandler : ICommandHandler<ApproveInvitationCommand, AcceptedInvitationDto>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITenantDirectory _directory;
    private readonly IBranchDirectory _branches;

    public ApproveInvitationCommandHandler(
        IIdentityDbContext db,
        AccessGuard guard,
        IPasswordHasher passwordHasher,
        ITenantDirectory directory,
        IBranchDirectory branches)
    {
        _db = db;
        _guard = guard;
        _passwordHasher = passwordHasher;
        _directory = directory;
        _branches = branches;
    }

    public async Task<AcceptedInvitationDto> Handle(ApproveInvitationCommand request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("user.invite");
        var tenantId = _guard.TenantId;

        Guid userId = default;
        await _db.RunExclusiveAsync(tenantId, async () =>
        {
            var invitation = await _db.Invitations
                .FirstOrDefaultAsync(i => i.Id == request.Id && i.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(Invitation), request.Id);

            if (!invitation.IsUsable)
            {
                throw AccessGuard.Rejected("Id", "Davet geçersiz, iptal edilmiş ya da süresi dolmuş.");
            }

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == invitation.Email, cancellationToken);
            if (user is null)
            {
                if (string.IsNullOrWhiteSpace(request.Password))
                {
                    throw new ValidationException([
                        new ValidationFailure("Password", "Yeni kullanıcı oluşturmak için en az 8 karakterli bir parola gereklidir.")
                    ]);
                }

                user = new User(Guid.NewGuid(), invitation.Email, _passwordHasher.HashPassword(request.Password));
                _db.Users.Add(user);
            }

            userId = user.Id;
            if (await _db.TenantUsers.AnyAsync(tu => tu.TenantId == tenantId && tu.UserId == user.Id, cancellationToken))
            {
                throw AccessGuard.Rejected("Id", "Bu kullanıcı zaten kiracı üyesi.");
            }

            var limit = await _directory.GetUserLimitAsync(tenantId, cancellationToken);
            if (limit.HasValue && await _db.TenantUsers.CountAsync(tu => tu.TenantId == tenantId, cancellationToken) >= limit.Value)
            {
                throw AccessGuard.Rejected("Id", "Kiracının kullanıcı sınırına ulaşıldı; yöneticisiyle görüşün.");
            }

            _db.TenantUsers.Add(new TenantUser(tenantId, user.Id, TenantUserStatus.Active));
            var assignments = await InvitationAssignmentFilter.GetStillValidAsync(
                _db, _directory, _branches, invitation, cancellationToken);
            _db.UserRoles.AddRange(assignments.Select(a => new UserRole(user.Id, a.RoleId, tenantId, a.CompanyId, a.BranchId)));

            invitation.Accept();
            await _db.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        return new AcceptedInvitationDto(userId, tenantId);
    }
}
