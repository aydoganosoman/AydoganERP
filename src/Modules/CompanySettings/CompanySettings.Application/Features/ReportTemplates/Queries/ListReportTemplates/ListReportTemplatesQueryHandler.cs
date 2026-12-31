using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.ReportTemplates.Queries.ListReportTemplates;

public sealed class ListReportTemplatesQueryHandler(ICompanySettingsDbContext db)
    : IQueryHandler<ListReportTemplatesQuery, IReadOnlyList<ReportTemplateDto>>
{
    public async Task<IReadOnlyList<ReportTemplateDto>> Handle(
        ListReportTemplatesQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.ReportTemplates.AsNoTracking();

        if (request.DocumentType.HasValue)
        {
            query = query.Where(t => t.DocumentType == request.DocumentType.Value);
        }

        if (request.BranchId.HasValue)
        {
            query = query.Where(t => t.BranchId == request.BranchId.Value);
        }

        if (request.IsActive.HasValue)
        {
            query = query.Where(t => t.IsActive == request.IsActive.Value);
        }

        if (request.IsSystem.HasValue)
        {
            query = query.Where(t => t.IsSystem == request.IsSystem.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLowerInvariant();
            query = query.Where(t =>
                t.Name.ToLower().Contains(term)
                || (t.Code != null && t.Code.ToLower().Contains(term))
                || (t.Description != null && t.Description.ToLower().Contains(term)));
        }

        var items = await query
            .OrderBy(t => t.DocumentType)
            .ThenByDescending(t => t.IsDefault)
            .ThenByDescending(t => t.IsSystem)
            .ThenBy(t => t.SortOrder)
            .ThenBy(t => t.Name)
            .ToListAsync(cancellationToken);

        return items.Select(t => ReportTemplateDto.From(t, request.IncludeJson)).ToList();
    }
}
