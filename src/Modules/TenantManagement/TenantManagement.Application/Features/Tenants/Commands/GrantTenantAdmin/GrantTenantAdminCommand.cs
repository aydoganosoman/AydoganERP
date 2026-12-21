using BuildingBlocks.Application.Messaging;
using TenantManagement.Contracts;

namespace TenantManagement.Application.Features.Tenants.Commands.GrantTenantAdmin;

/// <summary>Makes an address a TenantAdmin: for a second administrator, or a new link when one was lost.</summary>
public record GrantTenantAdminCommand(Guid TenantId, string Email) : ICommand<TenantAdminGrant>;
