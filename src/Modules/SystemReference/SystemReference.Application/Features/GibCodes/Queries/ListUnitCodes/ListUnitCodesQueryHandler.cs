using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using SystemReference.Application.Abstractions;
using SystemReference.Application.Features.GibCodes.Dtos;

namespace SystemReference.Application.Features.GibCodes.Queries.ListUnitCodes;

public class ListUnitCodesQueryHandler : IQueryHandler<ListUnitCodesQuery, IReadOnlyList<UnitCodeDto>>
{
    private readonly ISystemReferenceDbContext _db;

    public ListUnitCodesQueryHandler(ISystemReferenceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<UnitCodeDto>> Handle(ListUnitCodesQuery request, CancellationToken cancellationToken) =>
        await _db.UnitCodes
            .AsNoTracking()
            .OrderBy(u => u.SortOrder)
            .Select(u => new UnitCodeDto(u.Code, u.Name))
            .ToListAsync(cancellationToken);
}
