using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using SystemReference.Application.Abstractions;
using SystemReference.Application.Features.GibCodes.Dtos;

namespace SystemReference.Application.Features.GibCodes.Queries.ListWithholdingCodes;

public class ListWithholdingCodesQueryHandler : IQueryHandler<ListWithholdingCodesQuery, IReadOnlyList<WithholdingCodeDto>>
{
    private readonly ISystemReferenceDbContext _db;

    public ListWithholdingCodesQueryHandler(ISystemReferenceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<WithholdingCodeDto>> Handle(ListWithholdingCodesQuery request, CancellationToken cancellationToken) =>
        await _db.WithholdingCodes
            .AsNoTracking()
            .OrderBy(c => c.Code)
            .Select(c => new WithholdingCodeDto(c.Code, c.Name, c.RatePercent))
            .ToListAsync(cancellationToken);
}
