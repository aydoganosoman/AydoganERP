using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using SystemReference.Application.Abstractions;
using SystemReference.Application.Features.GibCodes.Dtos;

namespace SystemReference.Application.Features.GibCodes.Queries.ListVatExemptionCodes;

public class ListVatExemptionCodesQueryHandler : IQueryHandler<ListVatExemptionCodesQuery, IReadOnlyList<VatExemptionCodeDto>>
{
    private readonly ISystemReferenceDbContext _db;

    public ListVatExemptionCodesQueryHandler(ISystemReferenceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<VatExemptionCodeDto>> Handle(ListVatExemptionCodesQuery request, CancellationToken cancellationToken)
    {
        var query = _db.VatExemptionCodes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Kind))
        {
            var wanted = request.Kind.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            query = query.Where(c => wanted.Contains(c.Group));
        }

        return await query
            .OrderBy(c => c.SortOrder)
            .Select(c => new VatExemptionCodeDto(c.Code, c.Name, c.Group))
            .ToListAsync(cancellationToken);
    }
}
