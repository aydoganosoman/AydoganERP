using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Application.Features.Auth.Dtos;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Auth.Commands.LoginUser;

public class LoginUserCommandHandler : ICommandHandler<LoginUserCommand, LoginResponse?>
{
    private readonly IIdentityDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _tokenService;

    public LoginUserCommandHandler(
        IIdentityDbContext db,
        IPasswordHasher passwordHasher,
        IJwtTokenService tokenService)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<LoginResponse?> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.ToLowerInvariant().Trim();
        var ip = ClientDeviceParser.NormalizeIp(request.IpAddress);
        var userAgent = ClientDeviceParser.NormalizeUserAgent(request.UserAgent);
        var device = ClientDeviceParser.ResolveDeviceName(request.DeviceName, userAgent);
        var now = DateTime.UtcNow;

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (user is null)
        {
            _db.UserLoginHistories.Add(UserLoginHistory.Failed(null, email, "UserNotFound", now, ip, device, userAgent));
            await _db.SaveChangesAsync(cancellationToken);
            return null;
        }

        if (!_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            _db.UserLoginHistories.Add(UserLoginHistory.Failed(user.Id, user.Email, "InvalidCredentials", now, ip, device, userAgent));
            await _db.SaveChangesAsync(cancellationToken);
            return null;
        }

        var memberships = await _db.TenantUsers
            .AsNoTracking()
            .Where(tu => tu.UserId == user.Id && tu.Status == TenantUserStatus.Active)
            .OrderBy(tu => tu.Tenant.Name)
            .Select(tu => new TenantMembershipDto(tu.TenantId, tu.Tenant.Name, tu.Tenant.Subdomain, tu.Tenant.IsActive))
            .ToListAsync(cancellationToken);

        var (refreshTokenEntity, plainRefreshToken) = Domain.Entities.RefreshToken.Create(
            user.Id,
            _tokenService.RefreshTokenLifetime,
            ip,
            device,
            userAgent,
            utcNow: now);

        user.RecordLogin(now, ip, device, userAgent);
        _db.RefreshTokens.Add(refreshTokenEntity);
        _db.UserLoginHistories.Add(UserLoginHistory.Succeeded(
            user.Id,
            user.Email,
            now,
            ip,
            device,
            userAgent,
            refreshTokenEntity.Id));

        await _db.SaveChangesAsync(cancellationToken);

        var userToken = _tokenService.GenerateUserToken(user);
        var userTokenExpiresAt = now.Add(_tokenService.UserTokenLifetime);

        return new LoginResponse(
            user.Id,
            user.Email,
            user.IsGlobalSuperAdmin,
            userToken,
            memberships,
            plainRefreshToken,
            refreshTokenEntity.ExpiresAt,
            userTokenExpiresAt);
    }
}
