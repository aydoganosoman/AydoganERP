namespace Identity.Application.Features.Auth.Dtos;

public record RefreshTokenResponse(
    Guid UserId,
    string Email,
    bool IsGlobalSuperAdmin,
    string UserToken,
    DateTime UserTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    List<TenantMembershipDto> TenantMemberships,
    TokenExchangeResponse? TenantAccess = null,
    string? TenantDenialCode = null,
    string? TenantDenialMessage = null);
