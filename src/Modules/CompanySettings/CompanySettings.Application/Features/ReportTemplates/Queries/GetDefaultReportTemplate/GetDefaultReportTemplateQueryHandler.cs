using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.ReportTemplates.Queries.GetDefaultReportTemplate;

public sealed class GetDefaultReportTemplateQueryHandler(ICompanySettingsDbContext db)
    : IQueryHandler<GetDefaultReportTemplateQuery, ReportTemplateDto>
{
    public async Task<ReportTemplateDto> Handle(
        GetDefaultReportTemplateQuery request,
        CancellationToken cancellationToken)
    {
        ReportTemplate? resolved = null;

        if (request.BranchId.HasValue)
        {
            resolved = await db.ReportTemplates
                .AsNoTracking()
                .FirstOrDefaultAsync(t =>
                    t.DocumentType == request.DocumentType
                    && t.BranchId == request.BranchId.Value
                    && t.IsDefault
                    && t.IsActive,
                    cancellationToken);
        }

        resolved ??= await db.ReportTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(t =>
                t.DocumentType == request.DocumentType
                && t.BranchId == null
                && t.IsDefault
                && t.IsActive,
                cancellationToken);

        if (resolved is null && request.BranchId.HasValue)
        {
            resolved = await db.ReportTemplates
                .AsNoTracking()
                .Where(t =>
                    t.DocumentType == request.DocumentType
                    && (t.BranchId == request.BranchId.Value || t.BranchId == null)
                    && t.IsActive)
                .OrderByDescending(t => t.BranchId != null)
                .ThenByDescending(t => t.IsSystem)
                .ThenBy(t => t.SortOrder)
                .ThenBy(t => t.Name)
                .FirstOrDefaultAsync(cancellationToken);
        }

        resolved ??= await db.ReportTemplates
            .AsNoTracking()
            .Where(t => t.DocumentType == request.DocumentType && t.BranchId == null && t.IsActive)
            .OrderByDescending(t => t.IsSystem)
            .ThenBy(t => t.SortOrder)
            .ThenBy(t => t.Name)
            .FirstOrDefaultAsync(cancellationToken);

        if (resolved is null)
        {
            throw new NotFoundException(nameof(ReportTemplate), request.DocumentType);
        }

        return ReportTemplateDto.From(resolved, includeJson: true);
    }
}
