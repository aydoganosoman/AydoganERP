using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.ReportTemplates.Queries.GetReportTemplateById;

public sealed class GetReportTemplateByIdQueryHandler(ICompanySettingsDbContext db)
    : IQueryHandler<GetReportTemplateByIdQuery, ReportTemplateDto>
{
    public async Task<ReportTemplateDto> Handle(GetReportTemplateByIdQuery request, CancellationToken cancellationToken)
    {
        var entity = await db.ReportTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(ReportTemplate), request.Id);

        return ReportTemplateDto.From(entity, includeJson: true);
    }
}
