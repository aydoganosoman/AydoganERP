using BuildingBlocks.Application.Messaging;

namespace TenantManagement.Application.Features.Tenants.Commands.ResetTenantFeatures;

public record ResetTenantFeaturesCommand(Guid TenantId) : ICommand<bool>;
