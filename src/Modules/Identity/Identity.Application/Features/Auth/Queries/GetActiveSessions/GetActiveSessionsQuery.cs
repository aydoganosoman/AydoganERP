using BuildingBlocks.Application.Messaging;
using Identity.Application.Features.Auth.Dtos;

namespace Identity.Application.Features.Auth.Queries.GetActiveSessions;

public record GetActiveSessionsQuery(Guid UserId) : IQuery<IReadOnlyList<ActiveSessionDto>>;
