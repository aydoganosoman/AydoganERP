using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Application.Features.Auth.Commands.ExchangeTenantToken;
using Identity.Application.Features.Auth.Dtos;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Auth.Commands.RefreshToken;

public class RefreshTokenCommandHandler : ICommandHandler<RefreshTokenCommand, RefreshTokenResult>
{
    private readonly IIdentityDbContext _db;
    private readonly IJwtTokenService _tokenService;
    private readonly TenantTokenIssuer _tenantTokenIssuer;

    public RefreshTokenCommandHandler(
        IIdentityDbContext db,
        IJwtTokenService tokenService,
        TenantTokenIssuer tenantTokenIssuer)
    {
        _db = db;
        _tokenService = tokenService;
        _tenantTokenIssuer = tenantTokenIssuer;
    }

    public async Task<RefreshTokenResult> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return new RefreshTokenResult(RefreshTokenOutcome.InvalidToken);
        }

        var ip = ClientDeviceParser.NormalizeIp(request.IpAddress);
        var userAgent = ClientDeviceParser.NormalizeUserAgent(request.UserAgent);
        var device = ClientDeviceParser.ResolveDeviceName(request.DeviceName, userAgent);
        var now = DateTime.UtcNow;

        var tokenHash = Domain.Entities.RefreshToken.HashToken(request.RefreshToken);
        var existing = await _db.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (existing is null)
        {
            return new RefreshTokenResult(RefreshTokenOutcome.InvalidToken);
        }

        if (existing.IsRevoked)
        {
            // Reuse detection: revoke all unrevoked tokens in this family.
            var familyTokens = await _db.RefreshTokens
                .Where(rt => rt.FamilyId == existing.FamilyId && rt.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var token in familyTokens)
            {
                token.Revoke("ReuseDetected", ip, now);
            }

            if (familyTokens.Count > 0)
            {
                await _db.SaveChangesAsync(cancellationToken);
            }

            return new RefreshTokenResult(RefreshTokenOutcome.TokenReused);
        }

        if (now >= existing.ExpiresAt)
        {
            return new RefreshTokenResult(RefreshTokenOutcome.InvalidToken);
        }

        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == existing.UserId, cancellationToken);

        if (user is null)
        {
            return new RefreshTokenResult(RefreshTokenOutcome.UserNotFound);
        }

        var effectiveDevice = device ?? existing.DeviceName;
        var effectiveUserAgent = userAgent ?? existing.UserAgent;

        var (replacement, plainRefreshToken) = Domain.Entities.RefreshToken.Create(
            user.Id,
            _tokenService.RefreshTokenLifetime,
            ip ?? existing.LastUsedByIp ?? existing.CreatedByIp,
            effectiveDevice,
            effectiveUserAgent,
            familyId: existing.FamilyId,
            utcNow: now);

        existing.Rotate(replacement.Id, ip, now);
        _db.RefreshTokens.Add(replacement);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new RefreshTokenResult(RefreshTokenOutcome.InvalidToken);
        }

        var memberships = await _db.TenantUsers
            .AsNoTracking()
            .Where(tu => tu.UserId == user.Id && tu.Status == TenantUserStatus.Active)
            .OrderBy(tu => tu.Tenant.Name)
            .Select(tu => new TenantMembershipDto(tu.TenantId, tu.Tenant.Name, tu.Tenant.Subdomain, tu.Tenant.IsActive))
            .ToListAsync(cancellationToken);

        var userToken = _tokenService.GenerateUserToken(user);
        var userTokenExpiresAt = now.Add(_tokenService.UserTokenLifetime);

        TokenExchangeResponse? tenantAccess = null;
        string? tenantDenialCode = null;
        string? tenantDenialMessage = null;

        if (request.TenantId.HasValue)
        {
            var exchange = await _tenantTokenIssuer.IssueAsync(
                user,
                request.TenantId.Value,
                request.CompanyId,
                request.BranchId,
                request.AllBranches,
                cancellationToken);

            switch (exchange.Outcome)
            {
                case ExchangeTenantTokenOutcome.Success:
                    tenantAccess = exchange.Response;
                    break;
                case ExchangeTenantTokenOutcome.TenantDenied:
                    tenantDenialCode = exchange.DenialCode ?? TenantSuspended.Code;
                    tenantDenialMessage = exchange.Error ?? TenantSuspended.Message;
                    break;
                case ExchangeTenantTokenOutcome.Forbid:
                case ExchangeTenantTokenOutcome.BadRequest:
                    tenantDenialCode = "tenant_access_revoked";
                    tenantDenialMessage = exchange.Error ?? "Bu kiracı veya firmaya erişim yetkiniz artık bulunmuyor.";
                    break;
            }
        }

        return new RefreshTokenResult(
            RefreshTokenOutcome.Success,
            new RefreshTokenResponse(
                user.Id,
                user.Email,
                user.IsGlobalSuperAdmin,
                userToken,
                userTokenExpiresAt,
                plainRefreshToken,
                replacement.ExpiresAt,
                memberships,
                tenantAccess,
                tenantDenialCode,
                tenantDenialMessage));
    }
}
