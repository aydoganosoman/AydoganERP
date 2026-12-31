using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.ReportTemplates.Queries.ListSystemReportTemplates;

public sealed class ListSystemReportTemplatesQueryHandler(ICompanySettingsDbContext db)
    : IQueryHandler<ListSystemReportTemplatesQuery, IReadOnlyList<SystemReportTemplateDto>>
{
    public async Task<IReadOnlyList<SystemReportTemplateDto>> Handle(
        ListSystemReportTemplatesQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.SystemReportTemplates.AsNoTracking();

        if (request.DocumentType.HasValue)
        {
            query = query.Where(t => t.DocumentType == request.DocumentType.Value);
        }

        if (request.IsActive.HasValue)
        {
            query = query.Where(t => t.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLowerInvariant();
            query = query.Where(t =>
                t.Name.ToLower().Contains(term)
                || t.Code.ToLower().Contains(term)
                || (t.Description != null && t.Description.ToLower().Contains(term)));
        }

        var items = await query
            .OrderBy(t => t.DocumentType)
            .ThenBy(t => t.SortOrder)
            .ThenBy(t => t.Name)
            .ToListAsync(cancellationToken);

        return items.Select(t => SystemReportTemplateDto.From(t, request.IncludeJson)).ToList();
    }
}
