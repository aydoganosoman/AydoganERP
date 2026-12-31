using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.CreateSystemReportTemplate;

public sealed class CreateSystemReportTemplateCommandHandler(ICompanySettingsDbContext db)
    : ICommandHandler<CreateSystemReportTemplateCommand, SystemReportTemplateDto>
{
    public async Task<SystemReportTemplateDto> Handle(
        CreateSystemReportTemplateCommand request,
        CancellationToken cancellationToken)
    {
        var code = SystemReportTemplate.NormalizeCode(request.Code);
        var exists = await db.SystemReportTemplates
            .AsNoTracking()
            .AnyAsync(t => t.Code == code, cancellationToken);
        Guard.Against(exists, $"'{code}' kodlu sistem şablonu zaten mevcut.");

        var entity = SystemReportTemplate.Create(
            Guid.NewGuid(),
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

        db.SystemReportTemplates.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        return SystemReportTemplateDto.From(entity, includeJson: true);
    }
}
