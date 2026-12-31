using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.ReportTemplates.Queries.GetSystemReportTemplateById;

public sealed class GetSystemReportTemplateByIdQueryHandler(ICompanySettingsDbContext db)
    : IQueryHandler<GetSystemReportTemplateByIdQuery, SystemReportTemplateDto>
{
    public async Task<SystemReportTemplateDto> Handle(
        GetSystemReportTemplateByIdQuery request,
        CancellationToken cancellationToken)
    {
        var entity = await db.SystemReportTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(SystemReportTemplate), request.Id);

        return SystemReportTemplateDto.From(entity, includeJson: true);
    }
}
