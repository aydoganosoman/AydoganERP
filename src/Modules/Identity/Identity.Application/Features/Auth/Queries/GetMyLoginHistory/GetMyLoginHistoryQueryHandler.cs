using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Features.Auth.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Auth.Queries.GetMyLoginHistory;

public class GetMyLoginHistoryQueryHandler : IQueryHandler<GetMyLoginHistoryQuery, IReadOnlyList<LoginHistoryDto>>
{
    private readonly IIdentityDbContext _db;

    public GetMyLoginHistoryQueryHandler(IIdentityDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<LoginHistoryDto>> Handle(GetMyLoginHistoryQuery request, CancellationToken cancellationToken)
    {
        var limit = Math.Clamp(request.Limit, 1, 200);

        return await _db.UserLoginHistories
            .AsNoTracking()
            .Where(h => h.UserId == request.UserId)
            .OrderByDescending(h => h.OccurredAt)
            .Take(limit)
            .Select(h => new LoginHistoryDto(
                h.Id,
                h.UserId,
                h.Email,
                h.IsSuccess,
                h.FailureReason,
                h.OccurredAt,
                h.IpAddress,
                h.DeviceName,
                h.UserAgent))
            .ToListAsync(cancellationToken);
    }
}
