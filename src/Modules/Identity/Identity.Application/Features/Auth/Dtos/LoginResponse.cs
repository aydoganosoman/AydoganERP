namespace Identity.Application.Features.Auth.Dtos;

public record LoginResponse(
    Guid UserId,
    string Email,
    bool IsGlobalSuperAdmin,
    string UserToken,
    List<TenantMembershipDto> TenantMemberships,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    DateTime UserTokenExpiresAt);
