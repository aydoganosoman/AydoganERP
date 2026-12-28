using BuildingBlocks.Application.Common.Email;
using TenantManagement.Contracts;

namespace TenantManagement.Application.Features.Tenants.Common;

/// <summary>Builds the Turkish HTML and plain-text welcome email sent when a tenant is created.</summary>
public interface ITenantWelcomeEmailBuilder
{
    EmailMessage Build(
        string tenantName,
        string subdomain,
        string? customDomain,
        string plan,
        TenantAdminGrant admin);
}
