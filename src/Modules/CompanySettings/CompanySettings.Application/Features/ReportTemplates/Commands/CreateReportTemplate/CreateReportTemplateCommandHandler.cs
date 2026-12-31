using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Common;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using CompanySettings.Domain.Entities;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.CreateReportTemplate;

public sealed class CreateReportTemplateCommandHandler(
    ICompanySettingsDbContext db,
    ICurrentUserService currentUser)
    : ICommandHandler<CreateReportTemplateCommand, ReportTemplateDto>
{
    public async Task<ReportTemplateDto> Handle(
        CreateReportTemplateCommand request,
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;

        var entity = ReportTemplate.CreateCustom(
            Guid.NewGuid(),
            request.Name,
            request.Description,
            request.Code,
            request.DocumentType,
            request.BranchId,
            request.TemplateJson,
            request.SchemaVersion,
            request.IsDefault,
            request.IsActive,
            request.SortOrder,
            currentUser.UserId,
            nowUtc);

        if (request.IsDefault && request.IsActive)
        {
            await ReportTemplateDefaultHelper.ClearScopeDefaultsAsync(
                db,
                request.DocumentType,
                request.BranchId,
                excludeId: null,
                nowUtc,
                cancellationToken);
        }

        db.ReportTemplates.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        return ReportTemplateDto.From(entity, includeJson: true);
    }
}
