using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.DocumentSeries.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.DocumentSeries.Queries.ListDocumentSeries;

public class ListDocumentSeriesQueryHandler : IQueryHandler<ListDocumentSeriesQuery, IReadOnlyList<DocumentSeriesDto>>
{
    private readonly ICompanySettingsDbContext _db;

    public ListDocumentSeriesQueryHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<DocumentSeriesDto>> Handle(ListDocumentSeriesQuery request, CancellationToken cancellationToken) =>
        await _db.DocumentSeries.AsNoTracking()
            .OrderBy(s => s.DocumentType).ThenBy(s => s.Prefix)
            .Select(s => new DocumentSeriesDto(
                s.Id,
                s.DocumentType,
                s.Prefix,
                s.IsDefault,
                s.IsActive,
                _db.DocumentSeriesCounters.Any(c => c.SeriesId == s.Id && c.LastNumber >= c.StartNumber),
                _db.DocumentSeriesCounters.Where(c => c.SeriesId == s.Id).OrderBy(c => c.Year)
                    .Select(c => new SeriesYearDto(c.Year, c.LastNumber + 1)).ToList(),
                s.BranchId))
            .ToListAsync(cancellationToken);
}
