using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;

namespace Identity.Application.Access;

public record InvitationDto(Guid Id, string Email, DateTime ExpiresAt, IReadOnlyList<RoleAssignment> Assignments);

/// <summary>The token is shown once here; only its hash is stored.</summary>
public record CreatedInvitationDto(Guid Id, string Email, DateTime ExpiresAt, string Token);

public record InviteUserCommand(string Email, IReadOnlyList<RoleAssignment> Assignments) : IRequest<CreatedInvitationDto>;

public class InviteUserValidator : AbstractValidator<InviteUserCommand>
{
    public InviteUserValidator()
    {
        RuleFor(c => c.Email).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(c => c.Assignments).NotEmpty();
    }
}

public class InviteUserHandler : IRequestHandler<InviteUserCommand, CreatedInvitationDto>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;
    private readonly ITenantDirectory _directory;

    public InviteUserHandler(IIdentityDbContext db, AccessGuard guard, ITenantDirectory directory)
    {
        _db = db;
        _guard = guard;
        _directory = directory;
    }

    public async Task<CreatedInvitationDto> Handle(InviteUserCommand request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("user.invite");
        await _guard.ValidateAssignmentsAsync(request.Assignments, cancellationToken);

        var tenantId = _guard.TenantId;
        var email = Invitation.NormalizeEmail(request.Email);

        if (await _db.TenantUsers.AnyAsync(tu => tu.TenantId == tenantId && tu.User.Email == email, cancellationToken))
        {
            throw AccessGuard.Rejected(nameof(request.Email), "Bu kullanıcı zaten üye.");
        }

        // A new invitation replaces any earlier one for the same address.
        var now = DateTime.UtcNow;
        var open = await _db.Invitations
            .Where(i => i.TenantId == tenantId && i.Email == email && i.AcceptedAt == null && i.RevokedAt == null)
            .ToListAsync(cancellationToken);

        // Members and invitations still waiting for an answer both take up a place.
        var limit = await _directory.GetUserLimitAsync(tenantId, cancellationToken);
        if (limit.HasValue)
        {
            var members = await _db.TenantUsers.CountAsync(tu => tu.TenantId == tenantId, cancellationToken);
            var waiting = await _db.Invitations.CountAsync(i => i.TenantId == tenantId && i.AcceptedAt == null
                && i.RevokedAt == null && i.ExpiresAt > now && i.Email != email, cancellationToken);
            if (members + waiting >= limit.Value)
            {
                throw AccessGuard.Rejected(nameof(request.Email),
                    $"Planınızın kullanıcı sınırına ulaştınız ({limit.Value}). Daha fazla kullanıcı için planınızı yükseltin.");
            }
        }
        open.ForEach(i => i.Revoke());

        var (invitation, token) = Invitation.Create(tenantId, email, _guard.CurrentUserId,
            request.Assignments.Distinct().Select(a => new InvitationAssignment(a.RoleId, a.CompanyId)));

        _db.Invitations.Add(invitation);
        await _db.SaveChangesAsync(cancellationToken);

        return new CreatedInvitationDto(invitation.Id, invitation.Email, invitation.ExpiresAt, token);
    }
}

public record ListInvitationsQuery : IRequest<IReadOnlyList<InvitationDto>>;

public class ListInvitationsHandler : IRequestHandler<ListInvitationsQuery, IReadOnlyList<InvitationDto>>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public ListInvitationsHandler(IIdentityDbContext db, AccessGuard guard)
    {
        _db = db;
        _guard = guard;
    }

    public async Task<IReadOnlyList<InvitationDto>> Handle(ListInvitationsQuery request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("user.read");
        var tenantId = _guard.TenantId;
        var now = DateTime.UtcNow;
        var invitations = await _db.Invitations.AsNoTracking()
            .Where(i => i.TenantId == tenantId && i.AcceptedAt == null && i.RevokedAt == null && i.ExpiresAt > now)
            .OrderBy(i => i.Email)
            .ToListAsync(cancellationToken);

        return invitations.Select(i => new InvitationDto(i.Id, i.Email, i.ExpiresAt,
            i.Assignments.Select(a => new RoleAssignment(a.RoleId, a.CompanyId)).ToList())).ToList();
    }
}

public record RevokeInvitationCommand(Guid Id) : IRequest<bool>;

public class RevokeInvitationHandler : IRequestHandler<RevokeInvitationCommand, bool>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public RevokeInvitationHandler(IIdentityDbContext db, AccessGuard guard)
    {
        _db = db;
        _guard = guard;
    }

    public async Task<bool> Handle(RevokeInvitationCommand request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("user.invite");
        var tenantId = _guard.TenantId;

        var invitation = await _db.Invitations.FirstOrDefaultAsync(i => i.Id == request.Id && i.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Invitation), request.Id);

        invitation.Revoke();
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}

public record AcceptedInvitationDto(Guid UserId, Guid TenantId);

public record AcceptInvitationCommand(string Token, string Password) : IRequest<AcceptedInvitationDto>;

public class AcceptInvitationValidator : AbstractValidator<AcceptInvitationCommand>
{
    public AcceptInvitationValidator()
    {
        RuleFor(c => c.Token).NotEmpty();
        RuleFor(c => c.Password).NotEmpty().MinimumLength(8).MaximumLength(72);
    }
}

public class AcceptInvitationHandler : IRequestHandler<AcceptInvitationCommand, AcceptedInvitationDto>
{
    private readonly IIdentityDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITenantDirectory _directory;

    public AcceptInvitationHandler(IIdentityDbContext db, IPasswordHasher passwordHasher, ITenantDirectory directory)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _directory = directory;
    }

    public async Task<AcceptedInvitationDto> Handle(AcceptInvitationCommand request, CancellationToken cancellationToken)
    {
        var hash = Invitation.HashToken(request.Token);
        var tenantId = await _db.Invitations.Where(i => i.TokenHash == hash).Select(i => (Guid?)i.TenantId)
            .FirstOrDefaultAsync(cancellationToken) ?? throw Invalid();

        Guid userId = default;
        await _db.RunExclusiveAsync(tenantId, async () =>
        {
            // Read again under the lock so that a token can only ever be used once.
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
                // Holding the invitation link must not be enough to join with an existing account.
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
            _db.UserRoles.AddRange(assignments.Select(a => new UserRole(user.Id, a.RoleId, tenantId, a.CompanyId)));

            invitation.Accept();
            await _db.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        return new AcceptedInvitationDto(userId, tenantId);
    }

    /// <summary>Roles and companies can disappear between invitation and acceptance.</summary>
    private async Task<List<InvitationAssignment>> GetStillValidAssignmentsAsync(Invitation invitation, CancellationToken cancellationToken)
    {
        var roleIds = invitation.Assignments.Select(a => a.RoleId).ToList();
        var roles = (await _db.Roles.Where(r => roleIds.Contains(r.Id)).Select(r => r.Id).ToListAsync(cancellationToken)).ToHashSet();
        var companies = (await _directory.GetActiveCompaniesAsync(invitation.TenantId, cancellationToken)).Select(c => c.Id).ToHashSet();

        return invitation.Assignments
            .Where(a => roles.Contains(a.RoleId) && (a.CompanyId == null || companies.Contains(a.CompanyId.Value)))
            .ToList();
    }

    private static Exception Invalid() => AccessGuard.Rejected("Token", "Davet geçersiz ya da süresi dolmuş.");
}
