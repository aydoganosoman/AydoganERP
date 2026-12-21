using BuildingBlocks.Application.Messaging;

namespace TenantManagement.Application.Features.Tenants.Commands.SetTenantActive;

/// <summary>Suspends or reactivates a tenant. A suspended tenant's users can neither get nor use a tenant token.</summary>
public record SetTenantActiveCommand(Guid Id, bool IsActive, string? Reason = null) : ICommand<bool>;
