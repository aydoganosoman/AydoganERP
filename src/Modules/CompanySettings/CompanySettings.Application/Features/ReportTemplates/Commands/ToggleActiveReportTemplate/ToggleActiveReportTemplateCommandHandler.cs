using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Common;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.ToggleActiveReportTemplate;

public sealed class ToggleActiveReportTemplateCommandHandler(ICompanySettingsDbContext db)
    : ICommandHandler<ToggleActiveReportTemplateCommand, ReportTemplateDto>
{
    public async Task<ReportTemplateDto> Handle(
        ToggleActiveReportTemplateCommand request,
        CancellationToken cancellationToken)
    {
        var entity = await db.ReportTemplates
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(ReportTemplate), request.Id);

        var nowUtc = DateTime.UtcNow;

        if (!request.IsActive && entity.IsActive)
        {
            var otherActiveExists = await db.ReportTemplates
                .AsNoTracking()
                .AnyAsync(t =>
                    t.Id != entity.Id
                    && t.DocumentType == entity.DocumentType
                    && t.BranchId == entity.BranchId
                    && t.IsActive,
                    cancellationToken);

            Guard.Against(
                !otherActiveExists,
                "Bu belge türü ve kapsam için en az bir aktif tasarım bulunmalıdır.");

            var wasDefault = entity.IsDefault;
            entity.SetActive(false, nowUtc);

            if (wasDefault)
            {
                await db.SaveChangesAsync(cancellationToken);
                await ReportTemplateDefaultHelper.PromoteFallbackDefaultAsync(
                    db,
                    entity.DocumentType,
                    entity.BranchId,
                    excludeId: entity.Id,
                    nowUtc,
                    cancellationToken);
            }

            await db.SaveChangesAsync(cancellationToken);
            return ReportTemplateDto.From(entity, includeJson: true);
        }

        if (request.IsActive && !entity.IsActive)
        {
            entity.SetActive(true, nowUtc);
            var hasDefault = await db.ReportTemplates
                .AsNoTracking()
                .AnyAsync(t =>
                    t.Id != entity.Id
                    && t.DocumentType == entity.DocumentType
                    && t.BranchId == entity.BranchId
                    && t.IsActive
                    && t.IsDefault,
                    cancellationToken);
            if (!hasDefault)
            {
                entity.SetDefault(true, nowUtc);
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        return ReportTemplateDto.From(entity, includeJson: true);
    }
}
