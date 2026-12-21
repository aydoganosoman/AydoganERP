using BuildingBlocks.Application.Messaging;
using Identity.Application.Features.Users.Dtos;

namespace Identity.Application.Features.Users.Queries.ListUsers;

public record ListUsersQuery : IQuery<IReadOnlyList<TenantUserDto>>;
