using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Features.Auth.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Auth.Queries.GetActiveSessions;

public class GetActiveSessionsQueryHandler : IQueryHandler<GetActiveSessionsQuery, IReadOnlyList<ActiveSessionDto>>
{
    private readonly IIdentityDbContext _db;

    public GetActiveSessionsQueryHandler(IIdentityDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ActiveSessionDto>> Handle(GetActiveSessionsQuery request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        return await _db.RefreshTokens
            .AsNoTracking()
            .Where(rt => rt.UserId == request.UserId && rt.RevokedAt == null && rt.ExpiresAt > now)
            .OrderByDescending(rt => rt.LastUsedAt ?? rt.CreatedAt)
            .Select(rt => new ActiveSessionDto(
                rt.Id,
                rt.FamilyId,
                rt.CreatedAt,
                rt.LastUsedAt,
                rt.ExpiresAt,
                rt.CreatedByIp,
                rt.LastUsedByIp,
                rt.DeviceName,
                rt.UserAgent))
            .ToListAsync(cancellationToken);
    }
}
