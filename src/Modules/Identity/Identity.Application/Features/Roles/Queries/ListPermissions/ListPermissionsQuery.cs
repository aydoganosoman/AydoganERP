using BuildingBlocks.Application.Messaging;
using Identity.Application.Features.Roles.Dtos;

namespace Identity.Application.Features.Roles.Queries.ListPermissions;

public record ListPermissionsQuery : IQuery<IReadOnlyList<PermissionDto>>;
