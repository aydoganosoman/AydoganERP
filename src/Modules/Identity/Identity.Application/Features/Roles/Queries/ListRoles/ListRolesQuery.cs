using BuildingBlocks.Application.Messaging;
using Identity.Application.Features.Roles.Dtos;

namespace Identity.Application.Features.Roles.Queries.ListRoles;

public record ListRolesQuery : IQuery<IReadOnlyList<RoleDto>>;
