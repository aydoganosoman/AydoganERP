using BuildingBlocks.Application.Messaging;

namespace TenantManagement.Application.Features.Tenants.Commands.ChangeTenantPlan;

public record ChangeTenantPlanCommand(Guid Id, string Plan) : ICommand<string>;
