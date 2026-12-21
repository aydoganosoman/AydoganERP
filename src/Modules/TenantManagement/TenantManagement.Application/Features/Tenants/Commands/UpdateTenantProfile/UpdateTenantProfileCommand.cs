using BuildingBlocks.Application.Messaging;

namespace TenantManagement.Application.Features.Tenants.Commands.UpdateTenantProfile;

public record UpdateTenantProfileCommand(Guid Id, string Name, string? CustomDomain) : ICommand<bool>;
