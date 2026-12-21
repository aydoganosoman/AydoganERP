using BuildingBlocks.Application.Messaging;
using Identity.Application.Features.Roles.Dtos;

namespace Identity.Application.Features.Roles.Commands.CreateRole;

public record CreateRoleCommand(string Name, IReadOnlyList<string> Permissions) : ICommand<RoleDto>;
