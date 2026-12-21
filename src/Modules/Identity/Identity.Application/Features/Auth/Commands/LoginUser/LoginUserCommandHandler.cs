using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Features.Auth.Dtos;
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
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (user is null || !_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            return null;
        }

        var memberships = await _db.TenantUsers
            .AsNoTracking()
            .Where(tu => tu.UserId == user.Id && tu.Status == "Active")
            .OrderBy(tu => tu.Tenant.Name)
            .Select(tu => new TenantMembershipDto(tu.TenantId, tu.Tenant.Name, tu.Tenant.Subdomain, tu.Tenant.IsActive))
            .ToListAsync(cancellationToken);

        var userToken = _tokenService.GenerateUserToken(user);

        return new LoginResponse(
            user.Id,
            user.Email,
            user.IsGlobalSuperAdmin,
            userToken,
            memberships);
    }
}
