using BuildingBlocks.Application.Messaging;
using Identity.Application.Features.Auth.Dtos;

namespace Identity.Application.Features.Users.Queries.GetUserLoginHistory;

public record GetUserLoginHistoryQuery(Guid UserId, int Limit = 50) : IQuery<IReadOnlyList<LoginHistoryDto>>;
