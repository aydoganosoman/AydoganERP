using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Application.Features.Auth.Dtos;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Users.Queries.GetUserLoginHistory;

public class GetUserLoginHistoryQueryHandler : IQueryHandler<GetUserLoginHistoryQuery, IReadOnlyList<LoginHistoryDto>>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public GetUserLoginHistoryQueryHandler(IIdentityDbContext db, AccessGuard guard)
    {
        _db = db;
        _guard = guard;
    }

    public async Task<IReadOnlyList<LoginHistoryDto>> Handle(GetUserLoginHistoryQuery request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("user.read");
        var tenantId = _guard.TenantId;

        var isMember = await _db.TenantUsers
            .AsNoTracking()
            .AnyAsync(tu => tu.TenantId == tenantId && tu.UserId == request.UserId, cancellationToken);

        if (!isMember)
        {
            throw new NotFoundException(nameof(User), request.UserId);
        }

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
