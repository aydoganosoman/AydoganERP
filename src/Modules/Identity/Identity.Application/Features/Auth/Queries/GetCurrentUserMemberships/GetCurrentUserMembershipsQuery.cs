using BuildingBlocks.Application.Messaging;
using Identity.Application.Features.Auth.Dtos;

namespace Identity.Application.Features.Auth.Queries.GetCurrentUserMemberships;

public record GetCurrentUserMembershipsQuery(Guid UserId) : IQuery<IReadOnlyList<TenantMembershipDto>>;
