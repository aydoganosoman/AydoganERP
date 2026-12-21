using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Features.Roles.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Roles.Queries.ListPermissions;

public class ListPermissionsQueryHandler : IQueryHandler<ListPermissionsQuery, IReadOnlyList<PermissionDto>>
{
    private readonly IIdentityDbContext _db;

    public ListPermissionsQueryHandler(IIdentityDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<PermissionDto>> Handle(ListPermissionsQuery request, CancellationToken cancellationToken) =>
        await _db.Permissions
            .AsNoTracking()
            .OrderBy(p => p.Code)
            .Select(p => new PermissionDto(p.Code, p.Description))
            .ToListAsync(cancellationToken);
}
