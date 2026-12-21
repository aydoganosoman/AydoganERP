using BuildingBlocks.Application.Messaging;

namespace TenantManagement.Application.Features.Tenants.Commands.ChangeTenantUserLimit;

/// <summary>Replaces the plan's user limit by hand. Null follows the plan again; 0 means no limit.</summary>
public record ChangeTenantUserLimitCommand(Guid Id, int? Limit) : ICommand<int?>;
