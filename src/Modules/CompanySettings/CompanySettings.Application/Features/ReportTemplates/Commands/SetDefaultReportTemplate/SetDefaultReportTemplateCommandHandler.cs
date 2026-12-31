using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Common;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.SetDefaultReportTemplate;

public sealed class SetDefaultReportTemplateCommandHandler(ICompanySettingsDbContext db)
    : ICommandHandler<SetDefaultReportTemplateCommand, ReportTemplateDto>
{
    public async Task<ReportTemplateDto> Handle(
        SetDefaultReportTemplateCommand request,
        CancellationToken cancellationToken)
    {
        var entity = await db.ReportTemplates
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(ReportTemplate), request.Id);

        var nowUtc = DateTime.UtcNow;

        if (!entity.IsActive)
        {
            entity.SetDefault(true, nowUtc);
        }

        if (!entity.IsDefault)
        {
            await ReportTemplateDefaultHelper.ClearScopeDefaultsAsync(
                db,
                entity.DocumentType,
                entity.BranchId,
                excludeId: entity.Id,
                nowUtc,
                cancellationToken);

            entity.SetDefault(true, nowUtc);
            await db.SaveChangesAsync(cancellationToken);
        }

        return ReportTemplateDto.From(entity, includeJson: true);
    }
}
