namespace Identity.Application.Features.Auth.Dtos;

public record TenantMembershipDto(Guid TenantId, string TenantName, string Subdomain, bool IsActive);
