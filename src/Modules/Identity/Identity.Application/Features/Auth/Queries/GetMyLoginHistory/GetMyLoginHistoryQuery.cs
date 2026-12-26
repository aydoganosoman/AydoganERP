using BuildingBlocks.Application.Messaging;
using Identity.Application.Features.Auth.Dtos;

namespace Identity.Application.Features.Auth.Queries.GetMyLoginHistory;

public record GetMyLoginHistoryQuery(Guid UserId, int Limit = 50) : IQuery<IReadOnlyList<LoginHistoryDto>>;
