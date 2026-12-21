using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Features.Auth.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Auth.Queries.GetCurrentUserMemberships;

public class GetCurrentUserMembershipsQueryHandler : IQueryHandler<GetCurrentUserMembershipsQuery, IReadOnlyList<TenantMembershipDto>>
{
    private readonly IIdentityDbContext _db;

    public GetCurrentUserMembershipsQueryHandler(IIdentityDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<TenantMembershipDto>> Handle(GetCurrentUserMembershipsQuery request, CancellationToken cancellationToken) =>
        await _db.TenantUsers
            .AsNoTracking()
            .Where(tu => tu.UserId == request.UserId && tu.Status == "Active")
            .OrderBy(tu => tu.Tenant.Name)
            .Select(tu => new TenantMembershipDto(tu.TenantId, tu.Tenant.Name, tu.Tenant.Subdomain, tu.Tenant.IsActive))
            .ToListAsync(cancellationToken);
}
