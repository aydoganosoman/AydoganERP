using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.UpdateSystemReportTemplate;

public sealed class UpdateSystemReportTemplateCommandHandler(ICompanySettingsDbContext db)
    : ICommandHandler<UpdateSystemReportTemplateCommand, SystemReportTemplateDto>
{
    public async Task<SystemReportTemplateDto> Handle(
        UpdateSystemReportTemplateCommand request,
        CancellationToken cancellationToken)
    {
        var entity = await db.SystemReportTemplates
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(SystemReportTemplate), request.Id);

        var code = SystemReportTemplate.NormalizeCode(request.Code);
        var duplicate = await db.SystemReportTemplates
            .AsNoTracking()
            .AnyAsync(t => t.Id != entity.Id && t.Code == code, cancellationToken);
        Guard.Against(duplicate, $"'{code}' kodlu sistem şablonu zaten mevcut.");

        entity.Update(
            code,
            request.Name,
            request.Description,
            request.DocumentType,
            request.TemplateJson,
            request.SchemaVersion,
            request.IsDefaultForType,
            request.SeedOnTenantCreate,
            request.IsActive,
            request.SortOrder,
            DateTime.UtcNow);

        await db.SaveChangesAsync(cancellationToken);

        return SystemReportTemplateDto.From(entity, includeJson: true);
    }
}
