using BuildingBlocks.Application.Messaging;
using Identity.Application.Features.Roles.Dtos;

namespace Identity.Application.Features.Roles.Commands.UpdateRolePermissions;

public record UpdateRolePermissionsCommand(Guid Id, string Name, IReadOnlyList<string> Permissions) : ICommand<RoleDto>;
