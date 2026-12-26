using System.Security.Claims;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Infrastructure.Security;

namespace AydoganERP.WebAPI.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string Ip => _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? string.Empty;

    public string UserEmail => User?.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

    public Guid? UserId => Guid.TryParse(User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public bool IsSuperAdmin => User?.HasClaim(EndpointAuthorizationExtensions.SuperAdminClaimType, "true") == true;

    public IReadOnlySet<string> Permissions =>
        User?.FindAll(EndpointAuthorizationExtensions.PermissionClaimType).Select(c => c.Value).ToHashSet() ?? new HashSet<string>();

    public IReadOnlySet<string> TenantPermissions =>
        User?.FindAll(EndpointAuthorizationExtensions.TenantPermissionClaimType).Select(c => c.Value).ToHashSet() ?? new HashSet<string>();

    public bool CanAccessAllBranches =>
        IsSuperAdmin || User?.HasClaim("can_access_all_branches", "true") == true;

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;
}
